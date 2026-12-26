// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.Messaging.Messages;
using Hane.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Messages
{
    public class ImageDialogRequestedMessage(HashingData value)
        : ValueChangedMessage<HashingData>(value)
    {
    }
}
