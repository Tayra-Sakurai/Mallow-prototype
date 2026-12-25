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
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Hane.ViewModels
{
    public partial class DataViewModel : ObservableValidator
    {
        readonly IDbContextFactory<HaneContext> dbContextFactory;

        HashingData hashingData;

        public DataViewModel(IDbContextFactory<HaneContext> dbContextFactory)
        {
            this.dbContextFactory = dbContextFactory;
            hashingData = new();

            ErrorsChanged += DataViewModel_ErrorsChanged;
        }

        void DataViewModel_ErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e)
        {
            SaveCommand.NotifyCanExecuteChanged();
        }

        [Required]
        public string Name
        {
            get => hashingData.Name;
            set => SetProperty(hashingData.Name, value, hashingData, (m, v) => m.Name = v, true);
        }

        [RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanSave))]
        async Task SaveAsync()
        {
            if (HasErrors)
                return;

            using (HaneContext haneContext = await dbContextFactory.CreateDbContextAsync())
            {
                haneContext.Update(hashingData);
                await haneContext.SaveChangesAsync();
            }

            WeakReferenceMessenger.Default.Send(new ItemAddedMessage(hashingData));
        }

        bool CanSave() => !HasErrors;
    }
}
