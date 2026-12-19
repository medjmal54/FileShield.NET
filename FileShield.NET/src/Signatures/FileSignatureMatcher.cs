using FileShield.NET.src.Models;

namespace FileShield.NET.src.Signatures;

internal static class FileSignatureMatcher
{
    public static async Task<bool> MatchesAsync(
        Stream stream,
        IReadOnlyList<FileSignature> signatures,
        CancellationToken cancellationToken = default)
    {
        if (!stream.CanRead || !stream.CanSeek)
            throw new InvalidOperationException("Stream must be readable and seekable.");

        long originalPosition = stream.Position;

        try
        {
            foreach (var signature in signatures)
            {
                byte[] expected = signature.Signature;

                if (expected.Length == 0 || signature.Offset < 0)
                    continue;

                if (signature.Offset > stream.Length - expected.Length)
                    continue;

                stream.Position = signature.Offset;

                byte[] buffer = new byte[expected.Length];
                int totalRead = 0;

                while (totalRead < buffer.Length)
                {
                    int read = await stream.ReadAsync(buffer.AsMemory(totalRead), cancellationToken);

                    if (read == 0)
                        break;

                    totalRead += read;
                }

                if (totalRead == buffer.Length && buffer.AsSpan().SequenceEqual(expected))
                    return true;
            }

            return false;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}
