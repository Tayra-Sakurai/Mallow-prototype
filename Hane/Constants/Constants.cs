// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Constants
{
    public static class Constants
    {
        public readonly static uint[] Pow10Numbers =
        {
            1u,
            10u,
            100u,
            1_000u,
            10_000u,
            100_000u,
            1_000_000u,
            10_000_000u,
            100_000_000u,
            1_000_000_000u,
        };

        internal static readonly byte[] AppEntropy = Encoding.UTF8.GetBytes("d8eca472-a95e-44f9-9e19-2c4058207f59");
    }
}
