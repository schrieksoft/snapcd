// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SnapCd.Server.Host.Database.Migrations
{
    /// <inheritdoc />
    public partial class NamespaceNameUniqueUnderParent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Namespaces_OrganizationId_StackId_ParentNamespaceId_Name",
                table: "Namespaces");

            migrationBuilder.CreateIndex(
                name: "IX_Namespaces_OrganizationId_ParentNamespaceId_Name",
                table: "Namespaces",
                columns: new[] { "OrganizationId", "ParentNamespaceId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Namespaces_OrganizationId_ParentNamespaceId_Name",
                table: "Namespaces");

            migrationBuilder.CreateIndex(
                name: "IX_Namespaces_OrganizationId_StackId_ParentNamespaceId_Name",
                table: "Namespaces",
                columns: new[] { "OrganizationId", "StackId", "ParentNamespaceId", "Name" },
                unique: true);
        }
    }
}
