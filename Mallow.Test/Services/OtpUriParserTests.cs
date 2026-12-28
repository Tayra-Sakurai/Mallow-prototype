// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Models;
using Hane.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class OtpUriParserTests
    {
        private static readonly byte[] SampleKey = [0x48, 0x65, 0x6C, 0x6C, 0x6F, 0x21, 0xDE, 0xAD, 0xBE, 0xEF];
        private const string SampleKeyBase32 = "JBSWY3DPEHPK3PXP";

        [TestMethod]
        public void ParseUri_ValidFullTotpUri_ReturnsExpectedRawHashingData()
        {
            // Arrange
            Uri uri = new($"otpauth://totp/Acme:alice@example.com?secret={SampleKeyBase32}&issuer=Acme&algorithm=SHA256&digits=8&period=30");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreSequenceEqual(SampleKey, result.SecretKey);
            Assert.AreEqual("Acme", result.Issuer);
            Assert.AreEqual(AlgoName.SHA256, result.AlgoName);
            Assert.AreEqual(8, result.Digits);
            Assert.AreEqual("Acme:alice@example.com", result.Label);
        }

        [TestMethod]
        public void ParseUri_MinimalTotpUri_AppliesDefaultParameters()
        {
            // Arrange
            Uri uri = new($"otpauth://totp/alice@example.com?secret={SampleKeyBase32}");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreSequenceEqual(SampleKey, result.SecretKey);
            Assert.AreEqual(string.Empty, result.Issuer);
            Assert.AreEqual(AlgoName.SHA1, result.AlgoName);
            Assert.AreEqual(6, result.Digits);
            Assert.AreEqual("alice@example.com", result.Label);
        }

        [TestMethod]
        [DataRow("SHA1", AlgoName.SHA1)]
        [DataRow("SHA256", AlgoName.SHA256)]
        [DataRow("SHA512", AlgoName.SHA512)]
        public void ParseUri_SupportedAlgorithms_MapsAlgoNameCorrectly(string algoText, AlgoName expectedAlgo)
        {
            // Arrange
            Uri uri = new($"otpauth://totp/user?secret={SampleKeyBase32}&algorithm={algoText}");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreEqual(expectedAlgo, result.AlgoName);
        }

        [TestMethod]
        public void ParseUri_PaddedBase32Secret_DecodesSecretCorrectly()
        {
            // Arrange
            Uri uri = new("otpauth://totp/user?secret=MZXW6===");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreSequenceEqual("foo"u8.ToArray(), result.SecretKey);
        }

        [TestMethod]
        public void ParseUri_IssuerOnlyInLabelPrefix_PreservesFullLabelWithoutSplitting()
        {
            // Arrange
            Uri uri = new($"otpauth://totp/ExampleCorp:bob@example.com?secret={SampleKeyBase32}");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreEqual(string.Empty, result.Issuer);
            Assert.AreEqual("ExampleCorp:bob@example.com", result.Label);
        }

        [TestMethod]
        public void ParseUri_IssuerOnlyInQuery_SetsIssuer()
        {
            // Arrange
            Uri uri = new($"otpauth://totp/bob@example.com?secret={SampleKeyBase32}&issuer=ExampleCorp");

            // Act
            RawHashingData result = OtpUriParser.ParseUri(uri);

            // Assert
            Assert.AreEqual("ExampleCorp", result.Issuer);
            Assert.AreEqual("bob@example.com", result.Label);
        }

        [TestMethod]
        public void GenerateUri_ThenParseUri_RoundTripsAllFieldsIncludingUnicode()
        {
            // Arrange
            RawHashingData original = new(SampleKey, "日本語Issuer", AlgoName.SHA512, 8, "ユーザー@example.com");

            // Act
            Uri generated = OtpUriParser.GenerateUri(original);
            RawHashingData parsed = OtpUriParser.ParseUri(generated);

            // Assert
            Assert.AreEqual("otpauth", generated.Scheme);
            Assert.AreEqual("totp", generated.Host);
            Assert.AreSequenceEqual(original.SecretKey, parsed.SecretKey);
            Assert.AreEqual(original.Issuer, parsed.Issuer);
            Assert.AreEqual(original.AlgoName, parsed.AlgoName);
            Assert.AreEqual(original.Digits, parsed.Digits);
            Assert.AreEqual(original.Label, parsed.Label);
        }

        [TestMethod]
        public void ParseUri_NullUri_ThrowsArgumentNullException()
        {
            // Arrange & Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => OtpUriParser.ParseUri(null!));
        }

        [TestMethod]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&period=60")]
        [DataRow("otpauth://hotp/Example:alice@example.com?secret=JBSWY3DPEHPK3PXP&counter=1")]
        public void ParseUri_HotpUri_ThrowsNotSupportedException(string otpUri)
        {
            // Arrange
            Uri uri = new(otpUri);

            // Act & Assert
            Assert.ThrowsExactly<NotSupportedException>(() => OtpUriParser.ParseUri(uri));
        }

        [TestMethod]
        [DataRow("https://example.com/totp/user?secret=JBSWY3DPEHPK3PXP")]
        [DataRow("otpauth://unknown/user?secret=JBSWY3DPEHPK3PXP")]
        [DataRow("otpauth://totp/user")]
        [DataRow("otpauth://totp/user?secret=")]
        [DataRow("otpauth://totp/user?secret=not-valid-base32!")]
        [DataRow("otpauth://totp/?secret=JBSWY3DPEHPK3PXP")]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&algorithm=MD5")]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&digits=5")]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&digits=9")]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&digits=abc")]
        [DataRow("otpauth://totp/user?secret=JBSWY3DPEHPK3PXP&secret=JBSWY3DPEHPK3PXP")]
        public void ParseUri_InvalidOtpUri_ThrowsFormatException(string uriText)
        {
            // Arrange
            Uri uri = new(uriText);

            // Act & Assert
            Assert.ThrowsExactly<FormatException>(() => OtpUriParser.ParseUri(uri));
        }

        [TestMethod]
        public void GenerateUri_NullData_ThrowsArgumentNullException()
        {
            // Arrange & Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => OtpUriParser.GenerateUri(null!));
        }

        [TestMethod]
        public void GenerateUri_NullSecretKey_ThrowsArgumentNullException()
        {
            // Arrange
            RawHashingData data = new(null!, "Issuer", AlgoName.SHA1, 6, "alice");

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => OtpUriParser.GenerateUri(data));
        }

        [TestMethod]
        [DataRow(new byte[0], "alice")]
        [DataRow(new byte[] { 1, 2, 3 }, "")]
        [DataRow(new byte[] { 1, 2, 3 }, "   ")]
        public void GenerateUri_EmptySecretOrLabel_ThrowsArgumentException(byte[] secretKey, string label)
        {
            // Arrange
            RawHashingData data = new(secretKey, "Issuer", AlgoName.SHA1, 6, label);

            // Act & Assert
            Assert.ThrowsExactly<ArgumentException>(() => OtpUriParser.GenerateUri(data));
        }

        [TestMethod]
        [DataRow(AlgoName.NotSpecified, 6)]
        [DataRow((AlgoName)99, 6)]
        [DataRow(AlgoName.SHA1, 0)]
        [DataRow(AlgoName.SHA1, 5)]
        [DataRow(AlgoName.SHA1, 9)]
        public void GenerateUri_InvalidAlgorithmOrDigits_ThrowsArgumentOutOfRangeException(AlgoName algo, int digits)
        {
            // Arrange
            RawHashingData data = new(SampleKey, "Issuer", algo, digits, "alice");

            // Act & Assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => OtpUriParser.GenerateUri(data));
        }
    }
}

