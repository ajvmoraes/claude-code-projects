using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VeivoSSH.Models;

namespace VeivoSSH.Storage;

public sealed class ImportResult
{
    public List<SSHServer> Imported { get; init; } = new();
    public int PasswordsRestored { get; init; }
    public int PasswordsSkipped { get; init; }
}

public static class ExportImportService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Pass a non-empty passphrase to also include encrypted passwords for
    /// servers whose auth method is Password and that have one saved.</summary>
    public static BackupDocument MakeBackup(IEnumerable<SSHServer> servers, string? passphrase)
    {
        var trimmed = passphrase?.Trim();
        byte[]? salt = !string.IsNullOrEmpty(trimmed) ? CryptoService.RandomSalt() : null;

        var entries = servers.Select(server =>
        {
            string? encrypted = null;
            if (!string.IsNullOrEmpty(trimmed) && salt is not null && server.AuthMethod == SSHAuthMethod.Password)
            {
                var plainPassword = CredentialStore.ReadPassword(server.Id);
                if (plainPassword is not null)
                {
                    encrypted = CryptoService.Encrypt(plainPassword, trimmed, salt, CryptoService.Pbkdf2Iterations);
                }
            }
            return new BackupEntry { Server = server, EncryptedPassword = encrypted };
        }).ToList();

        return new BackupDocument
        {
            KdfSaltBase64 = salt is not null ? Convert.ToBase64String(salt) : null,
            KdfIterations = salt is not null ? CryptoService.Pbkdf2Iterations : null,
            Entries = entries
        };
    }

    public static void EncodeToFile(BackupDocument document, string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(document, JsonOptions));

    public static BackupDocument DecodeFromFile(string path) =>
        JsonSerializer.Deserialize<BackupDocument>(File.ReadAllText(path))
        ?? throw new InvalidDataException("Backup file is empty or invalid.");

    public static ImportResult Restore(BackupDocument document, string? passphrase)
    {
        var imported = new List<SSHServer>();
        int restored = 0, skipped = 0;

        byte[]? salt = document.KdfSaltBase64 is not null ? Convert.FromBase64String(document.KdfSaltBase64) : null;
        int iterations = document.KdfIterations ?? CryptoService.Pbkdf2Iterations;

        foreach (var entry in document.Entries)
        {
            imported.Add(entry.Server);
            if (entry.EncryptedPassword is null) continue;

            if (string.IsNullOrEmpty(passphrase) || salt is null)
            {
                skipped++;
                continue;
            }

            var plain = CryptoService.Decrypt(entry.EncryptedPassword, passphrase, salt, iterations);
            if (plain is not null)
            {
                CredentialStore.SavePassword(entry.Server.Id, plain);
                restored++;
            }
            else
            {
                skipped++;
            }
        }

        return new ImportResult { Imported = imported, PasswordsRestored = restored, PasswordsSkipped = skipped };
    }
}
