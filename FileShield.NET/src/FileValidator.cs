using FileShield.NET.src.Abstractions;
using FileShield.NET.src.Models;
using FileShield.NET.src.Options;
using FileShield.NET.src.Validators;

namespace FileShield.NET.src;

public sealed class FileValidator : IFileValidator
{
    private readonly FileValidationOptions _options;

    public FileValidator(FileValidationOptions options)
    {
        _options = options;
    }

    public async Task<FileValidationResult> ValidateAsync(Stream? stream,string filename,long filesize,string? contentType = null,CancellationToken cancellationToken = default)
    {

        var errors = new List<string>();

        if (stream is null)
        {
            errors.Add("Invalid stream");
            
            return new FileValidationResult { Errors = errors };    
        }

        if (String.IsNullOrEmpty(filename))
        {
            errors.Add("Invalid filename");

            return new FileValidationResult { Errors = errors };
        }

        if (!stream.CanRead || !stream.CanSeek)
        {
            errors.Add("A readable, seekable stream is required.");

            return new FileValidationResult { Errors = errors };
        }

        if (!FileNameValidator.IsValid(filename))
        {
            errors.Add("Invalid filename.");

            return new FileValidationResult { Errors = errors };
        }

        // 1. Extension validation
        if (!ExtensionValidator.IsValid(
                filename, _options.AllowedExtensions))
        {
            errors.Add("File extension is not allowed.");

            return new FileValidationResult { Errors = errors };
        }

        // 2. Size validation
        if (!SizeValidator.IsValid(filesize, _options.MaxFileSize))
        {
            errors.Add("File size exceeds the allowed limit or is empty.");

            return new FileValidationResult { Errors = errors };
        }

        // 3. Verify actual stream size
        if (stream.Length != filesize)
        {
            errors.Add("Declared file size does not match stream size.");

            return new FileValidationResult { Errors = errors };
        }

        // 4. Signature validation
        bool signatureValid = await SignatureValidator.IsValidAsync(
            stream,
            filename,
            cancellationToken);

        if (!signatureValid)
        {
            errors.Add("File signature does not match its extension.");
            return new FileValidationResult { Errors = errors };
        }

        // 5. MimeType validation
        if (!string.IsNullOrWhiteSpace(contentType) &&
            !MimeTypeValidator.IsValid(filename, contentType))
        {
            errors.Add("File MIME type does not match its extension.");
            return new FileValidationResult { Errors = errors };
        }

        // 6. Archive content validation
        if (ArchiveValidator.IsArchive(Path.GetExtension(filename)))
        {
            if (!ArchiveValidator.IsValid(stream, Path.GetExtension(filename), _options))
            {
                errors.Add("Archive content is invalid or unsafe.");
                return new FileValidationResult { Errors = errors };
            }
        }

        return new FileValidationResult
        {
            Errors = errors
        };
    }
}
