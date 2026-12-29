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
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace Hane.ViewModels
{
    public partial class DataViewModel : ObservableValidator
    {
        readonly IDbContextFactory<HaneContext> dbContextFactory;
        readonly IHashingDataProtectionService hashingDataProtectionService;

        HashingData hashingData;

        public DataViewModel(IDbContextFactory<HaneContext> dbContextFactory, IHashingDataProtectionService hashingDataProtectionService)
        {
            this.dbContextFactory = dbContextFactory;
            this.hashingDataProtectionService = hashingDataProtectionService;
            hashingData = new();

            ErrorsChanged += DataViewModel_ErrorsChanged;
            ValidateAllProperties();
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

        [Required]
        public string Issuer
        {
            get => string.IsNullOrEmpty(hashingData.Issuer) ? hashingData.IssuerFromLabel : hashingData.Issuer;
            set
            {
                ValidateProperty(value);
                if (value != hashingData.Issuer ||
                    value != hashingData.IssuerFromLabel)
                {
                    hashingData.Issuer = value;
                    hashingData.IssuerFromLabel = value;
                    OnPropertyChanged();
                }
            }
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

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ParseOtpUriStringCommand))]
        public partial string OtpUriString { get; set; } = string.Empty;

        [RelayCommand(CanExecute = nameof(CanParseUri))]
        async Task ParseOtpUriStringAsync()
        {
            if (string.IsNullOrWhiteSpace(OtpUriString))
                return;

            Uri otpUri = new(OtpUriString);
            RawHashingData raw = OtpUriParser.ParseUri(otpUri);

            await InitializeFromRawDataAsync(raw);
        }

        public async Task InitializeFromRawDataAsync(RawHashingData raw)
        {
            hashingData = await hashingDataProtectionService.GenerateHashingDataAsync(raw);

            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Issuer));

            ValidateAllProperties();
        }

        bool CanParseUri() =>
            Uri.TryCreate(OtpUriString, UriKind.Absolute, out Uri? uri) &&
            uri.Scheme == "otpauth";
    }
}
