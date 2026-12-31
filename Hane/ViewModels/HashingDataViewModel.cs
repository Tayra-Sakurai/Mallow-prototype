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
        private long? unixCounter;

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

        [ObservableProperty]
        public partial string Totp { get; set; } = string.Empty;

        [ObservableProperty]
        public partial double RemainingSeconds { get; set; }

        public double Period => Entity.Period;

        public async Task<string> ComputeTotpAsync()
        {
            uint code = await totpGeneratorService.GenerateTotpWithProtectedKeyAsync(
                Entity.SecretKeyEncrypted,
                Entity.TotpLength,
                Entity.Algorithm,
                Entity.Period);

            return code.ToString($"D{Entity.TotpLength}");
        }

        public Task RefreshTotpAsync()
        {
            return RefreshTotpAtAsync(DateTimeOffset.UtcNow);
        }

        internal async Task RefreshTotpAtAsync(DateTimeOffset utcNow)
        {
            (long counter, double remainingSeconds) = CalculateTimeState(utcNow, Entity.Period);
            string totp = await ComputeTotpAsync();
            unixCounter = counter;
            RemainingSeconds = remainingSeconds;
            ApplyTotp(totp);
        }

        internal bool TryAdvanceTimeStep(DateTimeOffset utcNow, out double remainingSeconds)
        {
            (long counter, remainingSeconds) = CalculateTimeState(utcNow, Entity.Period);
            if (unixCounter == counter)
            {
                return false;
            }

            unixCounter = counter;
            return true;
        }

        private static (long Counter, double RemainingSeconds) CalculateTimeState(DateTimeOffset utcNow, int period)
        {
            if (period <= 0)
            {
                throw new InvalidOperationException("Period must be a positive integer.");
            }

            long periodMs = period * 1000L;
            long elapsedMs = utcNow.ToUnixTimeMilliseconds() % periodMs;
            double remainingSeconds = period - (elapsedMs / 1000d);
            long counter = utcNow.ToUnixTimeSeconds() / period;

            return (counter, remainingSeconds);
        }

        internal void ApplyTotp(string value)
        {
            if (Totp == value)
            {
                OnPropertyChanged(nameof(Totp));
                return;
            }

            Totp = value;
        }

        public void NotifyTotpChanged()
        {
            OnPropertyChanged(nameof(Totp));
        }
    }
}
