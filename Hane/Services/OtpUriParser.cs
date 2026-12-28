// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using System;
using System.Globalization;
using System.Text;

namespace Hane.Services
{
    public static class OtpUriParser
    {
        private const string Scheme = "otpauth";
        private const string TotpType = "totp";
        private const string HotpType = "hotp";
        private const int DefaultDigits = 6;
        private const int DefaultPeriod = 30;
        private const int MinDigits = 6;
        private const int MaxDigits = 8;

        /// <summary>
        /// Parses the `otpauth://` URI scheme as a <see cref="RawHashingData"/> class
        /// </summary>
        /// <param name="uri">The `otpauth://` URI as a <see cref="Uri"/> object.</param>
        /// <returns>The <see cref="RawHashingData"/> instance which represents the Uri data.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="uri"/> is <see langword="null"/>.</exception>
        /// <exception cref="FormatException"><paramref name="uri"/> does not conform to <c>draft-linuxgemini-otpauth-uri-03</c>.</exception>
        /// <exception cref="NotSupportedException"><paramref name="uri"/> specifies an HOTP credential, which <see cref="RawHashingData"/> cannot represent.</exception>
        public static RawHashingData ParseUri(Uri uri)
        {
            ArgumentNullException.ThrowIfNull(uri);

            if (!uri.IsAbsoluteUri)
            {
                throw new FormatException("The otpauth URI must be an absolute URI.");
            }

            if (!string.Equals(uri.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException($"Invalid URI scheme '{uri.Scheme}'. Expected '{Scheme}'.");
            }

            if (!string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort)
            {
                throw new FormatException("The otpauth URI authority must contain only the OTP type.");
            }

            if (!string.IsNullOrEmpty(uri.Fragment))
            {
                throw new FormatException("The otpauth URI must not contain a fragment component.");
            }

            string raw = uri.OriginalString.Trim();
            int afterSchemeIndex = raw.IndexOf("://", StringComparison.Ordinal);
            if (afterSchemeIndex < 0)
            {
                throw new FormatException("The otpauth URI must contain '://'.");
            }

            int authorityStart = afterSchemeIndex + 3;
            int pathStart = raw.IndexOf('/', authorityStart);
            int queryStart = raw.IndexOf('?', authorityStart);
            if ((pathStart < 0) || ((queryStart >= 0) && (queryStart < pathStart)))
            {
                throw new FormatException("The otpauth URI must contain a '/' separator before the label.");
            }

            if (queryStart < 0)
            {
                throw new FormatException("The otpauth URI must contain a query string with the 'secret' parameter.");
            }

            string rawType = raw[authorityStart..pathStart];
            bool isTotp = string.Equals(rawType, TotpType, StringComparison.OrdinalIgnoreCase);
            bool isHotp = string.Equals(rawType, HotpType, StringComparison.OrdinalIgnoreCase);
            if (!isTotp && !isHotp)
            {
                throw new FormatException($"Invalid OTP type '{rawType}'. Expected '{TotpType}' or '{HotpType}'.");
            }

            string rawLabel = raw[(pathStart + 1)..queryStart];
            string label = Uri.UnescapeDataString(rawLabel);
            if (string.IsNullOrWhiteSpace(label))
            {
                throw new FormatException("The label entry is required and must not be empty.");
            }

            if (uri.Query.Length <= 1)
            {
                throw new FormatException("The otpauth URI query string must contain the 'secret' parameter.");
            }

            string? secretParam = null;
            string? algorithmParam = null;
            string? digitsParam = null;
            string? counterParam = null;
            string? periodParam = null;
            string? issuerParam = null;

            string query = uri.Query[1..];
            string[] pairs = query.Split('&');
            foreach (string pair in pairs)
            {
                if (pair.Length == 0)
                {
                    throw new FormatException("The otpauth URI query string contains an empty parameter.");
                }

                int equalsIndex = pair.IndexOf('=');
                if (equalsIndex <= 0)
                {
                    throw new FormatException($"Invalid query parameter '{pair}'. Expected 'name=value'.");
                }

                string key = Uri.UnescapeDataString(pair[..equalsIndex]);
                string value = Uri.UnescapeDataString(pair[(equalsIndex + 1)..]);

                switch (key)
                {
                    case "secret":
                        EnsureNotDuplicate(secretParam, "secret");
                        secretParam = value;
                        break;
                    case "algorithm":
                        EnsureNotDuplicate(algorithmParam, "algorithm");
                        algorithmParam = value;
                        break;
                    case "digits":
                        EnsureNotDuplicate(digitsParam, "digits");
                        digitsParam = value;
                        break;
                    case "counter":
                        EnsureNotDuplicate(counterParam, "counter");
                        counterParam = value;
                        break;
                    case "period":
                        EnsureNotDuplicate(periodParam, "period");
                        periodParam = value;
                        break;
                    case "issuer":
                        EnsureNotDuplicate(issuerParam, "issuer");
                        issuerParam = value;
                        break;
                    default:
                        // Section 3.3.7: Vendors MAY include other optional parameters.
                        break;
                }
            }

            if (string.IsNullOrEmpty(secretParam))
            {
                throw new FormatException("The 'secret' parameter is required and must not be empty.");
            }

            byte[] secretKey = Base32Encoding.Decode(secretParam.ToUpper());

            AlgoName algoName = algorithmParam is null
                ? AlgoName.SHA1
                : algorithmParam.ToUpperInvariant() switch
                {
                    "SHA1" => AlgoName.SHA1,
                    "SHA256" => AlgoName.SHA256,
                    "SHA512" => AlgoName.SHA512,
                    _ => throw new FormatException($"Invalid algorithm '{algorithmParam}'. Expected SHA1, SHA256, or SHA512."),
                };

            int digits = DefaultDigits;
            if (digitsParam is not null)
            {
                if ((digitsParam.Length != 1) || (digitsParam[0] < '6') || (digitsParam[0] > '8'))
                {
                    throw new FormatException($"Invalid digits value '{digitsParam}'. Expected an integer between 6 and 8.");
                }

                digits = digitsParam[0] - '0';
            }

            if (isHotp)
            {
                if ((counterParam is null) || !IsAsciiDigits(counterParam) || !ulong.TryParse(counterParam, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                {
                    throw new FormatException("The 'counter' parameter is required for HOTP URIs and must be a non-negative integer.");
                }

                throw new NotSupportedException("HOTP URIs are not currently supported because RawHashingData only represents TOTP credentials.");
            }

            if (periodParam is not null)
            {
                if (!IsAsciiDigits(periodParam) || !ulong.TryParse(periodParam, NumberStyles.None, CultureInfo.InvariantCulture, out ulong period) || (period == 0))
                {
                    throw new FormatException($"Invalid period value '{periodParam}'. Expected a positive integer.");
                }

                if (period != 30)
                    throw new NotSupportedException($"Currently, the period of {period} seconds is not supported.");
            }

            return new RawHashingData(secretKey, issuerParam, algoName, digits, label);
        }

        /// <summary>
        /// Generates a `otpauth://` URI from the data from the instance of <see cref="RawHashingData"/>.
        /// </summary>
        /// <param name="data">The <see cref="RawHashingData"/> instance to be converted to a <see cref="Uri"/>.</param>
        /// <returns>The <see cref="Uri"/> which represents the data retrieved from <paramref name="data"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> or <see cref="RawHashingData.SecretKey"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><see cref="RawHashingData.SecretKey"/> or <see cref="RawHashingData.Label"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><see cref="RawHashingData.AlgoName"/> or <see cref="RawHashingData.Digits"/> is invalid.</exception>
        public static Uri GenerateUri(RawHashingData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(data.SecretKey);

            if (data.SecretKey.Length == 0)
            {
                throw new ArgumentException("Secret key must not be empty.", nameof(data));
            }

            if (string.IsNullOrWhiteSpace(data.Label))
            {
                throw new ArgumentException("Label must not be empty or whitespace.", nameof(data));
            }

            string algorithm = data.AlgoName switch
            {
                AlgoName.SHA1 => "SHA1",
                AlgoName.SHA256 => "SHA256",
                AlgoName.SHA512 => "SHA512",
                _ => throw new ArgumentOutOfRangeException(nameof(data), data.AlgoName, "Unsupported algorithm. Expected SHA1, SHA256, or SHA512."),
            };

            if ((data.Digits < MinDigits) || (data.Digits > MaxDigits))
            {
                throw new ArgumentOutOfRangeException(nameof(data), data.Digits, "Digits must be between 6 and 8.");
            }

            // Section 3.3.1: Base32 padding SHOULD be omitted.
            string encodedSecret = Base32Encoding.Encode(data.SecretKey, includePadding: false);
            string escapedLabel = Uri.EscapeDataString(data.Label);

            StringBuilder uriBuilder = new StringBuilder();
            uriBuilder.Append($"{Scheme}://{TotpType}/{escapedLabel}?secret={encodedSecret}&algorithm={algorithm}&digits={data.Digits}&period={DefaultPeriod}");

            if (!string.IsNullOrEmpty(data.Issuer))
            {
                uriBuilder.Append($"&issuer={Uri.EscapeDataString(data.Issuer)}");
            }

            return new Uri(uriBuilder.ToString());
        }

        private static void EnsureNotDuplicate(string? existingValue, string parameterName)
        {
            if (existingValue is not null)
            {
                throw new FormatException($"Duplicate '{parameterName}' parameter in otpauth URI.");
            }
        }

        private static bool IsAsciiDigits(string value)
        {
            foreach (char ch in value)
            {
                if ((ch < '0') || (ch > '9'))
                {
                    return false;
                }
            }

            return value.Length > 0;
        }
    }
}
