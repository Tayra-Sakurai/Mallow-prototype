// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Constants;
using Hane.Contexts;
using Hane.Models;
using Mallow.Test.Fakes.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Mallow.Test.Contexts
{
    [TestClass]
    public sealed class HaneContextTests
    {
        private FakeSqliteHaneContextFactory contextFactory = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            contextFactory = new FakeSqliteHaneContextFactory();
        }

        [TestCleanup]
        public void TestCleanup()
        {
            contextFactory.Dispose();
        }

        [TestMethod]
        public async Task Hashings_EmptyDatabase_ReturnsNoRows()
        {
            // Arrange
            using HaneContext context = await contextFactory.CreateDbContextAsync();

            // Act
            List<HashingData> rows = await context.Hashings.ToListAsync();

            // Assert
            Assert.HasCount(0, rows);
        }

        [TestMethod]
        public async Task Hashings_AddQueryUpdateRemove_PersistsAllColumnsAccurately()
        {
            // Arrange
            byte[] secret = [1, 2, 3, 4, 5, 6];
            HashingData entity = new()
            {
                Name = "alice@example.com",
                Issuer = "Example",
                IssuerFromLabel = "ExampleLabel",
                Algorithm = AlgoName.SHA256,
                TotpLength = 8,
                SecretKeyEncrypted = secret,
            };

            // Act - Create
            using (HaneContext addContext = await contextFactory.CreateDbContextAsync())
            {
                addContext.Hashings.Add(entity);
                await addContext.SaveChangesAsync();
            }

            // Assert - Read
            Assert.IsGreaterThan(0, entity.Id);
            using (HaneContext readContext = await contextFactory.CreateDbContextAsync())
            {
                HashingData loaded = await readContext.Hashings.SingleAsync(h => h.Id == entity.Id);
                Assert.AreEqual("alice@example.com", loaded.Name);
                Assert.AreEqual("Example", loaded.Issuer);
                Assert.AreEqual("ExampleLabel", loaded.IssuerFromLabel);
                Assert.AreEqual(AlgoName.SHA256, loaded.Algorithm);
                Assert.AreEqual(8, loaded.TotpLength);
                Assert.AreSequenceEqual(secret, loaded.SecretKeyEncrypted);

                // Act - Update
                loaded.Issuer = "UpdatedIssuer";
                await readContext.SaveChangesAsync();
            }

            // Assert - Update persisted
            using (HaneContext verifyContext = await contextFactory.CreateDbContextAsync())
            {
                HashingData updated = await verifyContext.Hashings.SingleAsync(h => h.Id == entity.Id);
                Assert.AreEqual("UpdatedIssuer", updated.Issuer);

                // Act - Delete
                verifyContext.Hashings.Remove(updated);
                await verifyContext.SaveChangesAsync();
            }

            using (HaneContext finalContext = await contextFactory.CreateDbContextAsync())
            {
                Assert.HasCount(0, await finalContext.Hashings.ToListAsync());
            }
        }

        [DataTestMethod]
        [DataRow(true, false, false, false)]
        [DataRow(false, true, false, false)]
        [DataRow(false, false, true, false)]
        [DataRow(false, false, false, true)]
        public async Task SaveChangesAsync_NullRequiredColumn_ThrowsDbUpdateException(
            bool nullName,
            bool nullIssuer,
            bool nullIssuerFromLabel,
            bool nullSecret)
        {
            // Arrange
            using HaneContext context = await contextFactory.CreateDbContextAsync();
            HashingData entity = new()
            {
                Name = nullName ? null! : "valid-name",
                Issuer = nullIssuer ? null! : "valid-issuer",
                IssuerFromLabel = nullIssuerFromLabel ? null! : "valid-issuer-from-label",
                SecretKeyEncrypted = nullSecret ? null! : [1, 2, 3],
            };
            context.Hashings.Add(entity);

            // Act & Assert
            await Assert.ThrowsExactlyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
    }
}

