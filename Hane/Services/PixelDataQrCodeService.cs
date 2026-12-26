// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;
using ZXing.Rendering;

namespace Hane.Services
{
    public partial class PixelDataQrCodeService : IQrGenerationService<PixelData>
    {
        private readonly BarcodeWriterPixelData barcodeWriter = new()
        {
            Options = new QrCodeEncodingOptions
            {
                CharacterSet = "UTF-8",
                Margin = 12,
                Width = 300,
                Height = 300,
                ErrorCorrection = ErrorCorrectionLevel.M,
            },
            Format = BarcodeFormat.QR_CODE,
        };

        public PixelData GenerateQrCode(string text)
        {
            return barcodeWriter.Write(text);
        }
    }
}
