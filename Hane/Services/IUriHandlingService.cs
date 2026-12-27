// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Services
{
    public interface IUriHandlingService
    {
        event EventHandler<Uri>? ProtocolActivated;
        void HandleUri(Uri uri);
        Uri? ConsumePendingUri();
    }
}
