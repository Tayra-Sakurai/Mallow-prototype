// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using Windows.Foundation.Collections;
using Windows.Security.Credentials;

namespace Hane.Services
{
    public partial class WindowsKeyManagingService : IKeyManagingService
    {
        private const string KEY_NAME = "HaneMasterKey";
        private const string KEY_SETTING_NAME = "SecretKey";
        private const string SALT_SETTING_NAME = "Salt";
        private const int TAG_LENGTH = 16;
        private const int NONCE_LENGTH = 12;
        private const int KEY_LENGTH = 32;
        private const int PBKDF2_ITERATIONS = 210_000;

        private static readonly byte[] challengeBytes = Encoding.UTF8.GetBytes("com.app.Mallow.secretstore.kek");
        private static readonly HashAlgorithmName hashAlgorithm = HashAlgorithmName.SHA512;

        private byte[]? decryptedKey;

        public bool HasSecret
        {
            get
            {
                IPropertySet settingValues = Microsoft.Windows.Storage.ApplicationData.GetDefault().LocalSettings.Values;
                return settingValues.TryGetValue(SALT_SETTING_NAME, out object? saltObj)
                    && saltObj is byte[] { Length: > 0 }
                    && settingValues.TryGetValue(KEY_SETTING_NAME, out object? keyObj)
                    && keyObj is byte[] { Length: >= NONCE_LENGTH + TAG_LENGTH };
            }
        }

        private static async Task<KeyCredential> GetKeyCredentialAsync()
        {
            KeyCredentialRetrievalResult openResult = await KeyCredentialManager.OpenAsync(KEY_NAME);
            if (openResult.Status == KeyCredentialStatus.Success)
                return openResult.Credential;

            KeyCredentialRetrievalResult creationResult = await KeyCredentialManager.RequestCreateAsync(
                KEY_NAME,
                KeyCredentialCreationOption.ReplaceExisting);

            if (creationResult.Status != KeyCredentialStatus.Success)
                throw new UnauthorizedAccessException("Windows Hello must be enabled.");

            return creationResult.Credential;
        }

        private static async Task<byte[]> DeriveKeyEncryptionKeyAsync(KeyCredential keyCredential, byte[] salt)
        {
            KeyCredentialOperationResult operationResult = await keyCredential.RequestSignAsync(challengeBytes.AsBuffer());
            if (operationResult.Status == KeyCredentialStatus.Success)
            {
                byte[] bufferBytes = operationResult.Result.ToArray();

                try
                {
                    return Rfc2898DeriveBytes.Pbkdf2(
                        bufferBytes,
                        salt,
                        PBKDF2_ITERATIONS,
                        hashAlgorithm,
                        KEY_LENGTH);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(bufferBytes);
                }
            }

            throw new UnauthorizedAccessException("Key creadential is needed.");
        }

        public async Task SaveSecretAsync(byte[] key)
        {
            ArgumentNullException.ThrowIfNull(key);

            if (!await KeyCredentialManager.IsSupportedAsync())
                throw new InvalidOperationException("Windows Hello is required.");

            KeyCredential credential = await GetKeyCredentialAsync();
            IPropertySet settingValues = Microsoft.Windows.Storage.ApplicationData.GetDefault().LocalSettings.Values;
            byte[] salt = settingValues.TryGetValue(SALT_SETTING_NAME, out object? saltObj) && saltObj is byte[] { Length: > 0 } existingSalt
                ? existingSalt
                : RandomNumberGenerator.GetBytes(32);
            byte[] kek = await DeriveKeyEncryptionKeyAsync(credential, salt);

            try
            {
                byte[] nonce = RandomNumberGenerator.GetBytes(NONCE_LENGTH);
                byte[] tag = new byte[TAG_LENGTH];
                byte[] cipherBytes = new byte[key.Length];

                using (AesGcm aesGcm = new(kek, TAG_LENGTH))
                    aesGcm.Encrypt(nonce, key, cipherBytes, tag);

                byte[] payload = new byte[NONCE_LENGTH + TAG_LENGTH + key.Length];
                nonce.CopyTo(payload, 0);
                tag.CopyTo(payload, NONCE_LENGTH);
                cipherBytes.CopyTo(payload, NONCE_LENGTH + TAG_LENGTH);

                settingValues[SALT_SETTING_NAME] = salt;
                settingValues[KEY_SETTING_NAME] = payload;
                decryptedKey = (byte[])key.Clone();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(kek);
            }
        }

        public async Task<byte[]> ReadSecretAsync()
        {
            if (decryptedKey is not null)
                return decryptedKey;

            IPropertySet settingValues = Microsoft.Windows.Storage.ApplicationData.GetDefault().LocalSettings.Values;
            if (!settingValues.TryGetValue(SALT_SETTING_NAME, out object? saltObj) || saltObj is not byte[] { Length: > 0 } salt)
                throw new KeyNotFoundException("Master key salt was not found.");

            if (!settingValues.TryGetValue(KEY_SETTING_NAME, out object? encryptedKeyObj) || encryptedKeyObj is not byte[] encryptedKey)
                throw new KeyNotFoundException("Encrypted master key was not found.");

            if (encryptedKey.Length < NONCE_LENGTH + TAG_LENGTH)
                throw new CryptographicException("Encrypted master key payload is invalid.");

            if (!await KeyCredentialManager.IsSupportedAsync())
                throw new InvalidOperationException("Windows Hello is required.");

            KeyCredential credential = await GetKeyCredentialAsync();
            byte[] kek = await DeriveKeyEncryptionKeyAsync(credential, salt);

            try
            {
                byte[] nonce = encryptedKey[..NONCE_LENGTH];
                byte[] tag = encryptedKey[NONCE_LENGTH..(NONCE_LENGTH + TAG_LENGTH)];
                byte[] cipherBytes = encryptedKey[(NONCE_LENGTH + TAG_LENGTH)..];
                byte[] key = new byte[cipherBytes.Length];

                using (AesGcm aes = new(kek, TAG_LENGTH))
                    aes.Decrypt(
                        nonce,
                        cipherBytes,
                        tag,
                        key);

                decryptedKey = key;
                return decryptedKey;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(kek);
            }
        }
    }
}
