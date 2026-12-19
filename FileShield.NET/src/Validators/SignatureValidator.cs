using FileShield.NET.src.Signatures;

namespace FileShield.NET.src.Validators;

internal static class SignatureValidator
{
    public static async Task<bool> IsValidAsync(Stream stream, string filename, CancellationToken cancellationToken = default)
    {
        string extension = Path.GetExtension(filename);

        if (!FileSignatureCatalog.TryGetSignatures(extension, out var signatures))
            return false;

        return await FileSignatureMatcher.MatchesAsync(stream, signatures, cancellationToken);
    }
}