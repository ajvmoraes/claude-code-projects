using System;
using System.Security.Cryptography;
using System.Text;

namespace VeivoSSH.Storage;

/// <summary>
/// PBKDF2 (HMAC-SHA256) + AES-256-GCM, matching the Mac/iOS apps' algorithm and wire
/// format exactly (12-byte nonce || ciphertext || 16-byte tag, base64) so a backup
/// exported from one platform can be imported on another.
/// </summary>
internal static class CryptoService
{
    public const int Pbkdf2Iterations = 200_000;
    public const int SaltLength = 16;
    private const int NonceLength = 12;
    private const int TagLength = 16;

    public static byte[] RandomSalt()
    {
        var bytes = new byte[SaltLength];
        RandomNumberGenerator.Fill(bytes);
        return bytes;
    }

    private static byte[] DeriveKey(string passphrase, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(passphrase), salt, iterations, HashAlgorithmName.SHA256, 32);

    public static string? Encrypt(string plaintext, string passphrase, byte[] salt, int iterations)
    {
        try
        {
            var key = DeriveKey(passphrase, salt, iterations);
            var nonce = new byte[NonceLength];
            RandomNumberGenerator.Fill(nonce);

            var plainBytes = Encoding.UTF8.GetBytes(plaintext);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[TagLength];

            using var aes = new AesGcm(key, TagLength);
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            var combined = new byte[NonceLength + cipherBytes.Length + TagLength];
            Buffer.BlockCopy(nonce, 0, combined, 0, NonceLength);
            Buffer.BlockCopy(cipherBytes, 0, combined, NonceLength, cipherBytes.Length);
            Buffer.BlockCopy(tag, 0, combined, NonceLength + cipherBytes.Length, TagLength);
            return Convert.ToBase64String(combined);
        }
        catch
        {
            return null;
        }
    }

    public static string? Decrypt(string base64, string passphrase, byte[] salt, int iterations)
    {
        try
        {
            var combined = Convert.FromBase64String(base64);
            if (combined.Length < NonceLength + TagLength) return null;

            var nonce = new byte[NonceLength];
            Buffer.BlockCopy(combined, 0, nonce, 0, NonceLength);
            int cipherLength = combined.Length - NonceLength - TagLength;
            var cipherBytes = new byte[cipherLength];
            Buffer.BlockCopy(combined, NonceLength, cipherBytes, 0, cipherLength);
            var tag = new byte[TagLength];
            Buffer.BlockCopy(combined, NonceLength + cipherLength, tag, 0, TagLength);

            var key = DeriveKey(passphrase, salt, iterations);
            var plainBytes = new byte[cipherLength];
            using var aes = new AesGcm(key, TagLength);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }
}
