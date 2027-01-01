// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.DependencyInjection;
using Hane.Contexts;
using Hane.Services;
using Hane.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Storage;
using System.Security.Cryptography;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using ZXing.Rendering;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Mallow
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        public Window? Window { get; private set; }

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            InitializeComponent();

            Ioc.Default.ConfigureServices(GetService());
        }

        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        /// <param name="args">Details about the launch request and process.</param>
        protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            using (HaneContext haneContext = await Ioc.Default.GetRequiredService<IDbContextFactory<HaneContext>>().CreateDbContextAsync())
            {
                await haneContext.Database.MigrateAsync();
            }

            await InitializeMasterKeyAsync(Ioc.Default.GetRequiredService<IKeyManagingService>());

            AppActivationArguments activationArguments = AppInstance.GetCurrent().GetActivatedEventArgs();

            Window = new MainWindow();
            Window.Activate();

            HandleActivated(activationArguments);

            Window.AppWindow.MoveInZOrderAtTop();
        }

        private static async Task InitializeMasterKeyAsync(IKeyManagingService keyManagingService)
        {
            if (keyManagingService.HasSecret)
            {
                await keyManagingService.ReadSecretAsync();
                return;
            }

            byte[] masterKey = RandomNumberGenerator.GetBytes(32);
            try
            {
                await keyManagingService.SaveSecretAsync(masterKey);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(masterKey);
            }
        }

        private static IServiceProvider GetService()
        {
            ServiceCollection services = new();
            ApplicationData applicationData = ApplicationData.GetDefault();

            services.AddDbContextFactory<HaneContext>(
                optionsBuilder =>
                    optionsBuilder.UseSqlite($"Data Source={System.IO.Path.Combine(applicationData.LocalFolder.Path, "Hane.sqlite3")}"));

            DispatcherQueue dispatcherQueue = DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("The initiation must be conducted on the UI thread.");

            services.AddSingleton<IDispatcherService>(_ => new WindowsDispatcherService(dispatcherQueue));
            services.AddSingleton<IKeyManagingService, WindowsKeyManagingService>();
            services.AddSingleton<ITotpGeneratorService, TotpGenerator>();
            services.AddSingleton<IHashingDataProtectionService, HashingDataProtectionService>();
            services.AddSingleton<ICodeReaderService, ZXingCodeReaderService>();
            services.AddSingleton<IQrGenerationService<PixelData>, PixelDataQrCodeService>();
            services.AddSingleton<IUriHandlingService, HaneUriHandlingService>();

            services.AddTransient<HomeViewModel>();
            services.AddTransient<DataViewModel>();
            services.AddTransient<CodeViewModel>();

            return services.BuildServiceProvider();
        }

        public void HandleActivated(AppActivationArguments args)
        {
            if (args.Kind == ExtendedActivationKind.Protocol &&
                args.Data is ProtocolActivatedEventArgs protocolActivatedEventArgs)
            {
                Uri uri = protocolActivatedEventArgs.Uri;

                void DispatchProtocol()
                {
                    IUriHandlingService uriHandlingService = Ioc.Default.GetRequiredService<IUriHandlingService>();
                    uriHandlingService.HandleUri(uri);
                }

                if (Window is not null)
                    Window.DispatcherQueue.TryEnqueue(DispatchProtocol);
                else
                    DispatchProtocol();
            }
        }

        public new static App Current => (App)Application.Current;
    }
}
