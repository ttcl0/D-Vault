using System;
using System.IO;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace PasswordVault.Core;

[SupportedOSPlatform("windows")]
internal static class KeyStore
{
    private static readonly string _keyFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PasswordVault", "vault.key");

    private static readonly string _helloKeyFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PasswordVault", "vault.hellokey");

    internal static bool VaultExists() => File.Exists(_keyFile);
    internal static bool HelloKeyExists() => File.Exists(_helloKeyFile);

    internal static byte[] DeriveOrLoad(string password)
    {
        var dir = Path.GetDirectoryName(_keyFile)!;
        Directory.CreateDirectory(dir);

        if (File.Exists(_keyFile))
        {
            var blob = File.ReadAllBytes(_keyFile);
            var plain = ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser);

            var storedHash = plain[..32];
            var salt       = plain[32..64];
            var wrappedKey = plain[64..];

            var check = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password), salt, 600_000,
                HashAlgorithmName.SHA256, 32);

            if (!CryptographicOperations.FixedTimeEquals(storedHash, check))
                throw new UnauthorizedAccessException("Invalid master password.");

            var kek    = DeriveKek(password, salt);
            var dbKey  = AesUnwrap(wrappedKey, kek);
            SaveHelloKey(dbKey);
            return dbKey;
        }
        else
        {
            var salt   = RandomNumberGenerator.GetBytes(32);
            var dbKey  = RandomNumberGenerator.GetBytes(32);
            var hash   = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password), salt, 600_000,
                HashAlgorithmName.SHA256, 32);

            var kek        = DeriveKek(password, salt);
            var wrappedKey = AesWrap(dbKey, kek);

            using var ms = new MemoryStream();
            ms.Write(hash);
            ms.Write(salt);
            ms.Write(wrappedKey);
            var plain = ms.ToArray();

            var blob = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_keyFile, blob);

            SaveHelloKey(dbKey);
            return dbKey;
        }
    }

    internal static void SaveHelloKey(byte[] dbKey)
    {
        var dir = Path.GetDirectoryName(_helloKeyFile)!;
        Directory.CreateDirectory(dir);
        var blob = ProtectedData.Protect(dbKey, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_helloKeyFile, blob);
    }

    internal static byte[] LoadHelloKey()
    {
        var blob = File.ReadAllBytes(_helloKeyFile);
        return ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser);
    }

    private static byte[] DeriveKek(string password, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password + ":kek"), salt, 600_000,
            HashAlgorithmName.SHA256, 32);

    private static byte[] AesWrap(byte[] data, byte[] key)
    {
        var iv = RandomNumberGenerator.GetBytes(12);
        using var aes = new AesGcm(key, 16);
        var cipher = new byte[data.Length];
        var tag    = new byte[16];
        aes.Encrypt(iv, data, cipher, tag);
        var result = new byte[12 + data.Length + 16];
        iv.CopyTo(result, 0);
        cipher.CopyTo(result, 12);
        tag.CopyTo(result, 12 + data.Length);
        return result;
    }

    private static byte[] AesUnwrap(byte[] blob, byte[] key)
    {
        var iv     = blob[..12];
        var tag    = blob[^16..];
        var cipher = blob[12..^16];
        using var aes = new AesGcm(key, 16);
        var plain = new byte[cipher.Length];
        aes.Decrypt(iv, cipher, tag, plain);
        return plain;
    }
}
