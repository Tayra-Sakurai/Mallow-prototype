// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Models
{
    public class RawHashingData(byte[] secretKey, string? issuer = null, AlgoName? algoName = null, int digits = 6, string? label = null, int period = 30)
    {
        public byte[] SecretKey { get; set; } = secretKey;
        public string Issuer { get; set; } = issuer ?? string.Empty;
        public AlgoName AlgoName { get; set; } = algoName ?? AlgoName.SHA1;
        public string Label { get; set; } = label ?? string.Empty;
        public int Digits { get; set; } = digits;
        public int Period { get; set; } = period;
    }
}
