// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Models;

namespace Hane.Services
{
    public interface IHashingDataProtectionService
    {
        Task<HashingData> GenerateHashingDataAsync(RawHashingData data);
        Task<RawHashingData> UnprotectHashingDataAsync(HashingData data);
    }
}

