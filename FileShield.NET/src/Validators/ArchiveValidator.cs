using System.IO.Compression;
using FileShield.NET.src.Options;

namespace FileShield.NET.src.Validators;

internal static class ArchiveValidator
{
    private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".docx", ".xlsx", ".pptx"
    };

    private static readonly Dictionary<string, string> OfficeRequiredParts = new(StringComparer.OrdinalIgnoreCase)
    {
        [".docx"] = "word/document.xml",
        [".xlsx"] = "xl/workbook.xml",
        [".pptx"] = "ppt/presentation.xml"
    };

    public static bool IsArchive(string extension) => ArchiveExtensions.Contains(extension);

    public static bool IsValid(Stream stream, string extension, FileValidationOptions options, CancellationToken cancellationToken = default)
    {
        if (!ArchiveExtensions.Contains(extension))
            return true;

        long originalPosition = stream.Position;

        try
        {
            stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

            int entryCount = 0;
            long totalUncompressed = 0;

            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // check the path first, even for folders like "../evil/"
                if (!IsSafeEntryName(entry.FullName))
                    return false;

                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                entryCount++;
                if (entryCount > options.MaxArchiveEntryCount)
                    return false;

                if (entry.Length < 0 || entry.Length > options.MaxArchiveEntryUncompressedSize)
                    return false;

                // The header can lie about the size, so read the entry and count the real bytes.
                long entryLimit;
                if (entry.CompressedLength <= 0)
                    entryLimit = 0;
                else
                    entryLimit = Math.Min(
                        options.MaxArchiveEntryUncompressedSize,
                        (long)(entry.CompressedLength * options.MaxCompressionRatio));

                long? actualSize = ReadActualSize(entry, entryLimit, cancellationToken);
                if (actualSize is null)
                    return false;

                totalUncompressed += actualSize.Value;
                if (totalUncompressed > options.MaxArchiveTotalUncompressedSize)
                    return false;
            }

            if (OfficeRequiredParts.TryGetValue(extension, out var requiredPart))
            {
                bool hasContentTypes = archive.Entries.Any(e =>
                    string.Equals(e.FullName, "[Content_Types].xml", StringComparison.OrdinalIgnoreCase));
                bool hasMainPart = archive.Entries.Any(e =>
                    string.Equals(e.FullName, requiredPart, StringComparison.OrdinalIgnoreCase));

                if (!hasContentTypes || !hasMainPart)
                    return false;
            }

            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    private static bool IsSafeEntryName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return false;

        if (fullName.Contains('\\'))
            return false;

        if (fullName.StartsWith("/", StringComparison.Ordinal) ||
            Path.IsPathRooted(fullName) ||
            fullName.Contains(':'))
            return false;

        if (fullName.Any(char.IsControl))
            return false;

        foreach (var part in fullName.Split('/'))
        {
            if (part == "..")
                return false;
        }

        return true;
    }

    // Returns the real uncompressed size, or null if the entry is unreadable or over the limit.
    private static long? ReadActualSize(ZipArchiveEntry entry, long limit, CancellationToken cancellationToken)
    {
        try
        {
            using var entryStream = entry.Open();
            Span<byte> buffer = stackalloc byte[8192];
            long total = 0;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int read = entryStream.Read(buffer);
                if (read == 0)
                    break;

                total += read;
                if (total > limit)
                    return null;
            }

            return total;
        }
        catch (InvalidDataException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
