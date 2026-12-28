// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using Hane.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.ViewModels
{
    public partial class HashingDataViewModel(HashingData entity) : ObservableObject
    {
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

        public string Totp =>
            Entity.Totp
                .ToString($"D{Entity.TotpLength}");

        public void NotifyTotpChanged()
        {
            OnPropertyChanged(nameof(Totp));
        }
    }
}
