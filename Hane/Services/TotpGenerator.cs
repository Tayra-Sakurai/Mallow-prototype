// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Hane.Services
{
    public static class TotpGenerator
    {
        public static uint GenerateTotp(byte[] key, int length, AlgoName algo)
        {
            long time = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30L;
            byte[] tBytes = BitConverter.GetBytes(time);

            byte[] bytes = algo switch
            {
                AlgoName.SHA1 => HMACSHA1.HashData(key, tBytes),
                AlgoName.SHA256 => HMACSHA256.HashData(key, tBytes),
                AlgoName.SHA512 => HMACSHA512.HashData(key, tBytes),
                _ => throw new InvalidOperationException("Invalid algorithm."),
            };

            return Truncate(bytes, length);
        }

        private static uint Truncate(byte[] mac, int length)
        {
            Debug.WriteLine(mac.Length);
            byte lastByte = mac[^1];
            Debug.WriteLine(lastByte.ToString("X4"));
            byte comp = Convert.ToByte(0x000F);
            Debug.WriteLine(comp.ToString("X4"));
            int offset = lastByte & comp;
            Debug.WriteLine(offset);
            uint pValue = BitConverter.ToUInt32(mac, offset);
            Debug.WriteLine(pValue.ToString("X8"));
            uint comp2 = 0x7FFFFFFFu;
            uint val = pValue & comp2;
            Debug.WriteLine(val.ToString("X8"));
            Debug.WriteLine(val);
            return val % Constants.Constants.Pow10Numbers[length];
        }

        public static uint GenerateTotpWithProtectedKey(byte[] protectedKey, int length, AlgoName algo)
        {
            byte[] decryptedKey = ProtectedData.Unprotect(
                protectedKey,
                Constants.Constants.AppEntropy,
                DataProtectionScope.CurrentUser);

            return GenerateTotp(decryptedKey, length, algo);
        }
    }
}
