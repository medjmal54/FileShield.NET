namespace FileShield.NET.src.Options;

public sealed class FileValidationOptions
{
    public long MaxFileSize { get; set; } = 10 * 1024 * 1024;
    public string[] AllowedExtensions { get; set; } = Array.Empty<string>();
    public int MaxArchiveEntryCount { get; set; } = 1000;
    public long MaxArchiveEntryUncompressedSize { get; set; } = 100 * 1024 * 1024;
    public long MaxArchiveTotalUncompressedSize { get; set; } = 500 * 1024 * 1024;
    public double MaxCompressionRatio { get; set; } = 100;
}
