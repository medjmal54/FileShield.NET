using FileShield.NET.src.Signatures;

namespace FileShield.NET.src.Validators;

internal static class MimeTypeValidator
{
    public static bool IsValid(string fileName, string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return false;

        string extension = Path.GetExtension(fileName);

        if (!FileSignatureCatalog.TryGetMimeTypes(extension, out var allowedTypes))
            return false;

        int separator = contentType.IndexOf(';');
        string mediaType = (separator >= 0 ? contentType[..separator] : contentType).Trim();

        return allowedTypes.Contains(mediaType, StringComparer.OrdinalIgnoreCase);
    }
}
