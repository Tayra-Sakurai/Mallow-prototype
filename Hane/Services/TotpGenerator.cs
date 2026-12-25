using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Hane.Services
{
    public class TotpGenerator : ITotpGenerator
    {
        public uint GenerateTotp(byte[] key, int length, AlgoName algo)
        {
            HMAC hmac;

            hmac = algo switch
            {
                AlgoName.SHA1 => new HMACSHA1(key),
                AlgoName.SHA256 => new HMACSHA256(key),
                AlgoName.SHA512 => new HMACSHA512(key),
                _ => throw new InvalidOperationException("Specify the algorithm."),
            };

            long time = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            byte[] tBytes = BitConverter.GetBytes(time);

            byte[] bytes = hmac.ComputeHash(tBytes);
            return Truncate(bytes, length);
        }

        private static uint Truncate(byte[] mac, int length)
        {
            byte lastByte = mac[^1];
            byte comp = Convert.ToByte(0x0F);
            int offset = lastByte & comp;
            uint pValue = BitConverter.ToUInt32(mac, offset);
            uint comp2 = 0x7Fu;
            uint val = pValue & comp2;
            return val % Constants.Constants.Pow10Numbers[length];
        }
    }
}
