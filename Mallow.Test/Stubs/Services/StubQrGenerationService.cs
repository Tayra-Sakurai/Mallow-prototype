// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using ZXing;
using ZXing.Rendering;

namespace Mallow.Test.Stubs.Services
{
    public sealed class StubQrGenerationService(PixelData? result = null) : IQrGenerationService<PixelData>
    {
        private readonly PixelData resultData = result ?? CreateDefaultPixelData();

        public string? LastText { get; private set; }

        public int CallCount { get; private set; }

        public PixelData GenerateQrCode(string text)
        {
            LastText = text;
            CallCount++;
            return resultData;
        }

        public static PixelData CreateDefaultPixelData()
        {
            BarcodeWriterPixelData writer = new()
            {
                Format = BarcodeFormat.QR_CODE,
            };
            return writer.Write("stub");
        }
    }
}

