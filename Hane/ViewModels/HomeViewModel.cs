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

namespace Hane.ViewModels
{
    public partial class HomeViewModel : ObservableRecipient, IRecipient<ItemAddedMessage>, IDisposable
    {
        private readonly IDbContextFactory<HaneContext> dbContextFactory;
        private readonly IDispatcherService dispatcherService;
        private readonly ICodeReaderService codeReaderService;
        private readonly CancellationTokenSource cts;

        public HomeViewModel(IDbContextFactory<HaneContext> dbContextFactory, IDispatcherService dispatcherService, ICodeReaderService codeReaderService)
        {
            this.dbContextFactory = dbContextFactory;
            this.dispatcherService = dispatcherService;
            this.codeReaderService = codeReaderService;

            cts = new();
            _ = RunLoopAsync(cts.Token);
        }

        private async Task RunLoopAsync(CancellationToken cancellationToken = default)
        {
            using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(125));

            try
            {
                long unixCounter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30L;

                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    long newUnixCounter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30L;

                    TimeElapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 30000L / 1000d;
                    TimeText = DateTimeOffset.Now.ToString("G");

                    if (unixCounter == newUnixCounter)
                        continue;

                    foreach (HashingDataViewModel hashingDataViewModel in HashingData)
                        await dispatcherService.EnqueneAsync(hashingDataViewModel.NotifyTotpChanged);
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
                HashingData.Add(new(hashingData));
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

            WeakReferenceMessenger.Default.Send(new ClipboardRequestedMessage(SelectedData.Totp));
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

            Uri uri = codeReaderService.GetFromFile(path);
            RawHashingData raw = OtpUriParser.ParseUri(uri);

            WeakReferenceMessenger.Default.Send(new ItemAddingMessage(raw));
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

        public void Dispose()
        {
            cts.Cancel();
            cts.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
