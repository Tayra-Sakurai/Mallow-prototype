// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using Hane.Services;
using Hane.ViewModels;
using Mallow.Test.Fakes.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace Mallow.Test.ViewModels
{
    [TestClass]
    public sealed class HashingDataViewModelTests
    {
        private FakeKeyManagingService keyManagingService = null!;
        private TotpGenerator totpGenerator = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            keyManagingService = new FakeKeyManagingService();
            totpGenerator = new TotpGenerator(keyManagingService);
        }

        private async Task<HashingData> CreateValidEntityAsync(int totpLength = 6)
        {
            byte[] key = Encoding.ASCII.GetBytes("12345678901234567890");
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(key, entropy, DataProtectionScope.CurrentUser);
            return new HashingData
            {
                Id = 1,
                Name = "alice@example.com",
                Issuer = "Example",
                Algorithm = AlgoName.SHA1,
                TotpLength = totpLength,
                SecretKeyEncrypted = protectedKey,
            };
        }

        [TestMethod]
        public async Task Properties_InitialEntity_ExposeEntityValuesAndFormattedTotp()
        {
            // Arrange
            HashingData entity = await CreateValidEntityAsync(totpLength: 6);
            HashingDataViewModel viewModel = new(entity, totpGenerator);

            // Act
            await viewModel.RefreshTotpAsync();
            string totp = viewModel.Totp;

            // Assert
            Assert.AreSame(entity, viewModel.Entity);
            Assert.AreEqual("alice@example.com", viewModel.Name);
            Assert.AreEqual("Example", viewModel.Issuer);
            Assert.AreEqual(6, totp.Length);
            Assert.IsTrue(totp.All(char.IsAsciiDigit));
        }

        [TestMethod]
        public async Task Totp_EightDigitEntity_ReturnsEightDigitPaddedString()
        {
            // Arrange
            HashingData entity = await CreateValidEntityAsync(totpLength: 8);
            HashingDataViewModel viewModel = new(entity, totpGenerator);

            // Act
            await viewModel.RefreshTotpAsync();
            string totp = viewModel.Totp;

            // Assert
            Assert.AreEqual(8, totp.Length);
            Assert.IsTrue(totp.All(char.IsAsciiDigit));
        }

        [TestMethod]
        public async Task NameAndIssuer_WhenChanged_UpdateEntityAndRaisePropertyChanged()
        {
            // Arrange
            HashingData entity = await CreateValidEntityAsync();
            HashingDataViewModel viewModel = new(entity, totpGenerator);
            List<string?> changedProperties = [];
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

            // Act
            viewModel.Name = "bob@example.com";
            viewModel.Issuer = "NewIssuer";

            // Assert
            Assert.AreEqual("bob@example.com", entity.Name);
            Assert.AreEqual("NewIssuer", entity.Issuer);
            CollectionAssert.Contains(changedProperties, nameof(HashingDataViewModel.Name));
            CollectionAssert.Contains(changedProperties, nameof(HashingDataViewModel.Issuer));
        }

        [TestMethod]
        public async Task NotifyTotpChanged_WhenInvoked_RaisesPropertyChangedForTotp()
        {
            // Arrange
            HashingDataViewModel viewModel = new(await CreateValidEntityAsync(), totpGenerator);
            List<string?> changedProperties = [];
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

            // Act
            viewModel.NotifyTotpChanged();

            // Assert
            Assert.HasCount(1, changedProperties);
            Assert.AreEqual(nameof(HashingDataViewModel.Totp), changedProperties[0]);
        }
    }
}

