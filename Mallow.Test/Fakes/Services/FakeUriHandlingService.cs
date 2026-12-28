// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;

namespace Mallow.Test.Fakes.Services
{
    public sealed class FakeUriHandlingService : IUriHandlingService
    {
        private Uri? pendingUri;

        public event EventHandler<Uri>? ProtocolActivated;

        public void HandleUri(Uri uri)
        {
            ArgumentNullException.ThrowIfNull(uri);

            if (ProtocolActivated is not null)
            {
                ProtocolActivated.Invoke(this, uri);
            }
            else
            {
                pendingUri = uri;
            }
        }

        public Uri? ConsumePendingUri()
        {
            Uri? result = pendingUri;
            pendingUri = null;
            return result;
        }
    }
}

