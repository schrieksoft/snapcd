// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SnapCd.Server.Host.Database.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Drops the Stack tables and the Stack id of a Namespace and of a Secret. The roles, supplies,
    /// missions, events and Secrets they held have been on the top-level Namespaces since
    /// StacksBecomeRootNamespaces. The rollback restores the Stack rows and ids, not those copies.
    /// </summary>
    public partial class DropStacks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A favourite or colour stored against a Stack is one on the top-level Namespace of that id.
            foreach (var table in new[] { "UserFavorites", "UserColors" })
            {
                migrationBuilder.Sql($@"
                    DELETE s FROM {table} s
                    WHERE s.TargetType = 'Stack'
                      AND EXISTS (SELECT 1 FROM {table} n
                                  WHERE n.TargetType = 'Namespace' AND n.TargetId = s.TargetId
                                    AND n.UserId = s.UserId AND n.OrganizationId = s.OrganizationId);

                    UPDATE {table} SET TargetType = 'Namespace' WHERE TargetType = 'Stack';");
            }

            migrationBuilder.DropForeignKey(
                name: "FK_Namespaces_Stacks_StackId_OrganizationId",
                table: "Namespaces");

            migrationBuilder.DropForeignKey(
                name: "FK_Secrets_Stacks_StackId_OrganizationId",
                table: "Secrets");

            migrationBuilder.DropTable(
                name: "AgentStackSupplies");

            migrationBuilder.DropTable(
                name: "IntegrationStackSupplies");

            migrationBuilder.DropTable(
                name: "RunnerStackSupplies");

            migrationBuilder.DropTable(
                name: "StackIntegrationEvents");

            migrationBuilder.DropTable(
                name: "StackMissions");

            migrationBuilder.DropTable(
                name: "StackRoleAssignments");

            migrationBuilder.DropTable(
                name: "Stacks");

            migrationBuilder.DropIndex(
                name: "IX_Secrets_Name_StackId",
                table: "Secrets");

            migrationBuilder.DropIndex(
                name: "IX_Secrets_StackId",
                table: "Secrets");

            migrationBuilder.DropIndex(
                name: "IX_Secrets_StackId_OrganizationId",
                table: "Secrets");

            migrationBuilder.DropIndex(
                name: "IX_Namespaces_StackId",
                table: "Namespaces");

            migrationBuilder.DropIndex(
                name: "IX_Namespaces_StackId_Id",
                table: "Namespaces");

            migrationBuilder.DropIndex(
                name: "IX_Namespaces_StackId_OrganizationId",
                table: "Namespaces");

            migrationBuilder.DropColumn(
                name: "StackId",
                table: "Secrets");

            migrationBuilder.DropColumn(
                name: "StackId",
                table: "Namespaces");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StackId",
                table: "Secrets",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StackId",
                table: "Namespaces",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Stacks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TriggerBehaviourOnModified = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stacks", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_Stacks_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AgentStackSupplies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentStackSupplies", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_AgentStackSupplies_Agents_AgentId_OrganizationId",
                        columns: x => new { x.AgentId, x.OrganizationId },
                        principalTable: "Agents",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AgentStackSupplies_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgentStackSupplies_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IntegrationStackSupplies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegrationStackSupplies", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_IntegrationStackSupplies_Integrations_IntegrationId_OrganizationId",
                        columns: x => new { x.IntegrationId, x.OrganizationId },
                        principalTable: "Integrations",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IntegrationStackSupplies_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegrationStackSupplies_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RunnerStackSupplies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunnerStackSupplies", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_RunnerStackSupplies_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RunnerStackSupplies_Runners_RunnerId_OrganizationId",
                        columns: x => new { x.RunnerId, x.OrganizationId },
                        principalTable: "Runners",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RunnerStackSupplies_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StackIntegrationEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntegrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Filter = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsDisabled = table.Column<bool>(type: "bit", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Template = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    Trigger = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StackIntegrationEvents", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_StackIntegrationEvents_Integrations_IntegrationId_OrganizationId",
                        columns: x => new { x.IntegrationId, x.OrganizationId },
                        principalTable: "Integrations",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StackIntegrationEvents_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StackIntegrationEvents_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StackMissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDisabled = table.Column<bool>(type: "bit", nullable: false),
                    MissionType = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SidecarName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StackMissions", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_StackMissions_Agents_AgentId_OrganizationId",
                        columns: x => new { x.AgentId, x.OrganizationId },
                        principalTable: "Agents",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StackMissions_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StackMissions_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StackRoleAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StackId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModifiedByAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModifiedByPrincipalDiscriminator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PrincipalDiscriminator = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PrincipalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, computedColumnSql: "CASE WHEN [PrincipalDiscriminator] = 'User' THEN [UserId] WHEN [PrincipalDiscriminator] = 'ServicePrincipal' THEN [ServicePrincipalId] WHEN [PrincipalDiscriminator] = 'Group' THEN [GroupId] END", stored: true),
                    RoleName = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ServicePrincipalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StackRoleAssignments", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_StackRoleAssignments_Groups_GroupId_OrganizationId",
                        columns: x => new { x.GroupId, x.OrganizationId },
                        principalTable: "Groups",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StackRoleAssignments_OrganizationUsers_UserId_OrganizationId",
                        columns: x => new { x.UserId, x.OrganizationId },
                        principalTable: "OrganizationUsers",
                        principalColumns: new[] { "UserId", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StackRoleAssignments_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StackRoleAssignments_ServicePrincipals_ServicePrincipalId_OrganizationId",
                        columns: x => new { x.ServicePrincipalId, x.OrganizationId },
                        principalTable: "ServicePrincipals",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StackRoleAssignments_Stacks_StackId_OrganizationId",
                        columns: x => new { x.StackId, x.OrganizationId },
                        principalTable: "Stacks",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Secrets_Name_StackId",
                table: "Secrets",
                columns: new[] { "Name", "StackId" },
                unique: true,
                filter: "[StackId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Secrets_StackId",
                table: "Secrets",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_Secrets_StackId_OrganizationId",
                table: "Secrets",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_Namespaces_StackId",
                table: "Namespaces",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_Namespaces_StackId_Id",
                table: "Namespaces",
                columns: new[] { "StackId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Namespaces_StackId_OrganizationId",
                table: "Namespaces",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_AgentId",
                table: "AgentStackSupplies",
                column: "AgentId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_AgentId_OrganizationId",
                table: "AgentStackSupplies",
                columns: new[] { "AgentId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_Id",
                table: "AgentStackSupplies",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_OrganizationId",
                table: "AgentStackSupplies",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_StackId",
                table: "AgentStackSupplies",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_StackId_AgentId_OrganizationId",
                table: "AgentStackSupplies",
                columns: new[] { "StackId", "AgentId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgentStackSupplies_StackId_OrganizationId",
                table: "AgentStackSupplies",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_Id",
                table: "IntegrationStackSupplies",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_IntegrationId",
                table: "IntegrationStackSupplies",
                column: "IntegrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_IntegrationId_OrganizationId",
                table: "IntegrationStackSupplies",
                columns: new[] { "IntegrationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_OrganizationId",
                table: "IntegrationStackSupplies",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_StackId",
                table: "IntegrationStackSupplies",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_StackId_IntegrationId_OrganizationId",
                table: "IntegrationStackSupplies",
                columns: new[] { "StackId", "IntegrationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegrationStackSupplies_StackId_OrganizationId",
                table: "IntegrationStackSupplies",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_Id",
                table: "RunnerStackSupplies",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_OrganizationId",
                table: "RunnerStackSupplies",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_RunnerId",
                table: "RunnerStackSupplies",
                column: "RunnerId");

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_RunnerId_OrganizationId",
                table: "RunnerStackSupplies",
                columns: new[] { "RunnerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_StackId",
                table: "RunnerStackSupplies",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_StackId_OrganizationId",
                table: "RunnerStackSupplies",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_RunnerStackSupplies_StackId_RunnerId_OrganizationId",
                table: "RunnerStackSupplies",
                columns: new[] { "StackId", "RunnerId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_Id",
                table: "StackIntegrationEvents",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_IntegrationId",
                table: "StackIntegrationEvents",
                column: "IntegrationId");

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_IntegrationId_OrganizationId",
                table: "StackIntegrationEvents",
                columns: new[] { "IntegrationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_OrganizationId",
                table: "StackIntegrationEvents",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_StackId",
                table: "StackIntegrationEvents",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_StackId_IntegrationId_OrganizationId_Trigger",
                table: "StackIntegrationEvents",
                columns: new[] { "StackId", "IntegrationId", "OrganizationId", "Trigger" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackIntegrationEvents_StackId_OrganizationId",
                table: "StackIntegrationEvents",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_AgentId",
                table: "StackMissions",
                column: "AgentId");

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_AgentId_OrganizationId",
                table: "StackMissions",
                columns: new[] { "AgentId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_Id",
                table: "StackMissions",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_OrganizationId",
                table: "StackMissions",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_StackId",
                table: "StackMissions",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_StackId_AgentId_OrganizationId_MissionType",
                table: "StackMissions",
                columns: new[] { "StackId", "AgentId", "OrganizationId", "MissionType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackMissions_StackId_OrganizationId",
                table: "StackMissions",
                columns: new[] { "StackId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssign_Group_PrincipalFirst",
                table: "StackRoleAssignments",
                columns: new[] { "PrincipalId", "StackId", "OrganizationId", "RoleName" },
                filter: "[PrincipalDiscriminator] = 'Group'");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssign_UserSP_StackFirst",
                table: "StackRoleAssignments",
                columns: new[] { "StackId", "OrganizationId", "PrincipalId", "RoleName" },
                filter: "[PrincipalDiscriminator] IN ('User', 'ServicePrincipal')");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_GroupId",
                table: "StackRoleAssignments",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_GroupId_OrganizationId",
                table: "StackRoleAssignments",
                columns: new[] { "GroupId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_GroupId_StackId_OrganizationId_RoleName",
                table: "StackRoleAssignments",
                columns: new[] { "GroupId", "StackId", "OrganizationId", "RoleName" },
                unique: true,
                filter: "[GroupId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_Id",
                table: "StackRoleAssignments",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_OrganizationId",
                table: "StackRoleAssignments",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_PrincipalId",
                table: "StackRoleAssignments",
                column: "PrincipalId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_ServicePrincipalId",
                table: "StackRoleAssignments",
                column: "ServicePrincipalId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_ServicePrincipalId_OrganizationId",
                table: "StackRoleAssignments",
                columns: new[] { "ServicePrincipalId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_ServicePrincipalId_StackId_OrganizationId_RoleName",
                table: "StackRoleAssignments",
                columns: new[] { "ServicePrincipalId", "StackId", "OrganizationId", "RoleName" },
                unique: true,
                filter: "[ServicePrincipalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_StackId",
                table: "StackRoleAssignments",
                column: "StackId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_UserId",
                table: "StackRoleAssignments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_UserId_OrganizationId",
                table: "StackRoleAssignments",
                columns: new[] { "UserId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_StackRoleAssignments_UserId_StackId_OrganizationId_RoleName",
                table: "StackRoleAssignments",
                columns: new[] { "UserId", "StackId", "OrganizationId", "RoleName" },
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Stack_CreatedDateTime",
                table: "Stacks",
                column: "CreatedDateTime");

            migrationBuilder.CreateIndex(
                name: "IX_Stacks_Id",
                table: "Stacks",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stacks_OrganizationId_Name",
                table: "Stacks",
                columns: new[] { "OrganizationId", "Name" },
                unique: true);

            // Each top-level Namespace gets back a Stack row of its own id, and every Namespace the id of its top.
            migrationBuilder.Sql(@"
                INSERT INTO Stacks (Id, OrganizationId, Name, TriggerBehaviourOnModified,
                    CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
                    ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
                SELECT n.Id, n.OrganizationId, n.Name, n.TriggerBehaviourOnModified,
                    n.CreatedBy, n.CreatedByAgentId, n.CreatedByPrincipalDiscriminator, n.CreatedDateTime,
                    n.ModifiedBy, n.ModifiedByAgentId, n.ModifiedByPrincipalDiscriminator, n.ModifiedDateTime
                FROM Namespaces n
                WHERE n.ParentNamespaceId IS NULL;

                UPDATE n SET n.StackId = r.Id
                FROM Namespaces n
                INNER JOIN NamespaceAncestors a ON a.NamespaceId = n.Id
                INNER JOIN Namespaces r ON r.Id = a.AncestorNamespaceId AND r.ParentNamespaceId IS NULL;");

            migrationBuilder.AddForeignKey(
                name: "FK_Namespaces_Stacks_StackId_OrganizationId",
                table: "Namespaces",
                columns: new[] { "StackId", "OrganizationId" },
                principalTable: "Stacks",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Secrets_Stacks_StackId_OrganizationId",
                table: "Secrets",
                columns: new[] { "StackId", "OrganizationId" },
                principalTable: "Stacks",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
