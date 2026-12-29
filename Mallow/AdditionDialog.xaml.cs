// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Hane.Messages;
using Hane.Models;
using Hane.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Mallow
{
    public sealed partial class AdditionDialog : ContentDialog
    {
        private readonly DataViewModel viewModel;

        public AdditionDialog()
        {
            InitializeComponent();

            viewModel = Ioc.Default.GetRequiredService<DataViewModel>();
        }

        public AdditionDialog(RawHashingData rawHashingData)
            : this()
        {
            async void OnLoaded(object sender, RoutedEventArgs e)
            {
                Loaded -= OnLoaded;
                await viewModel.InitializeFromRawDataAsync(rawHashingData);
            }

            Loaded += OnLoaded;
        }
    }
}
