// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using ZXing;

namespace Hane.Services
{
    public class ZXingCodeReaderService : ICodeReaderService
    {
        private readonly BarcodeReader<RGBLuminanceSource> barcodeReader = new(null)
        {
            AutoRotate = true,
            Options = new ZXing.Common.DecodingOptions
            {
                PossibleFormats = [BarcodeFormat.QR_CODE],
                TryHarder = true,
            },
        };

        public async Task<Uri> GetFromFileAsync(string path)
        {
            Guid typeId = Path.GetExtension(path) switch
            {
                ".jpg" => BitmapDecoder.JpegDecoderId,
                ".jpeg" => BitmapDecoder.JpegDecoderId,
                ".png" => BitmapDecoder.PngDecoderId,
                ".gif" => BitmapDecoder.GifDecoderId,
                _ => throw new NotImplementedException(),
            };

            StorageFile file = await StorageFile.GetFileFromPathAsync(path);

            using IRandomAccessStream stream = await file.OpenReadAsync();

            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(typeId, stream);
            SoftwareBitmap softwareBitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Rgba8,
                BitmapAlphaMode.Premultiplied);

            byte[] bufferBytes = new byte[((softwareBitmap.PixelHeight * softwareBitmap.PixelWidth) << 2)];
            softwareBitmap.CopyToBuffer(bufferBytes.AsBuffer());

            RGBLuminanceSource luminanceSource = new(
                bufferBytes,
                softwareBitmap.PixelWidth,
                softwareBitmap.PixelHeight,
                RGBLuminanceSource.BitmapFormat.RGBA32);

            Result result = barcodeReader.Decode(luminanceSource);

            return new(result.Text);
        }
    }
}
