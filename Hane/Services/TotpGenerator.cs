// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Hane.Services
{
    public static class TotpGenerator
    {
        internal static uint GenerateTotpAt(byte[] key, int length, AlgoName algo, DateTimeOffset time)
        {
            long unixTime = time.ToUnixTimeSeconds() / 30L;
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

        public static uint GenerateTotp(byte[] key, int length, AlgoName algo)
        {
            DateTimeOffset time = DateTimeOffset.UtcNow;
            return GenerateTotpAt(key, length, algo, time);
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

        internal static uint GenerateTotpWithProtectedKeyAt(byte[] protectedKey, int length, AlgoName algo, DateTimeOffset time)
        {
            byte[] decryptedKey = ProtectedData.Unprotect(
                protectedKey,
                Constants.Constants.AppEntropy,
                DataProtectionScope.CurrentUser);

            return GenerateTotpAt(decryptedKey, length, algo, time);
        }

        public static uint GenerateTotpWithProtectedKey(byte[] protectedKey, int length, AlgoName algo)
        {
            DateTimeOffset time = DateTimeOffset.UtcNow;
            return GenerateTotpWithProtectedKeyAt(protectedKey, length, algo, time);
        }
    }
}
