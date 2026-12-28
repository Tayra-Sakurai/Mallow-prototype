// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text;

namespace Mallow.Test.Services
{
    [TestClass]
    public sealed class Base32EncodingTests
    {
        [DataTestMethod]
        [DataRow("", "")]
        [DataRow("f", "MY======")]
        [DataRow("fo", "MZXQ====")]
        [DataRow("foo", "MZXW6===")]
        [DataRow("foob", "MZXW6YQ=")]
        [DataRow("fooba", "MZXW6YTB")]
        [DataRow("foobar", "MZXW6YTBOI======")]
        public void Encode_Rfc4648VectorsWithPadding_ReturnsExpectedString(string input, string expected)
        {
            // Arrange
            byte[] data = Encoding.ASCII.GetBytes(input);

            // Act
            string actual = Base32Encoding.Encode(data, includePadding: true);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [DataTestMethod]
        [DataRow("", "")]
        [DataRow("f", "MY")]
        [DataRow("fo", "MZXQ")]
        [DataRow("foo", "MZXW6")]
        [DataRow("foob", "MZXW6YQ")]
        [DataRow("fooba", "MZXW6YTB")]
        [DataRow("foobar", "MZXW6YTBOI")]
        public void Encode_Rfc4648VectorsWithoutPadding_ReturnsExpectedString(string input, string expected)
        {
            // Arrange
            byte[] data = Encoding.ASCII.GetBytes(input);

            // Act
            string actual = Base32Encoding.Encode(data, includePadding: false);

            // Assert
            Assert.AreEqual(expected, actual);
        }

        [DataTestMethod]
        [DataRow("", "")]
        [DataRow("MY======", "f")]
        [DataRow("MZXQ====", "fo")]
        [DataRow("MZXW6===", "foo")]
        [DataRow("MZXW6YQ=", "foob")]
        [DataRow("MZXW6YTB", "fooba")]
        [DataRow("MZXW6YTBOI======", "foobar")]
        [DataRow("MY", "f")]
        [DataRow("MZXQ", "fo")]
        [DataRow("MZXW6", "foo")]
        [DataRow("MZXW6YQ", "foob")]
        [DataRow("MZXW6YTBOI", "foobar")]
        public void Decode_Rfc4648VectorsPaddedAndUnpadded_ReturnsExpectedBytes(string encoded, string expectedText)
        {
            // Arrange
            byte[] expected = Encoding.ASCII.GetBytes(expectedText);

            // Act
            byte[] actual = Base32Encoding.Decode(encoded);

            // Assert
            Assert.AreSequenceEqual(expected, actual);
        }

        [TestMethod]
        public void Decode_KnownSecret_ReturnsExpectedBytes()
        {
            // Arrange
            byte[] expected = [0x48, 0x65, 0x6C, 0x6C, 0x6F, 0x21, 0xDE, 0xAD, 0xBE, 0xEF];

            // Act
            byte[] actual = Base32Encoding.Decode("JBSWY3DPEHPK3PXP");

            // Assert
            Assert.AreSequenceEqual(expected, actual);
        }

        [TestMethod]
        public void Encode_NullInput_ThrowsArgumentNullException()
        {
            // Arrange
            byte[]? input = null;

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => Base32Encoding.Encode(input!));
        }

        [TestMethod]
        public void Decode_NullInput_ThrowsArgumentNullException()
        {
            // Arrange
            string? input = null;

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => Base32Encoding.Decode(input!));
        }

        [DataTestMethod]
        [DataRow("mzxw6===")]
        [DataRow("MZXW 6")]
        [DataRow("MZXW6\t")]
        [DataRow("0189====")]
        [DataRow("MY=")]
        [DataRow("MZXW6====")]
        [DataRow("=ZXW6===")]
        [DataRow("MZ")]
        public void Decode_InvalidInput_ThrowsFormatException(string invalidInput)
        {
            // Arrange & Act & Assert
            Assert.ThrowsExactly<FormatException>(() => Base32Encoding.Decode(invalidInput));
        }
    }
}

