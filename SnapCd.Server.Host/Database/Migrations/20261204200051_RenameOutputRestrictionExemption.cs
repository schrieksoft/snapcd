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
    /// The exemption columns take the name of the restriction they belong to. The procedure and
    /// triggers that read them are deployed again under the new names.
    /// </summary>
    public partial class RenameOutputRestrictionExemption : Migration
    {
        private const string SqlResource =
            "SnapCd.Server.Host.Database.Migrations.Sql.20261204200051_RenameOutputRestrictionExemption.sql";

        private const string DownSqlResource =
            "SnapCd.Server.Host.Database.Migrations.Sql.20261204200051_RenameOutputRestrictionExemption.Down.sql";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ModuleResolvedSettings_Namespaces_OutputRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings");

            migrationBuilder.RenameColumn(
                name: "OverrideOnOutputRestrictionExemption",
                table: "Namespaces",
                newName: "OverrideOnOutputSetDownstreamRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "DefaultOutputRestrictionExemption",
                table: "Namespaces",
                newName: "DefaultOutputSetDownstreamRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "OutputRestrictionExemption",
                table: "Modules",
                newName: "OutputSetDownstreamRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "OutputRestrictionExemptionNamespaceId",
                table: "ModuleResolvedSettings",
                newName: "OutputSetDownstreamRestrictionExemptionNamespaceId");

            migrationBuilder.RenameColumn(
                name: "OutputRestrictionExemption",
                table: "ModuleResolvedSettings",
                newName: "OutputSetDownstreamRestrictionExemption");

            migrationBuilder.RenameIndex(
                name: "IX_ModuleResolvedSettings_OutputRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings",
                newName: "IX_ModuleResolvedSettings_OutputSetDownstreamRestrictionExemptionNamespaceId_OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ModuleResolvedSettings_Namespaces_OutputSetDownstreamRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings",
                columns: new[] { "OutputSetDownstreamRestrictionExemptionNamespaceId", "OrganizationId" },
                principalTable: "Namespaces",
                principalColumns: new[] { "Id", "OrganizationId" });

            foreach (var batch in MigrationSql.ReadBatches(SqlResource))
            {
                migrationBuilder.Sql(batch);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ModuleResolvedSettings_Namespaces_OutputSetDownstreamRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings");

            migrationBuilder.RenameColumn(
                name: "OverrideOnOutputSetDownstreamRestrictionExemption",
                table: "Namespaces",
                newName: "OverrideOnOutputRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "DefaultOutputSetDownstreamRestrictionExemption",
                table: "Namespaces",
                newName: "DefaultOutputRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "OutputSetDownstreamRestrictionExemption",
                table: "Modules",
                newName: "OutputRestrictionExemption");

            migrationBuilder.RenameColumn(
                name: "OutputSetDownstreamRestrictionExemptionNamespaceId",
                table: "ModuleResolvedSettings",
                newName: "OutputRestrictionExemptionNamespaceId");

            migrationBuilder.RenameColumn(
                name: "OutputSetDownstreamRestrictionExemption",
                table: "ModuleResolvedSettings",
                newName: "OutputRestrictionExemption");

            migrationBuilder.RenameIndex(
                name: "IX_ModuleResolvedSettings_OutputSetDownstreamRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings",
                newName: "IX_ModuleResolvedSettings_OutputRestrictionExemptionNamespaceId_OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ModuleResolvedSettings_Namespaces_OutputRestrictionExemptionNamespaceId_OrganizationId",
                table: "ModuleResolvedSettings",
                columns: new[] { "OutputRestrictionExemptionNamespaceId", "OrganizationId" },
                principalTable: "Namespaces",
                principalColumns: new[] { "Id", "OrganizationId" });

            foreach (var batch in MigrationSql.ReadBatches(DownSqlResource))
            {
                migrationBuilder.Sql(batch);
            }
        }
    }
}
