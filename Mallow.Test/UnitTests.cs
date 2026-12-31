// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Services;
using Microsoft.UI.Xaml.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Diagnostics;

namespace Mallow.Test
{
    [TestClass]
    public partial class UnitTest1
    {
        [TestMethod]
        public void TestMethod1()
        {
            byte[] key = Base32Encoding.Decode("JBSWY3DPEHPK3PXP");
            Assert.AreEqual(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), DateTimeOffset.Now.ToUnixTimeSeconds());
            Assert.AreSequenceEqual(key, new byte[] { 0x48, 0x65, 0x6C, 0x6C, 0x6F, 0x21, 0xDE, 0xAD, 0xBE, 0xEF });
            Debug.WriteLine(TotpGenerator.GenerateTotp(key, 6, Hane.Constants.AlgoName.SHA1, 30));
        }

        // Use the UITestMethod attribute for tests that need to run on the UI thread.
        [UITestMethod]
        public void TestMethod2()
        {
            var grid = new Grid();
            Assert.AreEqual(0, grid.MinWidth);
        }
    }
}
