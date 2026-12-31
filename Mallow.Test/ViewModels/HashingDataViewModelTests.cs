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

        private async Task<HashingData> CreateValidEntityAsync(int totpLength = 6, int period = 30)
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
                Period = period,
                SecretKeyEncrypted = protectedKey,
            };
        }

        [TestMethod]
        public async Task Properties_InitialEntity_ExposeEntityValuesAndFormattedTotp()
        {
            // Arrange
            HashingData entity = await CreateValidEntityAsync(totpLength: 6, period: 30);
            HashingDataViewModel viewModel = new(entity, totpGenerator);

            // Act
            await viewModel.RefreshTotpAsync();
            string totp = viewModel.Totp;

            // Assert
            Assert.AreSame(entity, viewModel.Entity);
            Assert.AreEqual("alice@example.com", viewModel.Name);
            Assert.AreEqual("Example", viewModel.Issuer);
            Assert.AreEqual(30d, viewModel.Period);
            Assert.IsGreaterThan(0d, viewModel.RemainingSeconds);
            Assert.IsLessThanOrEqualTo(30d, viewModel.RemainingSeconds);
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

        [TestMethod]
        [DataRow(15, 0L, 15d)]
        [DataRow(30, 12L, 18d)]
        [DataRow(60, 45L, 15d)]
        public async Task RefreshTotpAtAsync_CustomPeriod_ExposesPeriodAndSetsRemainingSeconds(int period, long unixSeconds, double expectedRemaining)
        {
            // Arrange
            HashingData entity = await CreateValidEntityAsync(period: period);
            HashingDataViewModel viewModel = new(entity, totpGenerator);
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

            // Act
            await viewModel.RefreshTotpAtAsync(timestamp);

            // Assert
            Assert.AreEqual(period, viewModel.Period);
            Assert.AreEqual(expectedRemaining, viewModel.RemainingSeconds, 0.001);
        }

        [TestMethod]
        public async Task RefreshTotpAtAsync_AndProperties_RaisePropertyChangedForRemainingSecondsAndTotp()
        {
            // Arrange
            HashingDataViewModel viewModel = new(await CreateValidEntityAsync(), totpGenerator);
            List<string?> changedProperties = [];
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

            // Act
            viewModel.RemainingSeconds = 12.5d;
            viewModel.Totp = "123456";

            // Assert
            CollectionAssert.Contains(changedProperties, nameof(HashingDataViewModel.RemainingSeconds));
            CollectionAssert.Contains(changedProperties, nameof(HashingDataViewModel.Totp));
            Assert.AreEqual(12.5d, viewModel.RemainingSeconds, 0.001);
            Assert.AreEqual("123456", viewModel.Totp);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-30)]
        public async Task RefreshTotpAtAsync_NonPositivePeriod_ThrowsInvalidOperationException(int period)
        {
            // Arrange
            HashingDataViewModel viewModel = new(await CreateValidEntityAsync(period: period), totpGenerator);
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(60L);

            // Act & Assert
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => viewModel.RefreshTotpAtAsync(timestamp));
        }

        [TestMethod]
        public async Task TryAdvanceTimeStep_CustomPeriodBoundary_AdvancesOnlyOnRollover()
        {
            // Arrange
            HashingDataViewModel viewModel = new(await CreateValidEntityAsync(period: 60), totpGenerator);
            DateTimeOffset start = DateTimeOffset.FromUnixTimeSeconds(120L);
            await viewModel.RefreshTotpAtAsync(start);

            // Act & Assert - same 60s window
            bool changedAt30 = viewModel.TryAdvanceTimeStep(start.AddSeconds(30), out double remainingAt30);
            Assert.IsFalse(changedAt30);
            Assert.AreEqual(30d, remainingAt30, 0.001);

            bool changedAt59 = viewModel.TryAdvanceTimeStep(start.AddSeconds(59), out double remainingAt59);
            Assert.IsFalse(changedAt59);
            Assert.AreEqual(1d, remainingAt59, 0.001);

            // Act & Assert - rollover at 60s
            bool changedAt60 = viewModel.TryAdvanceTimeStep(start.AddSeconds(60), out double remainingAt60);
            Assert.IsTrue(changedAt60);
            Assert.AreEqual(60d, remainingAt60, 0.001);

            // Act & Assert - second tick inside new 60s window
            bool changedAt61 = viewModel.TryAdvanceTimeStep(start.AddSeconds(61), out double remainingAt61);
            Assert.IsFalse(changedAt61);
            Assert.AreEqual(59d, remainingAt61, 0.001);
        }
    }
}

