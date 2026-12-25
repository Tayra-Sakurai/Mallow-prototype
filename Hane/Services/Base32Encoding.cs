// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Text;

namespace Hane.Services
{
    /// <summary>
    /// The encoding and decoding service class for RFC 4648 Base32.
    /// </summary>
    public static class Base32Encoding
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const char PaddingChar = '=';
        private const int BitsPerByte = 8;
        private const int BitsPerChar = 5;
        private const int CharBlockSize = 8;

        /// <summary>
        /// Encodes a byte array into an RFC 4648 Base32 string.
        /// </summary>
        /// <param name="data">The binary data to encode.</param>
        /// <param name="includePadding">
        /// <see langword="true"/> to include RFC 4648 Section 3.2 <c>=</c> padding characters;
        /// <see langword="false"/> to omit padding (as recommended for <c>otpauth://</c> URIs).
        /// </param>
        /// <returns>The Base32-encoded string.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
        public static string Encode(byte[] data, bool includePadding = true)
        {
            ArgumentNullException.ThrowIfNull(data);

            if (data.Length == 0)
            {
                return string.Empty;
            }

            long unpaddedLength = (((long)data.Length * BitsPerByte) + (BitsPerChar - 1)) / BitsPerChar;
            long paddedLength = ((unpaddedLength + (CharBlockSize - 1)) / CharBlockSize) * CharBlockSize;
            int capacity = checked((int)(includePadding ? paddedLength : unpaddedLength));

            StringBuilder result = new StringBuilder(capacity);
            int buffer = 0;
            int bitsLeft = 0;

            foreach (byte currentByte in data)
            {
                buffer = (buffer << BitsPerByte) | currentByte;
                bitsLeft += BitsPerByte;

                while (bitsLeft >= BitsPerChar)
                {
                    bitsLeft -= BitsPerChar;
                    int index = (buffer >> bitsLeft) & 0x1F;
                    result.Append(Alphabet[index]);
                    buffer &= (1 << bitsLeft) - 1;
                }
            }

            if (bitsLeft > 0)
            {
                int index = (buffer << (BitsPerChar - bitsLeft)) & 0x1F;
                result.Append(Alphabet[index]);
            }

            if (includePadding)
            {
                while ((result.Length % CharBlockSize) != 0)
                {
                    result.Append(PaddingChar);
                }
            }

            return result.ToString();
        }

        /// <summary>
        /// Decodes an RFC 4648 Base32 string into its binary representation.
        /// Both padded and unpadded inputs are accepted; lowercase characters, whitespace,
        /// invalid padding, and non-zero canonical trailing bits are rejected.
        /// </summary>
        /// <param name="encoded">The Base32-encoded string to decode.</param>
        /// <returns>The decoded bytes.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="encoded"/> is <see langword="null"/>.</exception>
        /// <exception cref="FormatException"><paramref name="encoded"/> is not valid RFC 4648 Base32.</exception>
        public static byte[] Decode(string encoded)
        {
            ArgumentNullException.ThrowIfNull(encoded);

            if (encoded.Length == 0)
            {
                return [];
            }

            int firstPaddingIndex = encoded.IndexOf(PaddingChar);
            int dataLength = encoded.Length;

            if (firstPaddingIndex >= 0)
            {
                if ((encoded.Length % CharBlockSize) != 0)
                {
                    throw new FormatException("Padded Base32 string length must be a multiple of 8.");
                }

                for (int i = firstPaddingIndex; i < encoded.Length; i++)
                {
                    if (encoded[i] != PaddingChar)
                    {
                        throw new FormatException($"Unexpected character '{encoded[i]}' after padding at index {i}.");
                    }
                }

                if (firstPaddingIndex == 0)
                {
                    throw new FormatException("Base32 string must not consist solely of padding characters.");
                }

                dataLength = firstPaddingIndex;
            }

            int remainder = dataLength % CharBlockSize;
            if ((remainder != 0) && (remainder != 2) && (remainder != 4) && (remainder != 5) && (remainder != 7))
            {
                throw new FormatException($"Invalid Base32 data length {dataLength}.");
            }

            int outputLength = (int)(((long)dataLength * BitsPerChar) / BitsPerByte);
            byte[] output = new byte[outputLength];
            int buffer = 0;
            int bitsLeft = 0;
            int outputIndex = 0;

            for (int i = 0; i < dataLength; i++)
            {
                char currentChar = encoded[i];
                int value = DecodeChar(currentChar);
                if (value < 0)
                {
                    throw new FormatException($"Invalid RFC 4648 Base32 character '{currentChar}' at index {i}.");
                }

                buffer = (buffer << BitsPerChar) | value;
                bitsLeft += BitsPerChar;

                if (bitsLeft >= BitsPerByte)
                {
                    bitsLeft -= BitsPerByte;
                    output[outputIndex] = (byte)(buffer >> bitsLeft);
                    outputIndex++;
                    buffer &= (1 << bitsLeft) - 1;
                }
            }

            if ((bitsLeft > 0) && (buffer != 0))
            {
                throw new FormatException("Invalid non-zero trailing padding bits in Base32 string.");
            }

            return output;
        }

        private static int DecodeChar(char value)
        {
            return value switch
            {
                >= 'A' and <= 'Z' => value - 'A',
                >= '2' and <= '7' => (value - '2') + 26,
                _ => -1,
            };
        }
    }
}
