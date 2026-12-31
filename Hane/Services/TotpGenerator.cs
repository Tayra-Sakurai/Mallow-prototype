// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Hane.Services
{
    public class TotpGenerator(IKeyManagingService keyManagingService) : ITotpGeneratorService
    {
        private readonly IKeyManagingService keyManagingService = keyManagingService;

        internal static uint GenerateTotpAt(byte[] key, int length, AlgoName algo, DateTimeOffset time, int period)
        {
            long unixTime = time.ToUnixTimeSeconds() / period;
            byte[] tBytes = BitConverter.GetBytes(unixTime);

            if (BitConverter.IsLittleEndian)
                Array.Reverse(tBytes);

            byte[] bytes = algo switch
            {
                AlgoName.SHA1 => HMACSHA1.HashData(key, tBytes),
                AlgoName.SHA256 => HMACSHA256.HashData(key, tBytes),
                AlgoName.SHA512 => HMACSHA512.HashData(key, tBytes),
                _ => throw new InvalidOperationException("Invalid algorithm."),
            };

            return Truncate(bytes, length);
        }

        public static uint GenerateTotp(byte[] key, int length, AlgoName algo, int period)
        {
            DateTimeOffset time = DateTimeOffset.UtcNow;
            return GenerateTotpAt(key, length, algo, time, period);
        }

        private static uint Truncate(byte[] mac, int length)
        {
            byte lastByte = mac[^1];
            byte comp = Convert.ToByte(0x000F);
            int offset = lastByte & comp;

            byte[] fourBytes = mac[offset..(offset + 4)];

            if (BitConverter.IsLittleEndian)
                Array.Reverse(fourBytes);

            uint pValue = BitConverter.ToUInt32(fourBytes, 0);

            uint comp2 = 0x7FFFFFFFu;
            uint val = pValue & comp2;
            return val % Constants.Constants.Pow10Numbers[length];
        }

        internal async Task<uint> GenerateTotpWithProtectedKeyAtAsync(byte[] protectedKey, int length, AlgoName algo, DateTimeOffset time, int period)
        {
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] decryptedKey = ProtectedData.Unprotect(
                protectedKey,
                entropy,
                DataProtectionScope.CurrentUser);

            return GenerateTotpAt(decryptedKey, length, algo, time, period);
        }

        public Task<uint> GenerateTotpWithProtectedKeyAsync(byte[] protectedKey, int length, AlgoName algo, int period)
        {
            DateTimeOffset time = DateTimeOffset.UtcNow;
            return GenerateTotpWithProtectedKeyAtAsync(protectedKey, length, algo, time, period);
        }
    }
}
