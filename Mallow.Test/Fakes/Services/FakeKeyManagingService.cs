// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using System.Security.Cryptography;

namespace Mallow.Test.Fakes.Services
{
    public sealed class FakeKeyManagingService : IKeyManagingService
    {
        private byte[]? secret;

        public FakeKeyManagingService(byte[]? initialSecret = null)
        {
            secret = initialSecret is not null
                ? (byte[])initialSecret.Clone()
                : RandomNumberGenerator.GetBytes(32);
        }

        public bool HasSecret => secret is not null;

        public Task SaveSecretAsync(byte[] plainKey)
        {
            ArgumentNullException.ThrowIfNull(plainKey);
            secret = (byte[])plainKey.Clone();
            return Task.CompletedTask;
        }

        public Task<byte[]> ReadSecretAsync()
        {
            if (secret is null)
            {
                throw new KeyNotFoundException("No secret key has been stored.");
            }

            return Task.FromResult(secret);
        }
    }
}

