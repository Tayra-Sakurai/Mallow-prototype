// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Services
{
    public class HaneUriHandlingService : IUriHandlingService
    {
        private Uri? pendingUri;

        public event EventHandler<Uri>? ProtocolActivated;

        public void HandleUri(Uri uri)
        {
            if (ProtocolActivated is not null)
            {
                ProtocolActivated.Invoke(this, uri);
                return;
            }

            pendingUri = uri;
        }

        public Uri? ConsumePendingUri()
        {
            Uri? uri = pendingUri;
            pendingUri = null;
            return uri;
        }
    }
}
