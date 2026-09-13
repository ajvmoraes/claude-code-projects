using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VeivoSSH.Storage;

/// <summary>
/// Windows equivalent of the Mac app's KeychainService: DPAPI (<see cref="ProtectedData"/>)
/// ties each secret's encryption to the current Windows user account and machine, the
/// same trust boundary Keychain provides on macOS. Only login passwords are stored here —
/// like the Mac app (and unlike the iOS app), a private key stays wherever the user's
/// own key file already lives; `ssh.exe` reads it directly via `-i <path>`, and a
/// passphrase-protected key's passphrase is just typed into the real terminal when
/// `ssh.exe` prompts for it, since ConPTY gives a genuine interactive pty. Nothing here
/// is ever written in plain text, and none of it is included in servers.json.
/// </summary>
internal static class CredentialStore
{
    private static string PathFor(Guid serverId, string kind) => Path.Combine(AppPaths.CredentialsDir, $"{serverId:N}.{kind}.bin");

    private static void Save(Guid serverId, string kind, string value)
    {
        var plainBytes = Encoding.UTF8.GetBytes(value);
        var encrypted = ProtectedData.Protect(plainBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(PathFor(serverId, kind), encrypted);
    }

    private static string? Read(Guid serverId, string kind)
    {
        var path = PathFor(serverId, kind);
        if (!File.Exists(path)) return null;
        try
        {
            var encrypted = File.ReadAllBytes(path);
            var plain = ProtectedData.Unprotect(encrypted, optionalEntropy: null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            return null;
        }
    }

    private static void Delete(Guid serverId, string kind)
    {
        var path = PathFor(serverId, kind);
        if (File.Exists(path)) File.Delete(path);
    }

    public static void SavePassword(Guid serverId, string password) => Save(serverId, "password", password);
    public static string? ReadPassword(Guid serverId) => Read(serverId, "password");
    public static void DeletePassword(Guid serverId) => Delete(serverId, "password");
    public static bool HasPassword(Guid serverId) => ReadPassword(serverId) is not null;
}
