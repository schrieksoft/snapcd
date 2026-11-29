// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore.Migrations;
using SnapCd.Server.Host.Database.Migrations.Sql;

#nullable disable

namespace SnapCd.Server.Host.Database.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// The dependency closure holds Module ids only and is locked per Module, and the derived
    /// metadata reader roles follow the Namespaces above a supply.
    /// </summary>
    public partial class DependencyClosureByModule : Migration
    {
        private const string Prefix = "SnapCd.Server.Host.Database.Migrations.Sql.20261129171035_";

        private static readonly string[] UpSql = ["DependencyClosureByModule.sql", "DerivedRolesByNamespace.sql"];

        private static readonly string[] DownSql = ["DerivedRolesByNamespace.Down.sql", "DependencyClosureByModule.Down.sql"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var resource in UpSql)
            {
                foreach (var batch in MigrationSql.ReadBatches(Prefix + resource))
                {
                    migrationBuilder.Sql(batch);
                }
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var resource in DownSql)
            {
                foreach (var batch in MigrationSql.ReadBatches(Prefix + resource))
                {
                    migrationBuilder.Sql(batch);
                }
            }
        }
    }
}
