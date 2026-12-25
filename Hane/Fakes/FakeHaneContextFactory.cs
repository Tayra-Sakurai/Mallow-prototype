// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.Collections.Generic;
using System.Text;

namespace Mallow.Fakes
{
    public class FakeHaneContextFactory : IDesignTimeDbContextFactory<HaneContext>
    {
        public HaneContext CreateDbContext(string[] args)
        {
            DbContextOptionsBuilder<HaneContext> optionsBuilder = new();
            optionsBuilder.UseSqlite("Data Source=Hane.sqlite3");

            return new(optionsBuilder.Options);
        }
    }
}
