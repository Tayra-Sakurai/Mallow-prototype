// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Hane.Models
{
    public class RawHashingData(byte[] secretKey, string? issuer = null, AlgoName? algoName = null, int digits = 6, string? label = null)
    {
        public byte[] SecretKey { get; set; } = secretKey;
        public string Issuer { get; set; } = issuer ?? string.Empty;
        public AlgoName AlgoName { get; set; } = algoName ?? AlgoName.SHA1;
        public string Label { get; set; } = label ?? string.Empty;
        public int Digits { get; set; } = digits;

        public static HashingData GenerateHashingData(RawHashingData data)
        {
            byte[] protectedKey = ProtectedData.Protect(
                data.SecretKey,
                Constants.Constants.AppEntropy,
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
                };

            return new()
            {
                Algorithm = data.AlgoName,
                SecretKeyEncrypted = protectedKey,
                Name = string.Empty,
                Issuer = data.Issuer,
                IssuerFromLabel = labelComponents[0],
                TotpLength = data.Digits,
            };
        }

        public static RawHashingData UnprotectHashingData(HashingData data)
        {
            byte[] unprotectedKey = ProtectedData.Unprotect(
                data.SecretKeyEncrypted,
                Constants.Constants.AppEntropy,
                DataProtectionScope.CurrentUser);

            return new(
                unprotectedKey,
                data.Issuer,
                data.Algorithm,
                data.TotpLength,
                $"{data.IssuerFromLabel}:{data.Name}");
        }
    }
}
