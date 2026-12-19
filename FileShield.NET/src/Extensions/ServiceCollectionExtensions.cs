using FileShield.NET.src.Abstractions;
using FileShield.NET.src.Options;
using Microsoft.Extensions.DependencyInjection;

namespace FileShield.NET.src.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFieldShield(this IServiceCollection services, Action<FileValidationOptions>? configure = null)
    {
        var options = new FileValidationOptions();

        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton<IFileValidator , FileValidator>();

        return services;
    }
}
