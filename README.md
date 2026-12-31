# Mallow

Welcome to Mallow!

Mallow is an OATH-TOTP authenticator desktop application built with C#, .NET 11, WinUI 3, and the Windows App SDK.

> [!IMPORTANT]
> `v1.0.0-beta.6` (pre-release prototype). The UI is currently localized in Japanese (`ja-JP`). Windows Hello is required to protect and unlock stored secrets.

## Table of Contents

- [Core Features](#core-features)
- [Current Scope & Limitations](#current-scope--limitations)
- [Installation](#installation)
  - [System Requirements](#system-requirements)
  - [Installation Steps](#installation-steps)
- [OTP Generation](#otp-generation)
- [Storage & Security](#storage--security)
- [Project Structure](#project-structure)
- [Building & Testing](#building--testing)
- [Contributing & Policies](#contributing--policies)
- [License and Liabilities](#license-and-liabilities)

## Core Features

- **OATH-TOTP Generation**: Generates time-based one-time passwords from `otpauth://totp/...` URIs supporting **SHA-1**, **SHA-256**, and **SHA-512**, **6 to 8 digits**, and customizable positive integer **time steps (`period`)** (defaulting to **30 seconds**).
- **Multiple Import Methods**:
  - **Manual URI Entry**: Paste an `otpauth://` URI in the Add dialog, parse it, and review or adjust the label and issuer before saving.
  - **QR Code Import**: Select a `.png`, `.jpg`, or `.jpeg` image file containing an `otpauth://` QR code (decoded with `ZXing.Net`).
  - **Protocol Activation**: Launch Mallow directly from `otpauth://` links; activations are redirected to a single running instance and queued cleanly if another dialog is open or the UI is still loading.
- **QR Code Display & Export**: Generate and display a QR code for any saved entry (preserving its configured algorithm, digits, and `period`) and save it as a **JPEG** (`.jpg`/`.jpeg`) or **PNG** (`.png`) file.
- **Account Management**: View saved entries with live local date/time and a per-entry countdown ring matching each entry's `period`, reload/sync the list, copy the current TOTP code to the clipboard, and remove entries.
- **Layered Local Security**: Persists credentials locally in SQLite with secret keys encrypted per Windows user via DPAPI using additional entropy from a Windows Hello-protected master key.

## Current Scope & Limitations

- **TOTP only**: HOTP (`otpauth://hotp/...`) URIs are not currently supported.
- **Windows Hello requirement**: Windows Hello (`KeyCredentialManager`) must be supported and configured to create and unlock the master key used to protect stored secrets.
- **Localization**: Default UI resources are currently provided in Japanese (`ja-JP`, under `Mallow/Strings/ja-JP/Resources.resw`).

## Installation

### System Requirements

This application targets Windows 11 because it uses WinUI 3 and Windows App SDK features. Both the Windows App SDK and .NET runtime are packaged as self-contained in release publish profiles (separate .NET installation is not required).

- **Operating System**: Windows 11 21H2 (`10.0.22000.0`) or later
- **Architectures**: `x64`, `x86`, `ARM64`
- **Security Prerequisite**: Windows Hello must be enabled/supported on the device (`KeyCredentialManager`)

### Installation Steps

This application is signed with a self-signed certificate.

1. Download the MSIX installer package and the certificate file from the [Releases page](https://github.com/Tayra-Sakurai/Mallow-prototype/releases).
2. Install the certificate file into **your machine's trusted certificate store**.
3. Run the MSIX installer to install Mallow.

## OTP Generation

Mallow parses and generates `otpauth://totp/...` URIs (supporting `secret`, `algorithm`, `digits`, `period`, and `issuer` parameters) using Base32 decoding/encoding and computes HMAC-based TOTPs with:

- **Algorithms**: `SHA1` (default), `SHA256`, `SHA512`
- **Digits**: `6` (default), `7`, or `8`
- **Period**: Any positive integer in seconds (`30` default), tracked independently per entry

Entries can be added from a URI string, from a QR code image file, or via `otpauth://` protocol launch.

## Storage & Security

- Credentials are stored locally in an Entity Framework Core SQLite database (`Hane.sqlite3`) inside the application's local data folder, with automatic migrations applied on launch.
- On first launch, Mallow generates a random 32-byte master key, derives a 256-bit key encryption key (KEK) from a Windows Hello `KeyCredential` (`HaneMasterKey`) signature using **PBKDF2-HMAC-SHA512** (210,000 iterations) with a random 32-byte salt, and encrypts the master key with **AES-256-GCM** (12-byte nonce, 16-byte authentication tag). The encrypted payload and salt are stored in application `LocalSettings`.
- On subsequent launches, the master key is unlocked via Windows Hello and cached in memory for the session. Upgrading across the migration introducing this scheme (`ClearDatabase`) clears previously stored entries.
- Each entry's secret key is encrypted using Windows DPAPI (`System.Security.Cryptography.ProtectedData` with `DataProtectionScope.CurrentUser`) with the unlocked master key supplied as additional entropy before being persisted to SQLite.
- Note that exporting a QR code creates an image containing the unencrypted `otpauth://` URI—handle exported images securely.

## Project Structure

The solution (`Mallow.slnx`) is organized into three projects:

| Project | Description |
| --- | --- |
| `Mallow/` | Packaged WinUI 3 desktop application (Mica backdrop, custom `TitleBar`, single-instance lifecycle, master key initialization on launch, `otpauth://` protocol registration, queued dialogs, and localization resources). |
| `Hane/` | Shared backend class library containing MVVM ViewModels (`CommunityToolkit.Mvvm`), EF Core SQLite `HaneContext` and migrations (including per-entry `Period` support), Windows Hello/PBKDF2/AES-GCM key management (`WindowsKeyManagingService`), DPAPI secret protection (`HashingDataProtectionService`), TOTP/Base32/`otpauth://` services, QR code reading/generation (`ZXing.Net`), and protocol URI handling. |
| `Mallow.Test/` | Packaged MSTest unit test application covering `HaneContext`, services (including DPAPI/key-entropy protection, URI parsing, Base32, TOTP, and QR code services), and ViewModels. |

## Building & Testing

### Prerequisites

- Windows 11 with the .NET 11 SDK and Windows App SDK build tools installed.

### Common Commands

```powershell
# Restore all projects in the solution
dotnet restore Mallow.slnx

# Build the desktop app
dotnet build Mallow -c Debug -p:Platform=x64

# Run the unit tests
dotnet test Mallow.Test -c Debug -p:Platform=x64

# Verify code formatting
dotnet format Mallow.slnx --verify-no-changes
```

## Contributing & Policies

- [Contributing Guidelines](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Security Policy](SECURITY.md)
- [Accessibility & UI Policy](ACCESSIBILITY.md)

## License and Liabilities

This application is a TOTP generator.<br />
Copyright &copy; 2026 Tayra Sakurai

This program is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

You should have received a copy of the GNU Affero General Public License along with this program. If not, see <https://www.gnu.org/licenses/>.
