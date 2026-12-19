using FileShield.NET.src.Models;

namespace FileShield.NET.src.Signatures;

internal sealed record FileTypeRule(IReadOnlyList<FileSignature> Signatures,IReadOnlyList<string> MimeTypes);

internal static class FileSignatureCatalog
{
    private static readonly Dictionary<string, FileTypeRule> _rules =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new(
                [new FileSignature { Signature = [0xFF, 0xD8, 0xFF] }],
                ["image/jpeg"]),
            [".jpeg"] = new(
                [new FileSignature { Signature = [0xFF, 0xD8, 0xFF] }],
                ["image/jpeg"]),
            [".png"] = new(
                [new FileSignature { Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A] }],
                ["image/png"]),
            [".gif"] = new(
                [new FileSignature { Signature = [0x47, 0x49, 0x46, 0x38] }],
                ["image/gif"]),
            [".pdf"] = new(
                [new FileSignature { Signature = [0x25, 0x50, 0x44, 0x46] }],
                ["application/pdf"]),
            [".zip"] = new(
                [new FileSignature { Signature = [0x50, 0x4B, 0x03, 0x04] }],
                ["application/zip", "application/x-zip-compressed"]),
            [".doc"] = new(
                [new FileSignature { Signature = [0xD0, 0xCF, 0x11, 0xE0] }],
                ["application/msword"]),
            [".docx"] = new(
                [new FileSignature { Signature = [0x50, 0x4B, 0x03, 0x04] }],
                ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"]),
            [".xls"] = new(
                [new FileSignature { Signature = [0xD0, 0xCF, 0x11, 0xE0] }],
                ["application/vnd.ms-excel"]),
            [".xlsx"] = new(
                [new FileSignature { Signature = [0x50, 0x4B, 0x03, 0x04] }],
                ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"]),
            [".ppt"] = new(
                [new FileSignature { Signature = [0xD0, 0xCF, 0x11, 0xE0] }],
                ["application/vnd.ms-powerpoint"]),
            [".pptx"] = new(
                [new FileSignature { Signature = [0x50, 0x4B, 0x03, 0x04] }],
                ["application/vnd.openxmlformats-officedocument.presentationml.presentation"])
        };

    public static bool TryGetSignatures(string extension, out IReadOnlyList<FileSignature> signatures)
    {
        if (_rules.TryGetValue(extension, out var rule))
        {
            signatures = rule.Signatures;
            return true;
        }

        signatures = Array.Empty<FileSignature>();
        return false;
    }

    public static bool TryGetMimeTypes(string extension, out IReadOnlyList<string> mimeTypes)
    {
        if (_rules.TryGetValue(extension, out var rule))
        {
            mimeTypes = rule.MimeTypes;
            return true;
        }

        mimeTypes = Array.Empty<string>();
        return false;
    }
}
