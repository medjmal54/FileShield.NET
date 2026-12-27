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

                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                entryCount++;
                if (entryCount > options.MaxArchiveEntryCount)
                    return false;

                if (!IsSafeEntryName(entry.FullName))
                    return false;

                if (entry.Length < 0 || entry.Length > options.MaxArchiveEntryUncompressedSize)
                    return false;

                totalUncompressed += entry.Length;
                if (totalUncompressed > options.MaxArchiveTotalUncompressedSize)
                    return false;

                if (entry.CompressedLength > 0)
                {
                    double ratio = (double)entry.Length / entry.CompressedLength;
                    if (ratio > options.MaxCompressionRatio)
                        return false;
                }

                if (entry.Length > 0 && !CanReadEntry(entry))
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
        finally
        {
            stream.Position = originalPosition;
        }
    }

    private static bool IsSafeEntryName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return false;

        if (fullName.Contains("..", StringComparison.Ordinal) ||
            fullName.Contains('\\') ||
            fullName.StartsWith("/", StringComparison.Ordinal) ||
            Path.IsPathRooted(fullName))
            return false;

        if (fullName.Any(char.IsControl))
            return false;

        return true;
    }

    private static bool CanReadEntry(ZipArchiveEntry entry)
    {
        try
        {
            using var entryStream = entry.Open();
            Span<byte> buffer = stackalloc byte[1];
            return entryStream.Read(buffer) >= 0;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
