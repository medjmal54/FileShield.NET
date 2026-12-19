namespace FileShield.NET.src.Options;

public sealed class FileValidationOptions
{
    public long MaxFileSize { get; init; } = 10 * 1024 * 1024;
    public string[] AllowedExtensions { get; init; } = Array.Empty<string>();
    public int MaxArchiveEntryCount { get; init; } = 1000;
    public long MaxArchiveEntryUncompressedSize { get; init; } = 100 * 1024 * 1024;
    public long MaxArchiveTotalUncompressedSize { get; init; } = 500 * 1024 * 1024;
    public double MaxCompressionRatio { get; init; } = 100;
}
