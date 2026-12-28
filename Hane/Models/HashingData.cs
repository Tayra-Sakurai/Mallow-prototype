// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Models
{
    public class HashingData
    {
        public int Id { get; set; }
        public byte[] SecretKeyEncrypted { get; set; } = new byte[20];
        public string Name { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string IssuerFromLabel { get; set; } = string.Empty;
        public AlgoName Algorithm { get; set; } = AlgoName.SHA1;
        public int TotpLength { get; set; } = 6;

        public uint Totp => TotpGenerator.GenerateTotpWithProtectedKey(SecretKeyEncrypted, TotpLength, Algorithm);
    }
}
