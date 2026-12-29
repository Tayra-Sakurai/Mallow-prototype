// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using Hane.Models;
using Hane.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.ViewModels
{
    public partial class HashingDataViewModel(HashingData entity, ITotpGeneratorService totpGeneratorService) : ObservableObject
    {
        private string totp = string.Empty;

        public HashingData Entity => entity;

        public string Name
        {
            get => Entity.Name;
            set => SetProperty(Entity.Name, value, Entity, (m, v) => m.Name = v);
        }

        public string Issuer
        {
            get => string.IsNullOrEmpty(Entity.Issuer) ? Entity.IssuerFromLabel : Entity.Issuer;
            set
            {
                SetProperty(Entity.Issuer, value, Entity, (m, v) => m.Issuer = v);
                SetProperty(Entity.IssuerFromLabel, value, Entity, (m, v) => m.IssuerFromLabel = v);
            }
        }

        public string Totp => totp;

        public async Task<string> ComputeTotpAsync()
        {
            uint code = await totpGeneratorService.GenerateTotpWithProtectedKeyAsync(
                Entity.SecretKeyEncrypted,
                Entity.TotpLength,
                Entity.Algorithm);

            return code.ToString($"D{Entity.TotpLength}");
        }

        public async Task RefreshTotpAsync()
        {
            ApplyTotp(await ComputeTotpAsync());
        }

        internal void ApplyTotp(string value)
        {
            totp = value;
            OnPropertyChanged(nameof(Totp));
        }

        public void NotifyTotpChanged()
        {
            OnPropertyChanged(nameof(Totp));
        }
    }
}
