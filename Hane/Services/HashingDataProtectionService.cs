// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Models;
using System.Security.Cryptography;

namespace Hane.Services
{
    public class HashingDataProtectionService(IKeyManagingService keyManagingService) : IHashingDataProtectionService
    {
        private readonly IKeyManagingService keyManagingService = keyManagingService;

        public async Task<HashingData> GenerateHashingDataAsync(RawHashingData data)
        {
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(
                data.SecretKey,
                entropy,
                DataProtectionScope.CurrentUser);
            string[] labelComponents = data.Label.Split(':', 2);
            if (labelComponents.Length == 2)
                return new()
                {
                    Algorithm = data.AlgoName,
                    SecretKeyEncrypted = protectedKey,
                    Name = labelComponents[1],
                    Issuer = data.Issuer,
                    IssuerFromLabel = labelComponents[0],
                    TotpLength = data.Digits,
                    Period = data.Period,
                };

            return new()
            {
                Algorithm = data.AlgoName,
                SecretKeyEncrypted = protectedKey,
                Name = string.Empty,
                Issuer = data.Issuer,
                IssuerFromLabel = labelComponents[0],
                TotpLength = data.Digits,
                Period = data.Period,
            };
        }

        public async Task<RawHashingData> UnprotectHashingDataAsync(HashingData data)
        {
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] unprotectedKey = ProtectedData.Unprotect(
                data.SecretKeyEncrypted,
                entropy,
                DataProtectionScope.CurrentUser);

            return new(
                unprotectedKey,
                data.Issuer,
                data.Algorithm,
                data.TotpLength,
                $"{data.IssuerFromLabel}:{data.Name}",
                data.Period);
        }
    }
}

