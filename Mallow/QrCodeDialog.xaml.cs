// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Messages;
using Hane.Models;
using Hane.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.ApplicationModel.Resources;
using Microsoft.Windows.Storage.Pickers;
using System;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Mallow
{
    public sealed partial class QrCodeDialog : ContentDialog, IRecipient<ImageSaveRequestMessage>
    {
        private CodeViewModel viewModel;

        public QrCodeDialog()
        {
            InitializeComponent();

            viewModel = Ioc.Default.GetRequiredService<CodeViewModel>();
        }

        public QrCodeDialog(HashingData data)
            : this()
        {
            viewModel.InitializeForExistingValue(data);
        }

        private async Task<PickFileResult?> AsyncAction()
        {
            FileSavePicker fileSavePicker = new(App.Current.Window!.AppWindow.Id)
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                DefaultFileExtension = ".png",
                SuggestedFileName = "QRCode",
            };

            ResourceLoader resourceLoader = new();

            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("JpegFile"), [".jpg", ".jpeg"]);
            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("PngFile"), [".png"]);
            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("TiffFile"), [".tif"]);
            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("GifFile"), [".gif"]);

            return await fileSavePicker.PickSaveFileAsync();
        }

        public void Receive(ImageSaveRequestMessage message)
        {
            message.Reply(AsyncAction());
        }
    }
}
