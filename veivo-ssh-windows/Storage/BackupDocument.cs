using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using VeivoSSH.Models;

namespace VeivoSSH.Storage;

/// <summary>
/// Same on-disk shape as the Mac/iOS apps' backup file (field names, enum string
/// values, and the AES-GCM wire format all match — see CryptoService) so a backup
/// exported on one platform can be imported on any of the others.
/// </summary>
public sealed class BackupEntry
{
    [JsonPropertyName("server")] public SSHServer Server { get; set; } = new();
    [JsonPropertyName("encryptedPassword")] public string? EncryptedPassword { get; set; }
}

public sealed class BackupDocument
{
    [JsonPropertyName("version")] public int Version { get; set; } = 1;

    // Plain string, not DateTimeOffset: never parsed back on either platform, and this
    // sidesteps any mismatch between .NET's default date format and Swift's .iso8601
    // strategy (fractional seconds, "Z" vs "+00:00") that could otherwise make an
    // exported file fail to parse on the other platform over a field nobody reads.
    [JsonPropertyName("exportedAt")] public string ExportedAt { get; set; } = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
    [JsonPropertyName("kdfSaltBase64")] public string? KdfSaltBase64 { get; set; }
    [JsonPropertyName("kdfIterations")] public int? KdfIterations { get; set; }
    [JsonPropertyName("entries")] public List<BackupEntry> Entries { get; set; } = new();
}
