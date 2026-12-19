namespace FileShield.NET.src.Validators;

internal static class FileNameValidator
{
    private const int MaxFileNameLength = 255;

    public static bool IsValid(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return false;

        if (fileName.Length > MaxFileNameLength)
            return false;

        if (fileName.Contains("/") || fileName.Contains("\\"))
            return false;

        if(fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        if (fileName.Any(char.IsControl))
            return false;

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        if (fileName is "." or "..")
            return false;

        return true;
    }
}
