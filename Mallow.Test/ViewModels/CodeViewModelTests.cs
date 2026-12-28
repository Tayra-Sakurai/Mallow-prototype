// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using Hane.ViewModels;
using Mallow.Test.Stubs.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Security.Cryptography;
using System.Text;
using ZXing.Rendering;

namespace Mallow.Test.ViewModels
{
    [TestClass]
    public sealed class CodeViewModelTests
    {
        private static HashingData CreateProtectedEntity()
        {
            byte[] key = Encoding.ASCII.GetBytes("12345678901234567890");
            byte[] protectedKey = ProtectedData.Protect(key, Constants.AppEntropy, DataProtectionScope.CurrentUser);
            return new HashingData
            {
                Name = "alice@example.com",
                Issuer = "Example",
                Algorithm = AlgoName.SHA256,
                TotpLength = 8,
                SecretKeyEncrypted = protectedKey,
            };
        }

        [UITestMethod]
        public void Constructor_InitialState_HasNullPixelDataAndDisabledSaveCommand()
        {
            // Arrange
            StubQrGenerationService qrStub = new();

            // Act
            CodeViewModel viewModel = new(qrStub);

            // Assert
            Assert.IsNull(viewModel.PixelData);
            Assert.IsFalse(viewModel.SaveImageCommand.CanExecute(null));
            Assert.IsNotNull(viewModel.Bitmap);
        }

        [UITestMethod]
        public void InitializeForExistingValue_ValidEntity_GeneratesQrAndEnablesSaveCommand()
        {
            // Arrange
            PixelData expectedPixels = StubQrGenerationService.CreateDefaultPixelData();
            StubQrGenerationService qrStub = new(expectedPixels);
            CodeViewModel viewModel = new(qrStub);
            HashingData entity = CreateProtectedEntity();
            List<string?> changedProperties = [];
            int canExecuteChangedCount = 0;
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
            viewModel.SaveImageCommand.CanExecuteChanged += (_, _) => canExecuteChangedCount++;

            // Act
            viewModel.InitializeForExistingValue(entity);

            // Assert
            Assert.AreEqual(1, qrStub.CallCount);
            Assert.IsNotNull(qrStub.LastText);
            Assert.StartsWith("otpauth://totp/", qrStub.LastText);
            Assert.AreSame(expectedPixels, viewModel.PixelData);
            Assert.IsTrue(viewModel.SaveImageCommand.CanExecute(null));
            CollectionAssert.Contains(changedProperties, nameof(CodeViewModel.PixelData));
            Assert.IsGreaterThan(0, canExecuteChangedCount);
        }

        [UITestMethod]
        public void InitializeForExistingValue_CorruptedProtectedKey_ThrowsCryptographicException()
        {
            // Arrange
            StubQrGenerationService qrStub = new();
            CodeViewModel viewModel = new(qrStub);
            HashingData entity = new()
            {
                Name = "alice@example.com",
                Issuer = "Example",
                Algorithm = AlgoName.SHA1,
                TotpLength = 6,
                SecretKeyEncrypted = [1, 2, 3, 4],
            };

            // Act & Assert
            Assert.ThrowsExactly<CryptographicException>(() => viewModel.InitializeForExistingValue(entity));
        }
    }
}

