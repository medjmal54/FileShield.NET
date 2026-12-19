namespace FileShield.NET.src.Validators;

internal static class ExtensionValidator
{
    public static bool IsValid(string filename, string[] allowedExtensions)
    {
        string extension = Path.GetExtension(filename);

        return allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }
}
