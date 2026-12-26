// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using ZXing.Rendering;

namespace Hane.Services
{
    public static class ImageParser
    {
        public static void WriteToWriteableBitmap(PixelData pixelData, WriteableBitmap bitmap)
        {
            using (Stream stream = bitmap.PixelBuffer.AsStream())
                stream.Write(pixelData.Pixels, 0, pixelData.Pixels.Length);

            bitmap.Invalidate();
        }

        public static async Task OutputToFile(PixelData pixelData, string filePath, Guid typeId)
        {
            if (!File.Exists(filePath))
                File.Create(filePath).Close();

            StorageFile imageFile = await StorageFile.GetFileFromPathAsync(filePath);

            using IRandomAccessStream stream = await imageFile.OpenAsync(FileAccessMode.ReadWrite);

            BitmapEncoder encoder = await BitmapEncoder.CreateAsync(typeId, stream);

            encoder.SetPixelData(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Ignore,
                (uint)pixelData.Width,
                (uint)pixelData.Height,
                96d,
                96d,
                pixelData.Pixels);

            await encoder.FlushAsync();
        }
    }
}
