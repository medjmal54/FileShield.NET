namespace FileShield.NET.src.Models;

public sealed class FileValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public IReadOnlyCollection<string> Errors { get; init; } = Array.Empty<string>();
}
