using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using System;
using System.Collections.Generic;
using System.Text;

namespace Mallow
{
    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();

            AppActivationArguments activationArguments = AppInstance.GetCurrent().GetActivatedEventArgs();
            AppInstance mainInstance = AppInstance.FindOrRegisterForKey("d8eca472-a95e-44f9-9e19-2c4058207f59");

            if (!mainInstance.IsCurrent)
            {
                mainInstance.RedirectActivationToAsync(activationArguments).GetAwaiter().GetResult();
                return;
            }

            mainInstance.Activated += MainInstance_Activated;

            Application.Start(_ =>
            {
                DispatcherQueueSynchronizationContext context = new(DispatcherQueue.GetForCurrentThread());
                SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }

        private static void MainInstance_Activated(object? sender, AppActivationArguments e)
        {
            if (Application.Current is App app)
                app.HandleActivated(e);
        }
    }
}
