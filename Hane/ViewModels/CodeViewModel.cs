// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Messages;
using Hane.Models;
using Hane.Services;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.Storage.Pickers;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Windows.Graphics.Imaging;
using ZXing.Rendering;

namespace Hane.ViewModels
{
    public partial class CodeViewModel(IQrGenerationService<PixelData> qrGenerationService) : ObservableObject
    {
        private readonly IQrGenerationService<PixelData> qrGenerationService = qrGenerationService;

        private HashingData data = new();

        public void InitializeForExistingValue(HashingData data)
        {
            this.data = data;

            byte[] unencrypted = ProtectedData.Unprotect(
                this.data.SecretKeyEncrypted,
                Constants.Constants.AppEntropy,
                DataProtectionScope.CurrentUser);

            RawHashingData raw = new(unencrypted, this.data.Issuer, this.data.Algorithm, this.data.TotpLength, this.data.Name);

            Uri dataUri = OtpUriParser.GenerateUri(raw);
            string uriString = dataUri.AbsoluteUri;

            PixelData = qrGenerationService.GenerateQrCode(uriString);
            ImageParser.WriteToWriteableBitmap(PixelData, Bitmap);
        }

        [RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanSave))]
        private async Task SaveImageAsync()
        {
            if (PixelData is null)
                return;

            PickFileResult? pickFileResult = await WeakReferenceMessenger.Default.Send(new ImageSaveRequestMessage());

            if (pickFileResult is null) return;

            Guid typeId = Path.GetExtension(pickFileResult.Path) switch
            {
                ".png" => BitmapEncoder.PngEncoderId,
                ".jpg" => BitmapEncoder.JpegEncoderId,
                ".jpeg" => BitmapEncoder.JpegEncoderId,
                ".gif" => BitmapEncoder.GifEncoderId,
                ".tif" => BitmapEncoder.TiffEncoderId,
                _ => throw new InvalidOperationException("Invalid file type."),
            };

            await ImageParser.OutputToFile(PixelData, pickFileResult.Path, typeId);
        }

        private bool CanSave() => PixelData is not null;

        public WriteableBitmap Bitmap { get; } = new(300, 300);

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveImageCommand))]
        public partial PixelData? PixelData { get; set; }
    }
}
