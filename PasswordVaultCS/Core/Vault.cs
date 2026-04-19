using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Windows.Security.Credentials.UI;

namespace PasswordVault.Core;

internal enum HelloUnlockResult { Success, NotAvailable, Cancelled, Error }

[SupportedOSPlatform("windows")]
internal sealed class Vault : IDisposable
{
    private static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PasswordVault", "vault.db");

    private readonly VaultDatabase _db = new();

    internal void Unlock(string password)
    {
        var key = KeyStore.DeriveOrLoad(password);
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        _db.Open(DbPath, key);
    }

    internal bool VaultExists()   => KeyStore.VaultExists();
    internal bool HelloKeyExists() => KeyStore.HelloKeyExists();

    [SupportedOSPlatform("windows10.0.17763.0")]
    internal async Task<HelloUnlockResult> TryUnlockWithHelloAsync()
    {
        try
        {
            var available = await UserConsentVerifier.CheckAvailabilityAsync();
            if (available != UserConsentVerifierAvailability.Available)
                return HelloUnlockResult.NotAvailable;

            var result = await UserConsentVerifier.RequestVerificationAsync("Unlock Password Vault");
            if (result != UserConsentVerificationResult.Verified)
                return HelloUnlockResult.Cancelled;

            var key = KeyStore.LoadHelloKey();
            Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
            _db.Open(DbPath, key);
            return HelloUnlockResult.Success;
        }
        catch
        {
            return HelloUnlockResult.Error;
        }
    }

    internal IReadOnlyList<EntryRecord> Entries => _db.LoadAll();

    internal void Add(EntryRecord rec)    => _db.Insert(rec);
    internal void Update(EntryRecord rec) => _db.Update(rec);
    internal void Delete(long id)         => _db.Delete(id);

    public void Dispose() => _db.Dispose();
}
