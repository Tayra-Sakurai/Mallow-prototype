// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;

namespace Mallow.Test.Stubs.Services
{
    public sealed class StubDispatcherService : IDispatcherService
    {
        public int InvocationCount { get; private set; }

        public bool TryEnquene(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            InvocationCount++;
            action();
            return true;
        }

        public Task EnqueneAsync(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            InvocationCount++;
            action();
            return Task.CompletedTask;
        }
    }
}

