using FileShield.NET.src.Abstractions;
using FileShield.NET.src.Options;
using Microsoft.Extensions.DependencyInjection;

namespace FileShield.NET.src.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFileShield(this IServiceCollection services, Action<FileValidationOptions>? configure = null)
    {
        var options = new FileValidationOptions();

        configure?.Invoke(options);

        if (options.MaxFileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(configure), "MaxFileSize must be greater than zero.");

        if (options.MaxArchiveEntryCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(configure), "MaxArchiveEntryCount must be greater than zero.");

        if (options.MaxArchiveEntryUncompressedSize <= 0 || options.MaxArchiveTotalUncompressedSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(configure), "Archive size limits must be greater than zero.");

        if (options.MaxCompressionRatio <= 0)
            throw new ArgumentOutOfRangeException(nameof(configure), "MaxCompressionRatio must be greater than zero.");

        if (options.AllowedExtensions.Any(e => string.IsNullOrWhiteSpace(e) || !e.StartsWith('.')))
            throw new ArgumentException("AllowedExtensions must include the leading dot, like \".png\".", nameof(configure));

        services.AddSingleton(options);
        services.AddSingleton<IFileValidator, FileValidator>();

        return services;
    }
}
