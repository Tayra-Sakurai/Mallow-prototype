// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Messages;
using Hane.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.Storage.Pickers;
using Windows.ApplicationModel.DataTransfer;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Mallow
{
    /// <summary>
    /// The main content page displayed inside the application window.
    /// Add your UI logic, event handlers, and data binding here.
    /// </summary>
    public sealed partial class MainPage : Page, IRecipient<ItemAddingMessage>, IRecipient<FilePickerRequestedMessage>, IRecipient<ClipboardRequestedMessage>, IRecipient<ImageDialogRequestedMessage>
    {
        private HomeViewModel? viewModel;

        public MainPage()
        {
            InitializeComponent();

            // TODO: Add your initialization logic here.
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            viewModel = Ioc.Default.GetRequiredService<HomeViewModel>();
            await viewModel.LoadAsync();
            viewModel.IsActive = true;

            WeakReferenceMessenger.Default.RegisterAll(this);
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);

            viewModel?.Dispose();
            viewModel?.IsActive = false;

            WeakReferenceMessenger.Default.UnregisterAll(this);
        }

        private async Task<string?> GetFilePathAsync()
        {
            FileOpenPicker fileOpenPicker = new(App.Current.Window!.AppWindow.Id)
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                FileTypeFilter = { ".png", ".jpg", ".jpeg" },
            };

            PickFileResult result = await fileOpenPicker.PickSingleFileAsync();

            return result?.Path;
        }

        public void Receive(FilePickerRequestedMessage message)
        {
            message.Reply(GetFilePathAsync());
        }

        public async void Receive(ItemAddingMessage message)
        {
            AdditionDialog dialog = message.Value is null ? new() : new(message.Value);
            dialog.XamlRoot = XamlRoot;

            await dialog.ShowAsync();
        }

        public void Receive(ClipboardRequestedMessage message)
        {
            DataPackage dataPackage = new();
            dataPackage.SetText(message.Value);
            Clipboard.SetContent(dataPackage);
        }

        public async void Receive(ImageDialogRequestedMessage message)
        {
            QrCodeDialog dialog = new(message.Value)
            {
                XamlRoot = XamlRoot,
            };

            await dialog.ShowAsync();
        }
    }
}
