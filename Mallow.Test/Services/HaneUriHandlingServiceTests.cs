// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class HaneUriHandlingServiceTests
    {
        [TestMethod]
        public void HandleUri_WithSubscriber_RaisesProtocolActivatedAndLeavesNoPendingUri()
        {
            // Arrange
            HaneUriHandlingService service = new();
            Uri expected = new("otpauth://totp/alice?secret=JBSWY3DPEHPK3PXP");
            Uri? received = null;
            service.ProtocolActivated += (_, uri) => received = uri;

            // Act
            service.HandleUri(expected);
            Uri? pending = service.ConsumePendingUri();

            // Assert
            Assert.AreEqual(expected, received);
            Assert.IsNull(pending);
        }

        [TestMethod]
        public void HandleUri_WithoutSubscriber_QueuesPendingUriUntilConsumedOnce()
        {
            // Arrange
            HaneUriHandlingService service = new();
            Uri expected = new("otpauth://totp/bob?secret=JBSWY3DPEHPK3PXP");

            // Act
            service.HandleUri(expected);
            Uri? firstConsume = service.ConsumePendingUri();
            Uri? secondConsume = service.ConsumePendingUri();

            // Assert
            Assert.AreEqual(expected, firstConsume);
            Assert.IsNull(secondConsume);
        }

        [TestMethod]
        public void ConsumePendingUri_WhenNothingQueued_ReturnsNull()
        {
            // Arrange
            HaneUriHandlingService service = new();

            // Act
            Uri? pending = service.ConsumePendingUri();

            // Assert
            Assert.IsNull(pending);
        }
    }
}

