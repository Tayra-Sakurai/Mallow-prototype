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
using Mallow.Test.Stubs.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace Mallow.Test.ViewModels
{
    [TestClass]
    public sealed class HomeViewModelTests
    {
        private FakeSqliteHaneContextFactory contextFactory = null!;
        private StubDispatcherService dispatcherStub = null!;
        private FakeUriHandlingService uriHandlingFake = null!;
        private FakeKeyManagingService keyManagingFake = null!;
        private TotpGenerator totpGenerator = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            contextFactory = new FakeSqliteHaneContextFactory();
            dispatcherStub = new StubDispatcherService();
            uriHandlingFake = new FakeUriHandlingService();
            keyManagingFake = new FakeKeyManagingService();
            totpGenerator = new TotpGenerator(keyManagingFake);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            WeakReferenceMessenger.Default.UnregisterAll(this);
            contextFactory.Dispose();
        }

        private async Task<HashingData> SeedEntityAsync(string name = "alice@example.com", string issuer = "Example")
        {
            byte[] key = Encoding.ASCII.GetBytes("12345678901234567890");
            byte[] entropy = await keyManagingFake.ReadSecretAsync();
            HashingData entity = new()
            {
                Name = name,
                Issuer = issuer,
                Algorithm = AlgoName.SHA1,
                TotpLength = 6,
                SecretKeyEncrypted = ProtectedData.Protect(key, entropy, DataProtectionScope.CurrentUser),
            };

            using HaneContext context = await contextFactory.CreateDbContextAsync();
            context.Hashings.Add(entity);
            await context.SaveChangesAsync();
            return entity;
        }

        private HomeViewModel CreateViewModel(StubCodeReaderService? codeReaderStub = null)
        {
            return new HomeViewModel(
                contextFactory,
                dispatcherStub,
                codeReaderStub ?? new StubCodeReaderService(new Uri("otpauth://totp/alice?secret=JBSWY3DPEHPK3PXP")),
                uriHandlingFake,
                totpGenerator);
        }

        [TestMethod]
        public async Task LoadAsync_WithSeededDatabase_PopulatesHashingDataCollection()
        {
            // Arrange
            await SeedEntityAsync("alice@example.com", "Acme");
            await SeedEntityAsync("bob@example.com", "Contoso");
            using HomeViewModel viewModel = CreateViewModel();

            // Act
            await viewModel.LoadAsync();

            // Assert
            Assert.HasCount(2, viewModel.HashingData);
            Assert.AreEqual("alice@example.com", viewModel.HashingData[0].Name);
            Assert.AreEqual("bob@example.com", viewModel.HashingData[1].Name);
        }

        [TestMethod]
        public async Task SelectedData_WhenChanged_UpdatesSelectionDependentCommandsAndNotifications()
        {
            // Arrange
            await SeedEntityAsync();
            using HomeViewModel viewModel = CreateViewModel();
            await viewModel.LoadAsync();

            List<string?> changedProperties = [];
            int removeCanExecChanges = 0;
            int copyCanExecChanges = 0;
            int imageCanExecChanges = 0;

            viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
            viewModel.RemoveCommand.CanExecuteChanged += (_, _) => removeCanExecChanges++;
            viewModel.CopyToClipboardCommand.CanExecuteChanged += (_, _) => copyCanExecChanges++;
            viewModel.RequestImageCommand.CanExecuteChanged += (_, _) => imageCanExecChanges++;

            Assert.IsFalse(viewModel.RemoveCommand.CanExecute(null));
            Assert.IsFalse(viewModel.CopyToClipboardCommand.CanExecute(null));
            Assert.IsFalse(viewModel.RequestImageCommand.CanExecute(null));

            // Act
            viewModel.SelectedData = viewModel.HashingData[0];

            // Assert
            CollectionAssert.Contains(changedProperties, nameof(HomeViewModel.SelectedData));
            Assert.IsGreaterThan(0, removeCanExecChanges);
            Assert.IsGreaterThan(0, copyCanExecChanges);
            Assert.IsGreaterThan(0, imageCanExecChanges);
            Assert.IsTrue(viewModel.RemoveCommand.CanExecute(null));
            Assert.IsTrue(viewModel.CopyToClipboardCommand.CanExecute(null));
            Assert.IsTrue(viewModel.RequestImageCommand.CanExecute(null));
        }

        [TestMethod]
        public async Task RemoveCommand_WithSelectedItem_RemovesFromCollectionAndDatabase()
        {
            // Arrange
            await SeedEntityAsync();
            using HomeViewModel viewModel = CreateViewModel();
            await viewModel.LoadAsync();
            viewModel.SelectedData = viewModel.HashingData[0];

            // Act
            await viewModel.RemoveCommand.ExecuteAsync(null);

            // Assert
            Assert.HasCount(0, viewModel.HashingData);
            using HaneContext verifyContext = await contextFactory.CreateDbContextAsync();
            Assert.HasCount(0, await verifyContext.Hashings.ToListAsync());
        }

        [TestMethod]
        public async Task Receive_ItemAddedMessage_ReloadsHashingDataCollection()
        {
            // Arrange
            using HomeViewModel viewModel = CreateViewModel();
            HashingData added = await SeedEntityAsync("charlie@example.com", "Example");

            // Act
            viewModel.Receive(new ItemAddedMessage(added));
            await Task.Delay(100);

            // Assert
            Assert.HasCount(1, viewModel.HashingData);
            Assert.AreEqual("charlie@example.com", viewModel.HashingData[0].Name);
        }

        [TestMethod]
        public async Task AddFromFileCommand_ValidQrFile_ReadsUriAndSendsItemAddingMessage()
        {
            // Arrange
            Uri expectedUri = new("otpauth://totp/Acme:alice@example.com?secret=JBSWY3DPEHPK3PXP&issuer=Acme");
            StubCodeReaderService codeReaderStub = new(expectedUri);
            using HomeViewModel viewModel = CreateViewModel(codeReaderStub);
            RawHashingData? addedRaw = null;

            WeakReferenceMessenger.Default.Register<FilePickerRequestedMessage>(this, (_, msg) => msg.Reply(@"C:\temp\qr.png"));
            WeakReferenceMessenger.Default.Register<ItemAddingMessage>(this, (_, msg) => addedRaw = msg.Value);

            // Act
            await viewModel.AddFromFileCommand.ExecuteAsync(null);

            // Assert
            Assert.AreEqual(@"C:\temp\qr.png", codeReaderStub.LastPath);
            Assert.IsNotNull(addedRaw);
            Assert.AreEqual("Acme", addedRaw.Issuer);
            Assert.AreEqual("Acme:alice@example.com", addedRaw.Label);
        }

        [TestMethod]
        public void UriHandlingService_ProtocolActivated_SendsItemAddingMessage()
        {
            // Arrange
            using HomeViewModel viewModel = CreateViewModel();
            Uri incoming = new("otpauth://totp/Acme:dave@example.com?secret=JBSWY3DPEHPK3PXP&issuer=Acme");
            RawHashingData? addedRaw = null;
            WeakReferenceMessenger.Default.Register<ItemAddingMessage>(this, (_, msg) => addedRaw = msg.Value);

            // Act
            uriHandlingFake.HandleUri(incoming);

            // Assert
            Assert.IsNotNull(addedRaw);
            Assert.AreEqual("Acme:dave@example.com", addedRaw.Label);
            Assert.AreEqual("Acme", addedRaw.Issuer);
        }

        [TestMethod]
        public async Task UpdateTimeDisplayAsync_WithinAndAcrossStepBoundary_UpdatesElapsedAndNotifiesOncePerRollover()
        {
            // Arrange
            await SeedEntityAsync();
            using HomeViewModel viewModel = CreateViewModel();
            await viewModel.LoadAsync();
            DateTimeOffset now = DateTimeOffset.UtcNow;
            long currentStepStart = (now.ToUnixTimeSeconds() / 30L) * 30L;
            DateTimeOffset sameStepTick = DateTimeOffset.FromUnixTimeSeconds(currentStepStart + 15L);
            DateTimeOffset nextStepTick = DateTimeOffset.FromUnixTimeSeconds(currentStepStart + 30L);
            DateTimeOffset nextStepSecondTick = DateTimeOffset.FromUnixTimeSeconds(currentStepStart + 31L);

            int totpChangedCount = 0;
            viewModel.HashingData[0].PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(HashingDataViewModel.Totp))
                {
                    totpChangedCount++;
                }
            };

            // Act - same step
            await viewModel.UpdateTimeDisplayAsync(sameStepTick);

            // Assert - no rollover notification yet
            Assert.AreEqual(15d, viewModel.TimeElapsed, 0.001);
            Assert.AreEqual(sameStepTick.ToLocalTime().ToString("G"), viewModel.TimeText);
            Assert.AreEqual(0, totpChangedCount);

            // Act - rollover to next 30s step
            await viewModel.UpdateTimeDisplayAsync(nextStepTick);

            // Assert - notified once on rollover
            Assert.AreEqual(0d, viewModel.TimeElapsed, 0.001);
            Assert.AreEqual(1, totpChangedCount);

            // Act - second tick in the same new 30s step
            await viewModel.UpdateTimeDisplayAsync(nextStepSecondTick);

            // Assert - must NOT re-notify within the same step
            Assert.AreEqual(1d, viewModel.TimeElapsed, 0.001);
            Assert.AreEqual(1, totpChangedCount);
        }

        [TestMethod]
        public void Dispose_CalledWhileLoopActive_CancelsCleanlyWithoutThrowing()
        {
            // Arrange
            HomeViewModel viewModel = CreateViewModel();

            // Act & Assert
            viewModel.Dispose();
        }
    }
}
