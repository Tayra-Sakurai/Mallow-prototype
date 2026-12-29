// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using Hane.ViewModels;
using Mallow.Test.Fakes.Services;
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
        private static async Task<HashingData> CreateProtectedEntityAsync(FakeKeyManagingService keyManagingService)
        {
            byte[] key = Encoding.ASCII.GetBytes("12345678901234567890");
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(key, entropy, DataProtectionScope.CurrentUser);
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
            FakeKeyManagingService keyManagingService = new();

            // Act
            CodeViewModel viewModel = new(qrStub, keyManagingService);

            // Assert
            Assert.IsNull(viewModel.PixelData);
            Assert.IsFalse(viewModel.SaveImageCommand.CanExecute(null));
            Assert.IsNotNull(viewModel.Bitmap);
        }

        [UITestMethod]
        public async Task InitializeForExistingValueAsync_ValidEntity_GeneratesQrAndEnablesSaveCommand()
        {
            // Arrange
            PixelData expectedPixels = StubQrGenerationService.CreateDefaultPixelData();
            StubQrGenerationService qrStub = new(expectedPixels);
            FakeKeyManagingService keyManagingService = new();
            CodeViewModel viewModel = new(qrStub, keyManagingService);
            HashingData entity = await CreateProtectedEntityAsync(keyManagingService);
            List<string?> changedProperties = [];
            int canExecuteChangedCount = 0;
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
            viewModel.SaveImageCommand.CanExecuteChanged += (_, _) => canExecuteChangedCount++;

            // Act
            await viewModel.InitializeForExistingValueAsync(entity);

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
        public async Task InitializeForExistingValueAsync_CorruptedProtectedKey_ThrowsCryptographicException()
        {
            // Arrange
            StubQrGenerationService qrStub = new();
            FakeKeyManagingService keyManagingService = new();
            CodeViewModel viewModel = new(qrStub, keyManagingService);
            HashingData entity = new()
            {
                Name = "alice@example.com",
                Issuer = "Example",
                Algorithm = AlgoName.SHA1,
                TotpLength = 6,
                SecretKeyEncrypted = [1, 2, 3, 4],
            };

            // Act & Assert
            await Assert.ThrowsExactlyAsync<CryptographicException>(() => viewModel.InitializeForExistingValueAsync(entity));
        }
    }
}

