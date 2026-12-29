// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using Hane.Services;
using Mallow.Test.Fakes.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class HashingDataProtectionServiceTests
    {
        private static readonly byte[] SampleKey = Encoding.ASCII.GetBytes("12345678901234567890");
        private FakeKeyManagingService keyManagingService = null!;
        private HashingDataProtectionService service = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            keyManagingService = new FakeKeyManagingService();
            service = new HashingDataProtectionService(keyManagingService);
        }

        [TestMethod]
        public async Task GenerateHashingDataAsync_WithIssuerAndAccountLabel_SplitsFieldsAndEncryptsKey()
        {
            // Arrange
            RawHashingData raw = new(SampleKey, "Acme", AlgoName.SHA256, 8, "Acme:alice@example.com");

            // Act
            HashingData entity = await service.GenerateHashingDataAsync(raw);

            // Assert
            Assert.AreEqual("Acme", entity.IssuerFromLabel);
            Assert.AreEqual("alice@example.com", entity.Name);
            Assert.AreEqual("Acme", entity.Issuer);
            Assert.AreEqual(AlgoName.SHA256, entity.Algorithm);
            Assert.AreEqual(8, entity.TotpLength);
            Assert.IsFalse(entity.SecretKeyEncrypted.SequenceEqual(SampleKey));
        }

        [TestMethod]
        public async Task GenerateHashingDataAsync_ThenUnprotectHashingDataAsync_RoundTripsAllFields()
        {
            // Arrange
            RawHashingData original = new(SampleKey, "Example", AlgoName.SHA512, 8, "ExampleLabel:alice@example.com");

            // Act
            HashingData entity = await service.GenerateHashingDataAsync(original);
            RawHashingData recovered = await service.UnprotectHashingDataAsync(entity);

            // Assert
            Assert.AreSequenceEqual(original.SecretKey, recovered.SecretKey);
            Assert.AreEqual(original.Issuer, recovered.Issuer);
            Assert.AreEqual(original.AlgoName, recovered.AlgoName);
            Assert.AreEqual(original.Digits, recovered.Digits);
            Assert.AreEqual(original.Label, recovered.Label);
        }

        [TestMethod]
        public async Task GenerateHashingDataAsync_LabelWithMultipleColons_SplitsIntoTwoPartsOnly()
        {
            // Arrange
            RawHashingData raw = new(SampleKey, "Acme", AlgoName.SHA1, 6, "Acme:user:extra");

            // Act
            HashingData entity = await service.GenerateHashingDataAsync(raw);

            // Assert
            Assert.AreEqual("Acme", entity.IssuerFromLabel);
            Assert.AreEqual("user:extra", entity.Name);
        }

        [TestMethod]
        public async Task GenerateHashingDataAsync_LabelWithoutColon_PlacesValueInIssuerFromLabelAndLeavesNameEmpty()
        {
            // Arrange
            RawHashingData raw = new(SampleKey, "Acme", AlgoName.SHA1, 6, "alice@example.com");

            // Act
            HashingData entity = await service.GenerateHashingDataAsync(raw);

            // Assert
            Assert.AreEqual("alice@example.com", entity.IssuerFromLabel);
            Assert.AreEqual(string.Empty, entity.Name);
        }

        [TestMethod]
        public async Task UnprotectHashingDataAsync_CorruptedCiphertext_ThrowsCryptographicException()
        {
            // Arrange
            HashingData entity = new()
            {
                IssuerFromLabel = "Acme",
                Name = "alice",
                Issuer = "Acme",
                Algorithm = AlgoName.SHA1,
                TotpLength = 6,
                SecretKeyEncrypted = [1, 2, 3, 4, 5],
            };

            // Act & Assert
            await Assert.ThrowsExactlyAsync<CryptographicException>(() => service.UnprotectHashingDataAsync(entity));
        }

        [TestMethod]
        public async Task UnprotectHashingDataAsync_DifferentMasterKey_ThrowsCryptographicException()
        {
            // Arrange
            RawHashingData original = new(SampleKey, "Example", AlgoName.SHA1, 6, "Example:alice");
            HashingData entity = await service.GenerateHashingDataAsync(original);
            HashingDataProtectionService otherService = new(new FakeKeyManagingService());

            // Act & Assert
            await Assert.ThrowsExactlyAsync<CryptographicException>(() => otherService.UnprotectHashingDataAsync(entity));
        }

        [TestMethod]
        public async Task GenerateHashingDataAsync_NullSecretKey_ThrowsArgumentNullException()
        {
            // Arrange
            RawHashingData raw = new(null!, "Acme", AlgoName.SHA1, 6, "Acme:alice");

            // Act & Assert
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => service.GenerateHashingDataAsync(raw));
        }
    }
}

