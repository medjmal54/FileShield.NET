namespace FileShield.NET.src.Models;

public sealed class FileSignature
{
    public string Extension { get; init; } = string.Empty;
    public byte[] Signature { get; init; } = [];
    public int Offset { get; init; }
}
