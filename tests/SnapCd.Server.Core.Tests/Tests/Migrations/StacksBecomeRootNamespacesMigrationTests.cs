// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.
using DotNet.Testcontainers.Builders;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Entities.Definition.Secrets.Scoped;
using SnapCd.Server.Core.Enums;
using SnapCd.Server.Host.Database;
using Testcontainers.MsSql;

namespace SnapCd.Server.Core.Tests.Tests.Migrations;

/// <summary>
/// The StacksBecomeRootNamespaces migration against a database that already holds Stacks, which the
/// shared fixture's freshly migrated one does not. Its own container, because it has to stop at the
/// migration before and add rows.
/// </summary>
public class StacksBecomeRootNamespacesMigrationTests : IAsyncLifetime
{
    private const string Password = "TestPass123!";
    private const string DatabaseName = "SnapCdMigrationTest";
    private const string Previous = "20261123173556_InputKindFromDiscriminator";
    private const string Target = "20261128174321_StacksBecomeRootNamespaces";
    private const string ScopeFromType = "20261128190019_SecretScopeKindFromDiscriminator";

    private MsSqlContainer _container = null!;
    private string _connectionString = null!;

    public async Task InitializeAsync()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithPassword(Password)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(1433))
            .Build();

        await _container.StartAsync();

        var master = _container.GetConnectionString();

        // The port opens before SQL Server accepts a login.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var connection = new SqlConnection(master);
                await connection.OpenAsync();
                await using var create = new SqlCommand($"CREATE DATABASE [{DatabaseName}];", connection);
                await create.ExecuteNonQueryAsync();
                break;
            }
            catch (SqlException) when (attempt < 30)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        _connectionString = new SqlConnectionStringBuilder(master)
        {
            InitialCatalog = DatabaseName,
            Password = Password
        }.ConnectionString;
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    [Fact]
    public async Task A_stack_holding_a_namespace_of_its_own_name_migrates_and_rolls_back()
    {
        await Migrate(Previous);

        var org = Guid.NewGuid();
        var stack = Guid.NewGuid();
        var sameName = Guid.NewGuid();
        var other = Guid.NewGuid();
        var secret = Guid.NewGuid();
        var role = Guid.NewGuid();
        var runnerSupply = Guid.NewGuid();
        var agentSupply = Guid.NewGuid();
        var integrationSupply = Guid.NewGuid();
        var mission = Guid.NewGuid();
        var integrationEvent = Guid.NewGuid();

        await using (var db = Context())
        {
            db.Organizations.Add(new Organization { Id = org, Name = "org", Status = OrganizationStatus.Active, CreatedDateTime = DateTime.UtcNow });
            await db.SaveChangesAsync();

            // By hand: the model has no Stack, and these migrations do.
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO dbo.Stacks (Id, OrganizationId, Name, CreatedBy, CreatedByPrincipalDiscriminator, CreatedDateTime, " +
                "ModifiedBy, ModifiedByPrincipalDiscriminator, ModifiedDateTime) " +
                "VALUES ({0}, {1}, N'prod', {2}, N'User', SYSUTCDATETIME(), {2}, N'User', SYSUTCDATETIME())",
                stack, org, Guid.Empty);
            await db.Database.ExecuteSqlRawAsync(
                $"ALTER TABLE dbo.Namespaces ADD CONSTRAINT DF_Test_Namespaces_StackId DEFAULT '{stack}' FOR StackId");

            // By hand: at this migration two of the columns the model writes have their earlier names.
            foreach (var (id, name) in new[] { (sameName, "prod"), (other, "network") })
                await db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO dbo.Namespaces (Id, OrganizationId, Name, TriggerBehaviourOnModified, CreatedBy, CreatedByPrincipalDiscriminator, " +
                    "CreatedDateTime, ModifiedBy, ModifiedByPrincipalDiscriminator, ModifiedDateTime) " +
                    "VALUES ({0}, {1}, {2}, N'DoNotTrigger', {3}, N'User', SYSUTCDATETIME(), {3}, N'User', SYSUTCDATETIME())",
                    id, org, name, Guid.Empty);

            // By hand: at this migration the scope is still a column the application writes.
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO dbo.Secrets (Id, OrganizationId, StackId, Name, Discriminator, ScopeKind, NameContainsScope, " +
                "CreatedBy, CreatedByPrincipalDiscriminator, CreatedDateTime, ModifiedBy, ModifiedByPrincipalDiscriminator, ModifiedDateTime) " +
                "VALUES ({0}, {1}, {2}, N'token', N'StackSecret', N'Stack', 1, {3}, N'User', SYSUTCDATETIME(), {3}, N'User', SYSUTCDATETIME())",
                secret, org, stack, Guid.Empty);

            // The rows these point at are not seeded, so nothing checks that they exist.
            foreach (var table in StackTables.Concat(NamespaceTables))
                await db.Database.ExecuteSqlRawAsync($"ALTER TABLE dbo.{table} NOCHECK CONSTRAINT ALL");

            const string audit =
                "CreatedBy, CreatedByPrincipalDiscriminator, CreatedDateTime, ModifiedBy, ModifiedByPrincipalDiscriminator, ModifiedDateTime";
            const string auditValues = "{0}, N'User', SYSUTCDATETIME(), {0}, N'User', SYSUTCDATETIME()";

            await db.Database.ExecuteSqlRawAsync(
                $"INSERT INTO dbo.StackRoleAssignments (Id, OrganizationId, StackId, PrincipalDiscriminator, UserId, RoleName, {audit}) " +
                $"VALUES ({{1}}, {{2}}, {{3}}, N'User', {{4}}, N'NamespaceCreator', {auditValues})",
                Guid.Empty, role, org, stack, Guid.NewGuid());

            foreach (var (table, owner, id) in new[]
                     {
                         ("RunnerStackSupplies", "RunnerId", runnerSupply),
                         ("AgentStackSupplies", "AgentId", agentSupply),
                         ("IntegrationStackSupplies", "IntegrationId", integrationSupply)
                     })
                await db.Database.ExecuteSqlRawAsync(
                    $"INSERT INTO dbo.{table} (Id, OrganizationId, StackId, {owner}, {audit}) VALUES ({{1}}, {{2}}, {{3}}, {{4}}, {auditValues})",
                    Guid.Empty, id, org, stack, Guid.NewGuid());

            await db.Database.ExecuteSqlRawAsync(
                $"INSERT INTO dbo.StackMissions (Id, OrganizationId, StackId, AgentId, MissionType, IsDisabled, {audit}) " +
                $"VALUES ({{1}}, {{2}}, {{3}}, {{4}}, N'AutoDiagnose', 0, {auditValues})",
                Guid.Empty, mission, org, stack, Guid.NewGuid());

            await db.Database.ExecuteSqlRawAsync(
                $"INSERT INTO dbo.StackIntegrationEvents (Id, OrganizationId, StackId, IntegrationId, [Trigger], IsDisabled, {audit}) " +
                $"VALUES ({{1}}, {{2}}, {{3}}, {{4}}, N'JobFailed', 0, {auditValues})",
                Guid.Empty, integrationEvent, org, stack, Guid.NewGuid());
        }

        await Migrate(Target);

        Assert.Equal("NestedNamespaceCreator", await OnRoot<string>("NamespaceRoleAssignments", "RoleName", role, stack));
        Assert.True(await OnRoot<bool>("RunnerNamespaceSupplies", "InheritedByDescendants", runnerSupply, stack));
        Assert.True(await OnRoot<bool>("AgentNamespaceSupplies", "InheritedByDescendants", agentSupply, stack));
        Assert.True(await OnRoot<bool>("IntegrationNamespaceSupplies", "InheritedByDescendants", integrationSupply, stack));
        Assert.Equal("AutoDiagnose", await OnRoot<string>("NamespaceMissions", "MissionType", mission, stack));
        Assert.Equal("JobFailed", await OnRoot<string>("NamespaceIntegrationEvents", "[Trigger]", integrationEvent, stack));

        var before = await RowCounts();
        await RunTheMigrationStatementsAgain();
        Assert.Equal(before, await RowCounts());

        await using (var db = Context())
        {
            // Read by column: the model names two columns this migration does not have yet.
            var root = await db.Namespaces.Where(n => n.Id == stack).Select(n => new { n.Name, n.ParentNamespaceId }).SingleAsync();
            Assert.Equal("prod", root.Name);
            Assert.Null(root.ParentNamespaceId);

            Assert.Equal(stack, await db.Namespaces.Where(n => n.Id == sameName).Select(n => n.ParentNamespaceId).SingleAsync());
            Assert.Equal(stack, await db.Namespaces.Where(n => n.Id == other).Select(n => n.ParentNamespaceId).SingleAsync());
            Assert.Equal(stack, await db.NamespaceSecrets.Where(s => s.Id == secret).Select(s => s.NamespaceId).SingleAsync());
            Assert.Equal(1, await db.NamespaceAncestors.CountAsync(a => a.NamespaceId == other && a.AncestorNamespaceId == stack && a.Depth == 1));

            // Two Namespaces with one name under one parent are still refused.
            var refused = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
                "INSERT INTO dbo.Namespaces (Id, OrganizationId, ParentNamespaceId, Name, TriggerBehaviourOnModified, CreatedBy, " +
                "CreatedByPrincipalDiscriminator, CreatedDateTime, ModifiedBy, ModifiedByPrincipalDiscriminator, ModifiedDateTime) " +
                "VALUES ({0}, {1}, {2}, N'network', N'DoNotTrigger', {3}, N'User', SYSUTCDATETIME(), {3}, N'User', SYSUTCDATETIME())",
                Guid.NewGuid(), org, stack, Guid.Empty));
            Assert.Contains("duplicate", refused.Message, StringComparison.OrdinalIgnoreCase);
        }

        await Migrate(ScopeFromType);
        Assert.Equal("Namespace", await Scope(secret));

        await using (var db = Context())
        {
            // Rolling back refuses a name that only the new index allows, so the Namespace named after its Stack goes first.
            await db.Namespaces.Where(n => n.Id == sameName).ExecuteDeleteAsync();
        }

        await Migrate(Previous);

        await using (var db = Context())
        {
            Assert.False(await db.Namespaces.AnyAsync(n => n.Id == stack));
            Assert.Null(await db.Namespaces.Where(n => n.Id == other).Select(n => n.ParentNamespaceId).SingleAsync());
            Assert.Equal(stack, await db.Database
                .SqlQueryRaw<Guid>("SELECT StackId AS Value FROM dbo.Secrets WHERE Id = {0} AND Discriminator = N'StackSecret'", secret)
                .SingleAsync());
        }

        Assert.Equal("Stack", await Scope(secret));
    }

    private static readonly string[] StackTables =
    [
        "StackRoleAssignments", "RunnerStackSupplies", "AgentStackSupplies", "IntegrationStackSupplies", "StackMissions",
        "StackIntegrationEvents"
    ];

    private static readonly string[] NamespaceTables =
    [
        "NamespaceRoleAssignments", "RunnerNamespaceSupplies", "AgentNamespaceSupplies", "IntegrationNamespaceSupplies",
        "NamespaceMissions", "NamespaceIntegrationEvents"
    ];

    /// <summary>One column of the row that kept the Stack row's id, which must now belong to the root.</summary>
    private async Task<T> OnRoot<T>(string table, string column, Guid id, Guid root)
    {
        await using var db = Context();
        return await db.Database
            .SqlQueryRaw<T>($"SELECT {column} AS Value FROM dbo.{table} WHERE Id = {{0}} AND NamespaceId = {{1}}", id, root)
            .SingleAsync();
    }

    private async Task<List<int>> RowCounts()
    {
        await using var db = Context();
        var counts = new List<int>();

        foreach (var table in NamespaceTables.Concat(["Namespaces", "Secrets"]))
            counts.Add(await db.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM dbo.{table}").SingleAsync());

        return counts;
    }

    private async Task RunTheMigrationStatementsAgain()
    {
        const string resource = "SnapCd.Server.Host.Database.Migrations.Sql.20261128174321_StacksBecomeRootNamespaces.sql";

        await using var stream = typeof(SelfHostedSnapCdDbContext).Assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        var batches = System.Text.RegularExpressions.Regex
            .Split(await reader.ReadToEndAsync(), @"^\s*GO\s*$",
                System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Where(batch => !string.IsNullOrWhiteSpace(batch));

        await using var db = Context();
        foreach (var batch in batches)
            await db.Database.ExecuteSqlRawAsync(batch);
    }

    private async Task<string> Scope(Guid secretId)
    {
        await using var db = Context();
        return await db.Database
            .SqlQueryRaw<string>("SELECT ScopeKind AS Value FROM dbo.Secrets WHERE Id = {0}", secretId)
            .SingleAsync();
    }

    private SelfHostedSnapCdDbContext Context()
    {
        var options = new DbContextOptionsBuilder<SelfHostedSnapCdDbContext>()
            .UseSqlServer(_connectionString, sql => sql.MigrationsAssembly("SnapCd.Server.Host"))
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;

        return new SelfHostedSnapCdDbContext(options);
    }

    private async Task Migrate(string target)
    {
        await using var db = Context();
        await db.Database.GetService<IMigrator>().MigrateAsync(target);
    }
}
