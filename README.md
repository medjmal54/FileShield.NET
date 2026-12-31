<div align="center">
  <img src="assets/fileshield.net.png" alt="FileShield.NET" width="220" />

  # FileShield.NET

<!-- Badges (fill in URLs later) -->
[![NuGet](https://img.shields.io/badge/NuGet-v2.1.0-blue.svg)](https://www.nuget.org/packages/FileShield.NET)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![Docs](https://img.shields.io/badge/docs-website-0f766e.svg)](https://fileshieldnet.netlify.app/)
[![Build](https://img.shields.io/badge/build-GitHub_Actions-2ea44f.svg)](https://github.com/medjmal54/FileShield.NET/actions)

</div>



> A lightweight file validation library for .NET.

## About

FileShield.NET is a lightweight validation library for .NET applications that need to check uploaded files before accepting them. It combines filename safety, extension allow-listing, size limits, magic-byte signatures, MIME type matching, and structural inspection of ZIP/OOXML containers behind a single `IFileValidator` abstraction that can be injected directly into controllers.

The library is designed to be predictable and unobtrusive: validation reads the stream asynchronously, preserves the caller's stream position, and returns clear error messages instead of throwing. Every limit is configurable through `FileValidationOptions`, and the built-in file-type catalog keeps signatures and MIME rules in one place so the two cannot drift apart.

FileShield.NET is a validation layer, not a malware scanner. Magic bytes and client-supplied MIME types can be spoofed; the archive checks guard against malformed or maliciously structured containers (zip-slip, decompression bombs) but do not inspect payloads for viruses. For high-risk scenarios, pair it with a dedicated scanning service.

## Features

- **Filename safety** — rejects empty names, path separators, traversal segments, control characters, and invalid filename characters.
- **Extension allow-list** — only extensions you configure are accepted (case-insensitive).
- **Size limits** — configurable maximum file size, plus a check that the declared size matches the stream.
- **Magic-byte signatures** — verifies the file content starts with bytes matching its extension.
- **MIME type validation** — optional check that the supplied content type matches the extension (parameter stripping included).
- **Archive safety** — ZIP/OOXML structural checks: zip-slip paths, entry-count, size, and compression-ratio limits.
- **OOXML disambiguation** — requires `[Content_Types].xml` and the expected main part for `.docx`, `.xlsx`, and `.pptx`.
- **DI-ready** — register once with `AddFileShield(...)` and inject `IFileValidator` into controllers.
- **Stream friendly** — restores the original stream position after validation; accepts `CancellationToken`.

## Installation

```bash
dotnet add package FileShield.NET
```

The library targets `net10.0` and uses the ASP.NET Core shared framework (`Microsoft.AspNetCore.App`) for `IFormFile` and DI integration.

## Quick Start

### Direct usage

```csharp
using FileShield.NET.src;
using FileShield.NET.src.Models;
using FileShield.NET.src.Options;

var options = new FileValidationOptions
{
    MaxFileSize = 10 * 1024 * 1024,
    AllowedExtensions = [".png", ".jpg", ".jpeg", ".gif", ".pdf", ".zip", ".docx", ".xlsx", ".pptx"]
};

IFileValidator validator = new FileValidator(options);

await using var stream = File.OpenRead("photo.png");
FileValidationResult result = await validator.ValidateAsync(
    stream,
    "photo.png",
    stream.Length,
    "image/png");

if (!result.IsValid)
{
    foreach (var error in result.Errors)
        Console.WriteLine(error);
}
```

### ASP.NET Core / DI

```csharp
using FileShield.NET.src.Extensions;

builder.Services.AddFileShield(options =>
{
    options.AllowedExtensions = [".png", ".jpg", ".pdf"];
});
```

```csharp
using FileShield.NET.src.Abstractions;

[ApiController]
[Route("api/uploads")]
public sealed class UploadsController(IFileValidator validator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(IFormFile file)
    {
        var result = await validator.ValidateAsync(file, HttpContext.RequestAborted);

        return result.IsValid ? Ok() : BadRequest(result.Errors);
    }
}
```

You can also validate a file outside ASP.NET Core by using the stream-based overload:

```csharp
await using var stream = File.OpenRead("photo.png");
var result = await validator.ValidateAsync(
    stream,
    "photo.png",
    stream.Length,
    "image/png",
    cancellationToken);
```

## Configuration

All settings live in `FileValidationOptions`:

| Option | Default | Purpose |
| --- | --- | --- |
| `MaxFileSize` | 10 MB | Maximum accepted file size; zero and negative sizes are rejected. |
| `AllowedExtensions` | empty | Case-insensitive allow-list of extensions, including the leading dot. |
| `MaxArchiveEntryCount` | 1000 | Maximum number of entries in a ZIP/OOXML container. |
| `MaxArchiveEntryUncompressedSize` | 100 MB | Maximum uncompressed size of a single archive entry. |
| `MaxArchiveTotalUncompressedSize` | 500 MB | Maximum total uncompressed size across all entries. |
| `MaxCompressionRatio` | 100 | Rejects entries whose uncompressed/compressed ratio exceeds this value. |

If `contentType` is `null` or whitespace, the MIME check is skipped; supply it when you want MIME validation.

## Supported File Types

<div align="center">
  <img src="assets/supported-file-types.svg" alt="Supported file types with signatures and MIME types" width="100%" />
</div>

Supported extensions: `.jpg`, `.jpeg`, `.png`, `.gif`, `.pdf`, `.zip`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`.


## Validation Flow

<div align="center">
  <img src="assets/File Validation Flowchart Infographic.png" alt="FileShield.NET validation flow" width="100%" />
</div>

Validation is fail-fast: the first failing check returns a result with that error. The original stream position is restored before returning, so callers can read the file immediately after validation.

## Archive Safety

For `.zip`, `.docx`, `.xlsx`, and `.pptx`, FileShield.NET opens the stream as a ZIP archive and checks:

- valid ZIP structure and readable entries,
- no zip-slip paths (`..`, absolute paths, backslashes, control characters),
- entry count and uncompressed size limits,
- compression ratio limits to reduce decompression-bomb risk,
- for OOXML formats, the presence of `[Content_Types].xml` and the format's main part.

These checks validate structure only. They do not scan for malware or inspect the semantics of archive contents.

## Roadmap

- **v1.1** — richer archive content inspection rules.
- **v2** — pluggable content scanners for antivirus/analysis services and deeper format validation.
- Multi-targeting to broaden supported frameworks beyond `net10.0`.

## Documentation

Documentation is live at [fileshieldnet.netlify.app](https://fileshieldnet.netlify.app/). The static site source is in [`Docs/`](Docs/index.html) and is deployed on Netlify (see [`netlify.toml`](netlify.toml)).

## Changelog

### 2.1.0

- Validate `FileValidationOptions` on registration (size, archive limits, extension format).
- Catch broken streams and damaged ZIPs and return a validation error instead of throwing.
- Detect zip-slip in folder entries as well as file entries.
- Count the real uncompressed bytes of archive entries to defend against spoofed ZIP headers.
- Enforce compression-ratio limits to reduce decompression-bomb risk.

### 2.0.0

- Added `ValidateAsync(IFormFile, CancellationToken)` for ASP.NET Core uploads.
- Kept the stream-based `ValidateAsync` overload for non-ASP.NET scenarios.
- Updated the library to target `net10.0` and use the ASP.NET Core shared framework.

### 1.0.0

- Initial release.
- Filename, extension, size, signature, MIME, and archive validation.
- Configurable archive safety limits.

## Contributing

Contributions are welcome. Open an issue to discuss bugs or feature ideas, then submit a pull request with tests for any behavior change. Run `dotnet test FileShield.NET.slnx` before submitting.

