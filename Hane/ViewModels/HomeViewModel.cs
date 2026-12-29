// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Contexts;
using Hane.Messages;
using Hane.Models;
using Hane.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;

namespace Hane.ViewModels
{
    public partial class HomeViewModel : ObservableRecipient, IRecipient<ItemAddedMessage>, IRecipient<SaveActionRequestedMessage>, IDisposable
    {
        private readonly IDbContextFactory<HaneContext> dbContextFactory;
        private readonly IDispatcherService dispatcherService;
        private readonly ICodeReaderService codeReaderService;
        private readonly IUriHandlingService uriHandlingService;
        private readonly ITotpGeneratorService totpGeneratorService;
        private readonly CancellationTokenSource cts;
        private long unixCounter;

        public HomeViewModel(
            IDbContextFactory<HaneContext> dbContextFactory,
            IDispatcherService dispatcherService,
            ICodeReaderService codeReaderService,
            IUriHandlingService uriHandlingService,
            ITotpGeneratorService totpGeneratorService)
            : base()
        {
            this.dbContextFactory = dbContextFactory;
            this.dispatcherService = dispatcherService;
            this.codeReaderService = codeReaderService;
            this.uriHandlingService = uriHandlingService;
            this.totpGeneratorService = totpGeneratorService;

            this.uriHandlingService.ProtocolActivated += UriHandlingService_ProtocolActivated;

            unixCounter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30L;

            cts = new();
            _ = RunLoopAsync(cts.Token);
        }

        private void UriHandlingService_ProtocolActivated(object? sender, Uri e)
        {
            AddFromUri(e);
        }

        internal async Task UpdateTimeDisplayAsync(DateTimeOffset utcNow)
        {
            long newUnixCounter = utcNow.ToUnixTimeSeconds() / 30L;

            TimeElapsed = utcNow.ToUnixTimeMilliseconds() % 30000L / 1000d;
            TimeText = utcNow.ToLocalTime().ToString("G");

            if (unixCounter == newUnixCounter)
            {
                return;
            }

            unixCounter = newUnixCounter;

            foreach (HashingDataViewModel hashingDataViewModel in HashingData)
            {
                string totp = await hashingDataViewModel.ComputeTotpAsync();
                await dispatcherService.EnqueneAsync(() => hashingDataViewModel.ApplyTotp(totp));
            }
        }

        private async Task RunLoopAsync(CancellationToken cancellationToken = default)
        {
            using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(125));

            try
            {
                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    await UpdateTimeDisplayAsync(DateTimeOffset.UtcNow);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                throw new Exception("Unexpected behavior was detected.", e);
            }
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
        [NotifyCanExecuteChangedFor(nameof(CopyToClipboardCommand))]
        [NotifyCanExecuteChangedFor(nameof(RequestImageCommand))]
        public partial HashingDataViewModel? SelectedData { get; set; }

        [ObservableProperty]
        public partial double TimeElapsed { get; set; }

        [ObservableProperty]
        public partial string TimeText { get; set; } = string.Empty;

        public ObservableCollection<HashingDataViewModel> HashingData { get; } = [];

        [RelayCommand(AllowConcurrentExecutions = false)]
        public async Task LoadAsync()
        {
            HashingData.Clear();

            using HaneContext haneContext = await dbContextFactory.CreateDbContextAsync();

            await foreach (HashingData hashingData in haneContext.Hashings)
            {
                HashingDataViewModel item = new(hashingData, totpGeneratorService);
                await item.RefreshTotpAsync();
                HashingData.Add(item);
            }

            Uri? uri = uriHandlingService.ConsumePendingUri();
            if (uri is not null)
                AddFromUri(uri);
        }

        [RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanRemoveOrCopy))]
        private async Task RemoveAsync()
        {
            if (SelectedData is null)
                return;

            using HaneContext haneContext = await dbContextFactory.CreateDbContextAsync();

            haneContext.Remove(SelectedData.Entity);
            HashingData.Remove(SelectedData);

            await haneContext.SaveChangesAsync();
        }

        private bool CanRemoveOrCopy()
        {
            return SelectedData is not null;
        }

        [RelayCommand(CanExecute = nameof(CanRemoveOrCopy))]
        private void CopyToClipboard()
        {
            if (SelectedData is null)
                return;

            dispatcherService.TryEnquene(() =>
            {
                DataPackage dataPackage = new();
                dataPackage.SetText(SelectedData.Totp);
                Clipboard.SetContent(dataPackage);
            });
        }

        [RelayCommand]
        private static void Add()
        {
            WeakReferenceMessenger.Default.Send(new ItemAddingMessage(null));
        }

        [RelayCommand(AllowConcurrentExecutions = false)]
        private async Task AddFromFileAsync()
        {
            string? path = await WeakReferenceMessenger.Default.Send(new FilePickerRequestedMessage());

            if (string.IsNullOrWhiteSpace(path))
                return;

            Uri uri = await codeReaderService.GetFromFileAsync(path);
            RawHashingData raw = OtpUriParser.ParseUri(uri);

            WeakReferenceMessenger.Default.Send(new ItemAddingMessage(raw));
        }

        private static void AddFromUri(Uri uri)
        {
            RawHashingData rawHashingData = OtpUriParser.ParseUri(uri);
            WeakReferenceMessenger.Default.Send(new ItemAddingMessage(rawHashingData));
        }

        [RelayCommand(CanExecute = nameof(CanRemoveOrCopy))]
        private void RequestImage()
        {
            if (SelectedData is null)
                return;

            WeakReferenceMessenger.Default.Send(new ImageDialogRequestedMessage(SelectedData.Entity));
        }

        public async void Receive(ItemAddedMessage message)
        {
            await LoadAsync();
        }

        public async void Receive(SaveActionRequestedMessage message)
        {
            Microsoft.Windows.Storage.Pickers.PickFileResult? result = await WeakReferenceMessenger.Default.Send(new ImageSaveRequestMessage());

            if (result is null)
                return;

            Guid typeId = Path.GetExtension(result.Path).ToLower() switch
            {
                ".jpg" => BitmapEncoder.JpegEncoderId,
                ".jpeg" => BitmapEncoder.JpegEncoderId,
                ".png" => BitmapEncoder.PngEncoderId,
                _ => throw new NotImplementedException(),
            };

            await ImageParser.OutputToFile(message.Value, result.Path, typeId);
        }

        public void Dispose()
        {
            cts.Cancel();
            cts.Dispose();
            uriHandlingService.ProtocolActivated -= UriHandlingService_ProtocolActivated;

            GC.SuppressFinalize(this);
        }
    }
}
