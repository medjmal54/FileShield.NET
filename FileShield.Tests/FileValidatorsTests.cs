using System.IO.Compression;
using FileShield.NET.src.Abstractions;
using FileShield.NET.src.Options;
using FileShield.NET.src;
using FileShield.NET.src.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FileShield.Tests;

public class FileValidatorsTests
{

    private readonly IFileValidator _validator;

     public FileValidatorsTests()
    {
        _validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".png", ".jpg", ".jpeg", ".gif", ".pdf", ".zip", ".docx", ".xlsx", ".pptx"]
        });
    }

    private static MemoryStream CreatePng()
    {
        byte[] signature =
        [
            0x89, 0x50, 0x4E, 0x47,
            0x0D, 0x0A, 0x1A, 0x0A
        ];

        return new MemoryStream(signature);
    }

    [Fact]
    public async Task ValidateAsync_ValidPng_ReturnsValid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateAsync_UnsupportedExtension_ReturnsInvalid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "image.exe", stream.Length);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            e => e.Contains("extension", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_WrongSignature_ReturnsInvalid()
    {
        using var stream = new MemoryStream(
            [0x4D, 0x5A, 0x90, 0x00]);

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_EmptyFile_ReturnsInvalid()
    {
        using var stream = new MemoryStream();

        var result = await _validator.ValidateAsync(
            stream, "image.png", 0);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_OversizedFile_ReturnsInvalid()
    {
        byte[] content = new byte[1024 * 1024 + 1];

        using var stream = new MemoryStream(content);

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_NullFilename_ReturnsInvalid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, null!, stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_PreservesStreamPosition()
    {
        using var stream = CreatePng();

        stream.Position = 2;

        await _validator.ValidateAsync(
            stream, "image.png", stream.Length);

        Assert.Equal(2, stream.Position);
    }

    [Fact]
    public async Task ValidateAsync_MismatchedDeclaredSize_ReturnsInvalid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length + 10);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_ValidJpeg_ReturnsValid()
    {
        using var stream = new MemoryStream([0xFF, 0xD8, 0xFF, 0xE0]);

        var result = await _validator.ValidateAsync(
            stream, "photo.jpeg", stream.Length, "image/jpeg");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateAsync_ValidGif_ReturnsValid()
    {
        using var stream = new MemoryStream([0x47, 0x49, 0x46, 0x38, 0x39, 0x61]);

        var result = await _validator.ValidateAsync(
            stream, "anim.gif", stream.Length, "image/gif");

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_MimeWithParameters_ReturnsValid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length, "image/png; charset=utf-8");

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_WrongMime_ReturnsInvalid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "image.png", stream.Length, "image/gif");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            e => e.Contains("MIME", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_PathTraversal_ReturnsInvalid()
    {
        using var stream = CreatePng();

        var result = await _validator.ValidateAsync(
            stream, "../image.png", stream.Length);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            e => e.Contains("filename", StringComparison.OrdinalIgnoreCase));
    }

    private static MemoryStream CreateZip(Dictionary<string, byte[]>? entries = null)
    {
        entries ??= new Dictionary<string, byte[]> { ["hello.txt"] = [1, 2, 3] };
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var kvp in entries)
            {
                var entry = archive.CreateEntry(kvp.Key);
                using var entryStream = entry.Open();
                entryStream.Write(kvp.Value);
            }
        }

        stream.Position = 0;
        return stream;
    }

    private static MemoryStream CreateDocx()
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var contentTypes = archive.CreateEntry("[Content_Types].xml");
            using (var s = contentTypes.Open())
                s.Write("<Types/>"u8);

            var document = archive.CreateEntry("word/document.xml");
            using (var s = document.Open())
                s.Write("<document/>"u8);
        }

        stream.Position = 0;
        return stream;
    }

    [Fact]
    public async Task ValidateAsync_ValidZip_ReturnsValid()
    {
        using var stream = CreateZip();
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".zip"]
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length, "application/zip");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateAsync_ValidDocx_ReturnsValid()
    {
        using var stream = CreateDocx();
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".docx"]
        });

        var result = await validator.ValidateAsync(
            stream, "doc.docx", stream.Length,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_ZipSlip_ReturnsInvalid()
    {
        using var stream = CreateZip(new Dictionary<string, byte[]> { ["../evil.txt"] = [1] });
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".zip"]
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Archive", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_ZipTooManyEntries_ReturnsInvalid()
    {
        var entries = Enumerable.Range(0, 6).ToDictionary(i => $"f{i}.txt", _ => new byte[] { 1 });
        using var stream = CreateZip(entries);
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".zip"],
            MaxArchiveEntryCount = 5
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_ZipEntryTooLarge_ReturnsInvalid()
    {
        using var stream = CreateZip(new Dictionary<string, byte[]> { ["big.bin"] = new byte[128] });
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".zip"],
            MaxArchiveEntryUncompressedSize = 64
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_DocxMissingRequiredPart_ReturnsInvalid()
    {
        using var stream = CreateZip(new Dictionary<string, byte[]> { ["[Content_Types].xml"] = [1] });
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".docx"]
        });

        var result = await validator.ValidateAsync(
            stream, "doc.docx", stream.Length,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_IFormFile_ValidPng_ReturnsValid()
    {
        var stream = CreatePng();
        IFormFile file = new FormFileStub(stream, "image.png", "image/png");

        var result = await _validator.ValidateAsync(file);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ValidateAsync_IFormFile_Null_ReturnsInvalid()
    {
        var result = await _validator.ValidateAsync((IFormFile)null!);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("No file", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_IFormFile_WrongMime_ReturnsInvalid()
    {
        var stream = CreatePng();
        IFormFile file = new FormFileStub(stream, "image.png", "image/gif");

        var result = await _validator.ValidateAsync(file);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            e => e.Contains("MIME", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_ZipSlipInFolderEntry_ReturnsInvalid()
    {
        using var stream = CreateZip(new Dictionary<string, byte[]>
        {
            ["../evil/"] = [],
            ["ok.txt"] = [1, 2, 3]
        });
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 1024 * 1024,
            AllowedExtensions = [".zip"]
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Archive", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ValidateAsync_ZipHighCompressionRatio_ReturnsInvalid()
    {
        using var stream = CreateZip(new Dictionary<string, byte[]>
        {
            ["zeros.bin"] = new byte[1024 * 1024]
        });
        var validator = new FileValidator(new FileValidationOptions
        {
            MaxFileSize = 4 * 1024 * 1024,
            AllowedExtensions = [".zip"],
            MaxArchiveEntryUncompressedSize = 4 * 1024 * 1024,
            MaxArchiveTotalUncompressedSize = 8 * 1024 * 1024
        });

        var result = await validator.ValidateAsync(stream, "archive.zip", stream.Length);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_BrokenStream_ReturnsInvalidInsteadOfThrowing()
    {
        using var stream = new BrokenStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var result = await _validator.ValidateAsync(stream, "image.png", 8);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void AddFileShield_ZeroMaxFileSize_Throws()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            services.AddFileShield(o => o.MaxFileSize = 0));
    }

    [Fact]
    public void AddFileShield_ExtensionWithoutDot_Throws()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() =>
            services.AddFileShield(o => o.AllowedExtensions = ["png"]));
    }

    [Fact]
    public void AddFileShield_ValidOptions_RegistersValidator()
    {
        var services = new ServiceCollection();

        services.AddFileShield(o =>
        {
            o.AllowedExtensions = [".png"];
            o.MaxFileSize = 1024 * 1024;
        });

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<IFileValidator>());
    }

    private sealed class BrokenStream : MemoryStream
    {
        public BrokenStream(byte[] data) : base(data) { }
        public override long Length => throw new IOException("Stream is closed.");
    }

    private sealed class FormFileStub(Stream stream, string fileName, string? contentType = null) : IFormFile
    {
        public string ContentType { get; set; } = contentType ?? string.Empty;
        public string ContentDisposition { get; set; } = string.Empty;
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public long Length => stream.Length;
        public string Name { get; set; } = "file";
        public string FileName { get; set; } = fileName;
        public Stream OpenReadStream() => stream;
        public void CopyTo(Stream target) => stream.CopyTo(target);
        public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default) => stream.CopyToAsync(target, cancellationToken);
    }
}
