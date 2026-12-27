using FileShield.NET.src.Models;
using Microsoft.AspNetCore.Http;

namespace FileShield.NET.src.Abstractions;

public interface IFileValidator
{
    public Task<FileValidationResult> ValidateAsync(
        Stream? stream,
        string filename,
        long filesize,
        string? contentType = null,
        CancellationToken cancellationToken = default);

    public Task<FileValidationResult> ValidateAsync(
        IFormFile formfile,
        CancellationToken cancellationToken = default);
}
