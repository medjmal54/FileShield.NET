using FileShield.NET.src.Models;

namespace FileShield.NET.src.Abstractions;

public interface IFileValidator
{
    public Task<FileValidationResult> ValidateAsync(
        Stream stream,
        string filename,
        long filesize,
        string? contentType = null,
        CancellationToken cancellationToken = default);
}
