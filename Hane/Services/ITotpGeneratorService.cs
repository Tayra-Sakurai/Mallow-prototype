// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;

namespace Hane.Services
{
    public interface ITotpGeneratorService
    {
        Task<uint> GenerateTotpWithProtectedKeyAsync(byte[] protectedKey, int length, AlgoName algo, int period);
    }
}

