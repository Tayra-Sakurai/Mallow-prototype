// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Contexts;
using Hane.Messages;
using Hane.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Hane.ViewModels
{
    public partial class HomeViewModel(IDbContextFactory<HaneContext> dbContextFactory) : ObservableRecipient(), IRecipient<ItemAddedMessage>
    {
        private readonly IDbContextFactory<HaneContext> dbContextFactory = dbContextFactory;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
        public partial HashingData? SelectedData { get; set; }

        public ObservableCollection<HashingData> HashingData { get; } = [];

        [RelayCommand(AllowConcurrentExecutions = false)]
        public async Task LoadAsync()
        {
            HashingData.Clear();

            using HaneContext haneContext = await dbContextFactory.CreateDbContextAsync();

            await foreach (HashingData hashingData in haneContext.Hashings)
                HashingData.Add(hashingData);
        }

        [RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanRemove))]
        private async Task RemoveAsync()
        {
            if (SelectedData is null)
                return;

            using HaneContext haneContext = await dbContextFactory.CreateDbContextAsync();

            haneContext.Remove(SelectedData);
            HashingData.Remove(SelectedData);
        }

        private bool CanRemove()
        {
            return SelectedData is not null;
        }

        public async void Receive(ItemAddedMessage message)
        {
            await LoadAsync();
        }
    }
}
