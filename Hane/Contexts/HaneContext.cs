// SPDX-FileCopyrighText: 2026 Tayra Sakurai
// SPDX-License-Identifier: AGPL-3.0-or-later

using Hane.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Hane.Contexts
{
    public partial class HaneContext(DbContextOptions<HaneContext> options) : DbContext(options)
    {
        public DbSet<HashingData> Hashings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HashingData>()
                .Property(hd => hd.Period)
                .HasDefaultValue(30);
        }
    }
}
