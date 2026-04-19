# Password Vault

A Windows desktop password manager built with WPF and .NET 10. Passwords are stored in an AES-256 encrypted SQLite database, protected by a master password. Windows Hello (fingerprint/PIN/face) is supported for quick unlock after the initial login.

## Features

- AES-256-GCM encrypted vault via SQLCipher
- Master password with PBKDF2-SHA256 (600,000 iterations) key derivation
- Windows Hello biometric/PIN quick unlock
- Add, edit, and delete entries (title, username, password, URL, notes)
- Search/filter entries from the sidebar
- Dark UI built with WPF

## Requirements

- Windows 10 version 1809 (build 17763) or later
- x64 architecture

## Installation (Pre-built)

1. Download the latest release from the [Releases](../../releases) page.
2. Extract the zip to any folder.
3. Run `PasswordVault.exe`.

No installer required. Data is stored in `%LocalAppData%\PasswordVault\` and is never placed next to the executable.

## Building from Source

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Steps

```bash
git clone https://github.com/your-username/password-vault.git
cd password-vault/PasswordVaultCS
dotnet build -c Release
```

The output will be in `PasswordVaultCS/bin/Release/net10.0-windows10.0.17763.0/`.

To produce a self-contained single-file executable:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Data Storage

All vault data is kept outside the application folder:

| File | Location |
|------|----------|
| Encrypted database | `%LocalAppData%\PasswordVault\vault.db` |
| Wrapped key file | `%LocalAppData%\PasswordVault\vault.key` |
| Windows Hello key | `%LocalAppData%\PasswordVault\vault.hellokey` |

The key file is additionally protected with Windows DPAPI (`ProtectedData`), so it is tied to your Windows user account.

## First Run

On first launch you will be prompted to create a master password. This password is never stored — only a PBKDF2 hash is used to verify it and unwrap the database key. **If you forget your master password and have no Windows Hello key set up, the vault cannot be recovered.**

## Credits

This file was made and brought to you by TTCL (https://github.com/ttcl0) and DignityDC (https://github.com/dignitydc)