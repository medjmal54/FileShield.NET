namespace FileShield.NET.src.Validators;

internal static class SizeValidator
{
    public static bool IsValid(long filesize, long maxsize)
    {
        return filesize <= maxsize && filesize > 0;
    }
}
