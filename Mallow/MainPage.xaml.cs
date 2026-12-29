// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Messages;
using Hane.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.ApplicationModel.Resources;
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
    public sealed partial class MainPage : Page, IRecipient<ItemAddingMessage>, IRecipient<FilePickerRequestedMessage>, IRecipient<ImageDialogRequestedMessage>, IRecipient<ImageSaveRequestMessage>
    {
        private HomeViewModel? viewModel;
        private ContentDialog? contentDialog;
        private readonly List<ContentDialog> pendingDialogs = [];

        public MainPage()
        {
            InitializeComponent();

            // TODO: Add your initialization logic here.
            Loaded += MainPage_Loaded;
        }

        private async void MainPage_Loaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            foreach (ContentDialog dialog in pendingDialogs)
                dialog.XamlRoot = XamlRoot;

            if (contentDialog is null)
            {
                contentDialog = pendingDialogs.FirstOrDefault();

                if (contentDialog is not null)
                {
                    pendingDialogs.Remove(contentDialog);
                    contentDialog.Closing += ContentDialog_Closing;
                    await contentDialog.ShowAsync();
                }
            }
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            WeakReferenceMessenger.Default.RegisterAll(this);

            viewModel = Ioc.Default.GetRequiredService<HomeViewModel>();
            await viewModel.LoadAsync();
            viewModel.IsActive = true;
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
            if (contentDialog is not null)
                return null;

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
            AdditionDialog additionDialog = message.Value is null ? new() : new(message.Value);

            if (XamlRoot is null)
            {
                pendingDialogs.Add(additionDialog);
                return;
            }

            additionDialog.XamlRoot = XamlRoot;

            if (contentDialog is not null)
            {
                pendingDialogs.Add(additionDialog);
                return;
            }

            contentDialog = additionDialog;
            contentDialog.Closing += ContentDialog_Closing;
            await contentDialog.ShowAsync();
        }

        private async void ContentDialog_Closing(ContentDialog sender, ContentDialogClosingEventArgs args)
        {
            sender.Closing -= ContentDialog_Closing;

            contentDialog = pendingDialogs.FirstOrDefault();

            if (contentDialog is not null)
                pendingDialogs.Remove(contentDialog);

            contentDialog?.Closing += ContentDialog_Closing;
            if (contentDialog is not null)
                await contentDialog.ShowAsync();
        }

        public async void Receive(ImageDialogRequestedMessage message)
        {
            QrCodeDialog dialog = new(message.Value)
            {
                XamlRoot = XamlRoot,
            };

            if (contentDialog is not null)
            {
                pendingDialogs.Add(dialog);
                return;
            }

            contentDialog = dialog;
            contentDialog.Closing += ContentDialog_Closing;
            await contentDialog.ShowAsync();
        }

        public void Receive(ImageSaveRequestMessage message)
        {
            message.Reply(PickSavingFileAsync());
        }

        private async Task<PickFileResult?> PickSavingFileAsync()
        {
            FileSavePicker fileSavePicker = new(App.Current.Window!.AppWindow.Id)
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                SuggestedFileName = "QRCode",
                DefaultFileExtension = ".jpg",
            };

            fileSavePicker.FileTypeChoices.Clear();

            ResourceLoader resourceLoader = new();
            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("JpegFile"), [".jpeg", ".jpg"]);
            fileSavePicker.FileTypeChoices.Add(resourceLoader.GetString("PngFile"), [".png"]);

            await AwaitDialogClosing();

            try
            {
                PickFileResult pickFileResult = await fileSavePicker.PickSaveFileAsync();

                return pickFileResult;
            }
            finally
            {
                if (contentDialog is not null)
                    await contentDialog.ShowAsync();
            }
        }

        private Task AwaitDialogClosing()
        {
            TaskCompletionSource tcs = new();

            void OnContentDialogClosing(ContentDialog sender, ContentDialogClosingEventArgs e)
            {
                tcs.TrySetResult();
                contentDialog = pendingDialogs.FirstOrDefault();
                if (contentDialog != null)
                {
                    pendingDialogs.Remove(contentDialog);
                    contentDialog.Closing += ContentDialog_Closing;
                }
            }

            if (contentDialog is not null)
            {
                contentDialog.Closing -= ContentDialog_Closing;
                contentDialog.Closing += OnContentDialogClosing;
            }
            else
                tcs.TrySetResult();

            return tcs.Task;
        }
    }
}
