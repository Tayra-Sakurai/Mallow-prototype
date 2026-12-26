// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Messages
{
    public class ClipboardRequestedMessage(string value) : ValueChangedMessage<string>(value)
    {
    }
}
