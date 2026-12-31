// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Services;
using Mallow.Test.Fakes.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class TotpGeneratorTests
    {
        private static readonly byte[] Sha1Secret = Encoding.ASCII.GetBytes("12345678901234567890");
        private static readonly byte[] Sha256Secret = Encoding.ASCII.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] Sha512Secret = Encoding.ASCII.GetBytes("1234567890123456789012345678901234567890123456789012345678901234");

        [TestMethod]
        [DataRow(59L, 94287082u)]
        [DataRow(1111111109L, 7081804u)]
        [DataRow(1111111111L, 14050471u)]
        [DataRow(1234567890L, 89005924u)]
        [DataRow(2000000000L, 69279037u)]
        [DataRow(20000000000L, 65353130u)]
        public void GenerateTotpAt_Rfc6238Sha1Vector_ReturnsExpectedCode(long unixSeconds, uint expected)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

            // Act
            uint actual = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, timestamp, 30);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        [DataRow(59L, 46119246u)]
        [DataRow(1111111109L, 68084774u)]
        [DataRow(1111111111L, 67062674u)]
        [DataRow(1234567890L, 91819424u)]
        [DataRow(2000000000L, 90698825u)]
        [DataRow(20000000000L, 77737706u)]
        public void GenerateTotpAt_Rfc6238Sha256Vector_ReturnsExpectedCode(long unixSeconds, uint expected)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

            // Act
            uint actual = TotpGenerator.GenerateTotpAt(Sha256Secret, 8, AlgoName.SHA256, timestamp, 30);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        [DataRow(59L, 90693936u)]
        [DataRow(1111111109L, 25091201u)]
        [DataRow(1111111111L, 99943326u)]
        [DataRow(1234567890L, 93441116u)]
        [DataRow(2000000000L, 38618901u)]
        [DataRow(20000000000L, 47863826u)]
        public void GenerateTotpAt_Rfc6238Sha512Vector_ReturnsExpectedCode(long unixSeconds, uint expected)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

            // Act
            uint actual = TotpGenerator.GenerateTotpAt(Sha512Secret, 8, AlgoName.SHA512, timestamp, 30);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        [DataRow(6, 287082u)]
        [DataRow(8, 94287082u)]
        public void GenerateTotpAt_DifferentDigitLengths_ReturnsTruncatedCode(int digits, uint expected)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(59L);

            // Act
            uint actual = TotpGenerator.GenerateTotpAt(Sha1Secret, digits, AlgoName.SHA1, timestamp, 30);

            // Assert
            Assert.AreEqual(expected, actual);
            Assert.IsLessThan(Constants.Pow10Numbers[digits], actual);
        }

        [TestMethod]
        public void GenerateTotpAt_WithinSameTimeStep_ReturnsIdenticalCode()
        {
            // Arrange
            DateTimeOffset startOfStep = DateTimeOffset.FromUnixTimeSeconds(0L);
            DateTimeOffset endOfStep = DateTimeOffset.FromUnixTimeSeconds(29L);

            // Act
            uint first = TotpGenerator.GenerateTotpAt(Sha1Secret, 6, AlgoName.SHA1, startOfStep, 30);
            uint second = TotpGenerator.GenerateTotpAt(Sha1Secret, 6, AlgoName.SHA1, endOfStep, 30);

            // Assert
            Assert.AreEqual(first, second);
        }

        [TestMethod]
        [DataRow(29L, 30L)]
        [DataRow(59L, 60L)]
        public void GenerateTotpAt_AcrossTimeStepBoundary_ReturnsDifferentCode(long beforeBoundary, long atBoundary)
        {
            // Arrange
            DateTimeOffset before = DateTimeOffset.FromUnixTimeSeconds(beforeBoundary);
            DateTimeOffset after = DateTimeOffset.FromUnixTimeSeconds(atBoundary);

            // Act
            uint beforeCode = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, before, 30);
            uint afterCode = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, after, 30);

            // Assert
            Assert.AreNotEqual(beforeCode, afterCode);
        }

        [TestMethod]
        public async Task GenerateTotpWithProtectedKeyAtAsync_ValidProtectedKey_MatchesPlaintextTotp()
        {
            // Arrange
            FakeKeyManagingService keyManagingService = new();
            TotpGenerator generator = new(keyManagingService);
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(1234567890L);
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(
                Sha1Secret,
                entropy,
                DataProtectionScope.CurrentUser);

            // Act
            uint actual = await generator.GenerateTotpWithProtectedKeyAtAsync(protectedKey, 8, AlgoName.SHA1, timestamp, 30);

            // Assert
            Assert.AreEqual(89005924u, actual);
        }

        [TestMethod]
        public async Task GenerateTotpWithProtectedKeyAtAsync_CorruptedProtectedKey_ThrowsCryptographicException()
        {
            // Arrange
            FakeKeyManagingService keyManagingService = new();
            TotpGenerator generator = new(keyManagingService);
            byte[] corrupted = [1, 2, 3, 4, 5];
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(59L);

            // Act & Assert
            await Assert.ThrowsExactlyAsync<CryptographicException>(() =>
                generator.GenerateTotpWithProtectedKeyAtAsync(corrupted, 6, AlgoName.SHA1, timestamp, 30));
        }

        [TestMethod]
        public async Task GenerateTotpWithProtectedKeyAtAsync_DifferentMasterKey_ThrowsCryptographicException()
        {
            // Arrange
            FakeKeyManagingService writerKeyService = new();
            FakeKeyManagingService readerKeyService = new();
            TotpGenerator generator = new(readerKeyService);
            byte[] entropy = await writerKeyService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(
                Sha1Secret,
                entropy,
                DataProtectionScope.CurrentUser);
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(1234567890L);

            // Act & Assert
            await Assert.ThrowsExactlyAsync<CryptographicException>(() =>
                generator.GenerateTotpWithProtectedKeyAtAsync(protectedKey, 8, AlgoName.SHA1, timestamp, 30));
        }

        [TestMethod]
        [DataRow(AlgoName.NotSpecified)]
        [DataRow((AlgoName)99)]
        public void GenerateTotpAt_InvalidAlgorithm_ThrowsInvalidOperationException(AlgoName algo)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(59L);

            // Act & Assert
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                TotpGenerator.GenerateTotpAt(Sha1Secret, 6, algo, timestamp, 30));
        }

        [TestMethod]
        [DataRow(-1)]
        [DataRow(10)]
        public void GenerateTotpAt_OutOfRangeDigitLength_ThrowsException(int invalidLength)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(59L);

            // Act & Assert
            Assert.ThrowsExactly<IndexOutOfRangeException>(() =>
                TotpGenerator.GenerateTotpAt(Sha1Secret, invalidLength, AlgoName.SHA1, timestamp, 30));
        }

        [TestMethod]
        [DataRow(15, 15L, 94287082u)]
        [DataRow(60, 60L, 94287082u)]
        [DataRow(60, 119L, 94287082u)]
        public void GenerateTotpAt_CustomPeriodMatchingRfc6238Counter_ReturnsExpectedCode(int period, long unixSeconds, uint expected)
        {
            // Arrange
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

            // Act
            uint actual = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, timestamp, period);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [TestMethod]
        public void GenerateTotpAt_CustomPeriodWithinAndAcrossBoundary_ChangesOnlyOnBoundary()
        {
            // Arrange
            DateTimeOffset startOfStep = DateTimeOffset.FromUnixTimeSeconds(0L);
            DateTimeOffset endOfStep = DateTimeOffset.FromUnixTimeSeconds(59L);
            DateTimeOffset nextStep = DateTimeOffset.FromUnixTimeSeconds(60L);

            // Act
            uint startCode = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, startOfStep, 60);
            uint endCode = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, endOfStep, 60);
            uint nextCode = TotpGenerator.GenerateTotpAt(Sha1Secret, 8, AlgoName.SHA1, nextStep, 60);

            // Assert
            Assert.AreEqual(startCode, endCode);
            Assert.AreNotEqual(endCode, nextCode);
        }

        [TestMethod]
        public async Task GenerateTotpWithProtectedKeyAtAsync_CustomPeriod_MatchesPlaintextTotp()
        {
            // Arrange
            FakeKeyManagingService keyManagingService = new();
            TotpGenerator generator = new(keyManagingService);
            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeSeconds(60L);
            byte[] entropy = await keyManagingService.ReadSecretAsync();
            byte[] protectedKey = ProtectedData.Protect(
                Sha1Secret,
                entropy,
                DataProtectionScope.CurrentUser);

            // Act
            uint actual = await generator.GenerateTotpWithProtectedKeyAtAsync(protectedKey, 8, AlgoName.SHA1, timestamp, 60);

            // Assert
            Assert.AreEqual(94287082u, actual);
        }
    }
}

