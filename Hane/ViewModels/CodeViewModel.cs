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
    public partial class CodeViewModel(IQrGenerationService<PixelData> qrGenerationService, IKeyManagingService keyManagingService) : ObservableObject
    {
        private readonly IQrGenerationService<PixelData> qrGenerationService = qrGenerationService;
        private readonly IKeyManagingService keyManagingService = keyManagingService;

        private HashingData data = new();

        public async Task InitializeForExistingValueAsync(HashingData data)
        {
            this.data = data;

            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] unencrypted = ProtectedData.Unprotect(
                this.data.SecretKeyEncrypted,
                entropy,
                DataProtectionScope.CurrentUser);

            RawHashingData raw = new(unencrypted, this.data.Issuer, this.data.Algorithm, this.data.TotpLength, this.data.Name, this.data.Period);

            Uri dataUri = OtpUriParser.GenerateUri(raw);
            string uriString = dataUri.AbsoluteUri;

            PixelData = qrGenerationService.GenerateQrCode(uriString);
            ImageParser.WriteToWriteableBitmap(PixelData, Bitmap);
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private void SaveImage()
        {
            if (PixelData is null)
                return;

            WeakReferenceMessenger.Default.Send(new SaveActionRequestedMessage(PixelData));
        }

        private bool CanSave() => PixelData is not null;

        public WriteableBitmap Bitmap { get; } = new(300, 300);

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveImageCommand))]
        public partial PixelData? PixelData { get; set; }
    }
}
