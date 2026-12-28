// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ZXing.Rendering;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class PixelDataQrCodeServiceTests
    {
        [TestMethod]
        public void GenerateQrCode_ValidOtpAuthUri_ReturnsPopulatedPixelData()
        {
            // Arrange
            PixelDataQrCodeService service = new();
            string uri = "otpauth://totp/Example:alice@example.com?secret=JBSWY3DPEHPK3PXP&issuer=Example";

            // Act
            PixelData pixelData = service.GenerateQrCode(uri);

            // Assert
            Assert.IsNotNull(pixelData);
            Assert.IsGreaterThan(0, pixelData.Width);
            Assert.IsGreaterThan(0, pixelData.Height);
            Assert.AreEqual(pixelData.Width * pixelData.Height * 4, pixelData.Pixels.Length);
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow(null)]
        public void GenerateQrCode_NullOrEmptyText_ThrowsArgumentException(string? text)
        {
            // Arrange
            PixelDataQrCodeService service = new();

            // Act & Assert
            Assert.Throws<ArgumentException>(() => service.GenerateQrCode(text!));
        }
    }
}

