// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text;
using ZXing.Windows.Compatibility;

namespace Hane.Services
{
    public class ZXingCodeReaderService : ICodeReaderService
    {
        private readonly BarcodeReader barcodeReader;

        public ZXingCodeReaderService()
        {
            barcodeReader = new();

            barcodeReader.Options.PossibleFormats = new List<ZXing.BarcodeFormat> { ZXing.BarcodeFormat.QR_CODE };
        }

        public Uri GetFromFile(string path)
        {
            System.Drawing.Bitmap bitmap = (System.Drawing.Bitmap)System.Drawing.Image.FromFile(path);

            ZXing.Result result = barcodeReader.Decode(bitmap);

            return new(result.Text);
        }
    }
}
