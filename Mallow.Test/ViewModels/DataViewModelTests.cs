// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using CommunityToolkit.Mvvm.Messaging;
using Hane.Constants;
using Hane.Contexts;
using Hane.Messages;
using Hane.Models;
using Hane.Services;
using Hane.ViewModels;
using Mallow.Test.Fakes.Contexts;
using Mallow.Test.Fakes.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text;

namespace Mallow.Test.ViewModels
{
    [TestClass]
    public sealed class DataViewModelTests
    {
        private FakeSqliteHaneContextFactory contextFactory = null!;
        private FakeKeyManagingService keyManagingService = null!;
        private HashingDataProtectionService hashingDataProtectionService = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            contextFactory = new FakeSqliteHaneContextFactory();
            keyManagingService = new FakeKeyManagingService();
            hashingDataProtectionService = new HashingDataProtectionService(keyManagingService);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            WeakReferenceMessenger.Default.UnregisterAll(this);
            contextFactory.Dispose();
        }

        [TestMethod]
        public void OtpUriString_WhenSet_NotifiesPropertyChangedAndParseCommandCanExecute()
        {
            // Arrange
            DataViewModel viewModel = new(contextFactory, hashingDataProtectionService);
            List<string?> changedProperties = [];
            int canExecuteChangedCount = 0;
            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
            viewModel.ParseOtpUriStringCommand.CanExecuteChanged += (_, _) => canExecuteChangedCount++;

            // Assert initial
            Assert.IsFalse(viewModel.ParseOtpUriStringCommand.CanExecute(null));

            // Act
            viewModel.OtpUriString = "otpauth://totp/Example:alice@example.com?secret=JBSWY3DPEHPK3PXP";

            // Assert
            CollectionAssert.Contains(changedProperties, nameof(DataViewModel.OtpUriString));
            Assert.IsGreaterThan(0, canExecuteChangedCount);
            Assert.IsTrue(viewModel.ParseOtpUriStringCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task NameAndIssuer_EmptyOrValid_UpdateValidationErrorsAndSaveCommandCanExecute()
        {
            // Arrange
            DataViewModel viewModel = new(contextFactory, hashingDataProtectionService);
            RawHashingData raw = new(Encoding.ASCII.GetBytes("12345678901234567890"), "Example", AlgoName.SHA1, 6, "Example:alice");
            List<string?> errorChangedProperties = [];
            viewModel.ErrorsChanged += (_, args) => errorChangedProperties.Add(args.PropertyName);
            await viewModel.InitializeFromRawDataAsync(raw);
            Assert.IsTrue(viewModel.SaveCommand.CanExecute(null));

            // Act - clear required Name
            viewModel.Name = string.Empty;

            // Assert
            Assert.IsTrue(viewModel.HasErrors);
            Assert.IsFalse(viewModel.SaveCommand.CanExecute(null));
            CollectionAssert.Contains(errorChangedProperties, nameof(DataViewModel.Name));

            // Act - restore Name, clear required Issuer
            viewModel.Name = "alice@example.com";
            Assert.IsFalse(viewModel.HasErrors);
            Assert.IsTrue(viewModel.SaveCommand.CanExecute(null));

            viewModel.Issuer = string.Empty;

            // Assert
            Assert.IsTrue(viewModel.HasErrors);
            Assert.IsFalse(viewModel.SaveCommand.CanExecute(null));
            CollectionAssert.Contains(errorChangedProperties, nameof(DataViewModel.Issuer));

            // Act - restore Issuer
            viewModel.Issuer = "Example";

            // Assert
            Assert.IsFalse(viewModel.HasErrors);
            Assert.IsTrue(viewModel.SaveCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task ParseOtpUriStringCommand_ValidUri_PopulatesFieldsAndEnablesSave()
        {
            // Arrange
            DataViewModel viewModel = new(contextFactory, hashingDataProtectionService)
            {
                OtpUriString = "otpauth://totp/Acme:bob@example.com?secret=JBSWY3DPEHPK3PXP&issuer=Acme&algorithm=SHA256&digits=8",
            };

            // Act
            await viewModel.ParseOtpUriStringCommand.ExecuteAsync(null);

            // Assert
            Assert.AreEqual("bob@example.com", viewModel.Name);
            Assert.AreEqual("Acme", viewModel.Issuer);
            Assert.IsTrue(viewModel.SaveCommand.CanExecute(null));
        }

        [TestMethod]
        public void ParseOtpUriStringCommand_InvalidUri_IsDisabledWithoutCorruptingName()
        {
            // Arrange
            DataViewModel viewModel = new(contextFactory, hashingDataProtectionService)
            {
                Name = "existing",
                OtpUriString = "not-a-valid-uri",
            };

            // Act & Assert
            Assert.IsFalse(viewModel.ParseOtpUriStringCommand.CanExecute(null));
            Assert.AreEqual("existing", viewModel.Name);
        }

        [TestMethod]
        public async Task SaveCommand_ValidInitializedData_PersistsToDatabaseAndSendsItemAddedMessage()
        {
            // Arrange
            DataViewModel viewModel = new(contextFactory, hashingDataProtectionService);
            RawHashingData raw = new(Encoding.ASCII.GetBytes("12345678901234567890"), "Acme", AlgoName.SHA256, 8, "Acme:alice@example.com");
            await viewModel.InitializeFromRawDataAsync(raw);
            HashingData? receivedEntity = null;
            WeakReferenceMessenger.Default.Register<ItemAddedMessage>(this, (_, msg) => receivedEntity = msg.Value);

            // Act
            await viewModel.SaveCommand.ExecuteAsync(null);

            // Assert
            Assert.IsNotNull(receivedEntity);
            Assert.AreEqual("Acme", receivedEntity.Issuer);
            Assert.AreEqual("Acme", receivedEntity.IssuerFromLabel);
            Assert.AreEqual("alice@example.com", receivedEntity.Name);
            Assert.AreEqual(AlgoName.SHA256, receivedEntity.Algorithm);
            Assert.AreEqual(8, receivedEntity.TotpLength);

            using HaneContext verifyContext = await contextFactory.CreateDbContextAsync();
            List<HashingData> rows = await verifyContext.Hashings.ToListAsync();
            Assert.HasCount(1, rows);
            Assert.AreEqual("alice@example.com", rows[0].Name);
            Assert.AreEqual("Acme", rows[0].IssuerFromLabel);
            Assert.AreEqual("Acme", rows[0].Issuer);
        }
    }
}
