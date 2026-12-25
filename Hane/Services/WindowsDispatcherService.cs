// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Services
{
    public partial class WindowsDispatcherService(DispatcherQueue dispatcherQueue) : IDispatcherService
    {
        private readonly DispatcherQueue _dispatcher = dispatcherQueue;

        public bool TryEnquene(Action action) => _dispatcher.TryEnqueue(() => action());

        public Task EnqueneAsync(Action action)
        {
            if (_dispatcher.HasThreadAccess)
            {
                action();
                return Task.CompletedTask;
            }

            TaskCompletionSource tcs = new();
            if (!_dispatcher.TryEnqueue(() =>
            {
                try
                {
                    action();
                    tcs.SetResult();
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }))
                tcs.SetException(new InvalidOperationException("Cueing to DispatcherQuene went unsuccessfully."));

            return tcs.Task;
        }
    }
}
