// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Contexts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Mallow.Test.Fakes.Contexts
{
    public sealed class FakeSqliteHaneContextFactory : IDbContextFactory<HaneContext>, IDisposable
    {
        private readonly SqliteConnection connection;
        private readonly DbContextOptions<HaneContext> options;

        public FakeSqliteHaneContextFactory()
        {
            connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            options = new DbContextOptionsBuilder<HaneContext>()
                .UseSqlite(connection)
                .Options;

            using HaneContext context = new(options);
            context.Database.EnsureCreated();
        }

        public HaneContext CreateDbContext()
        {
            return new HaneContext(options);
        }

        public Task<HaneContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CreateDbContext());
        }

        public void Dispose()
        {
            connection.Dispose();
        }
    }
}

