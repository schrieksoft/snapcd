// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Entities.Definition.Secrets.Scoped;
using SnapCd.Server.Core.Entities.Definition.Missions;
using SnapCd.Server.Core.Entities.Definition.IntegrationSupplies;
using SnapCd.Server.Core.Entities.Definition.AgentSupplies;
using SnapCd.Server.Core.Entities.Definition.IntegrationEvents;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org;
using SnapCd.Server.Core.Entities.Definition.RunnerSupplies;
using SnapCd.Server.Core.Tests.Infrastructure;
using SnapCd.Server.Host.Database;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// The statements the StacksBecomeRootNamespaces migration runs, against a Stack that has no root
/// yet. Run inside a transaction that is rolled back, so the shared database is left as it was.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class StacksBecomeRootNamespacesTests(Fixture fixture)
{
    private const string SqlResource =
        "SnapCd.Server.Host.Database.Migrations.Sql.20261128174321_StacksBecomeRootNamespaces.sql";

    [Fact]
    public async Task A_stack_gets_a_root_namespace_that_holds_what_the_stack_held()
    {
        await using var db = fixture.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var org = fixture.Organizations["0"].Id;
        var runner = fixture.Runners.Values.First(r => r.OrganizationId == org);
        var user = fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser;

        var stack = new Stack { Id = Guid.NewGuid(), OrganizationId = org, Name = $"unmigrated_{Guid.NewGuid():N}", CreatedDateTime = DateTime.UtcNow };
        var sameName = new Namespace { Id = Guid.NewGuid(), Name = stack.Name, StackId = stack.Id, OrganizationId = org, CreatedDateTime = DateTime.UtcNow };
        var other = new Namespace { Id = Guid.NewGuid(), Name = "other", StackId = stack.Id, OrganizationId = org, CreatedDateTime = DateTime.UtcNow };
        db.Stacks.Add(stack);
        db.Namespaces.AddRange(sameName, other);
        await db.SaveChangesAsync();

        var module = fixture.CreateTestModule($"unmigrated_{Guid.NewGuid():N}", "000", db);
        module.NamespaceId = other.Id;

        var supplies = new object[]
        {
            new RunnerStackSupply { Id = Guid.NewGuid(), OrganizationId = org, RunnerId = runner.Id, StackId = stack.Id },
            new AgentStackSupply { Id = Guid.NewGuid(), OrganizationId = org, AgentId = fixture.Agents["0"].Id, StackId = stack.Id },
            new IntegrationStackSupply { Id = Guid.NewGuid(), OrganizationId = org, IntegrationId = fixture.Integrations["Stack"].Id, StackId = stack.Id }
        };
        db.AddRange(supplies);

        var mission = new StackMission
        {
            Id = Guid.NewGuid(), OrganizationId = org, AgentId = fixture.Agents["0"].Id, StackId = stack.Id, MissionType = MissionType.AutoDiagnose
        };
        var integrationEvent = new StackIntegrationEvent
        {
            Id = Guid.NewGuid(), OrganizationId = org, IntegrationId = fixture.Integrations["Stack"].Id, StackId = stack.Id,
            Trigger = Enum.GetValues<IntegrationTrigger>()[0]
        };
        var secret = new StackSecret { Id = Guid.NewGuid(), OrganizationId = org, StackId = stack.Id, Name = "token" };
        db.AddRange(mission, integrationEvent, secret);

        var roles = new[] { StackRole.Contributor, StackRole.NamespaceCreator, StackRole.Reader }
            .Select(role => new UserStackRoleAssignment { Id = Guid.NewGuid(), OrganizationId = org, StackId = stack.Id, UserId = user.Id, RoleName = role })
            .ToList();
        db.UserStackRoleAssignments.AddRange(roles);
        await db.SaveChangesAsync();

        await RunTheMigrationsStatements(db);

        var root = await db.Namespaces.AsNoTracking().SingleAsync(n => n.Id == stack.Id);
        Assert.Equal(stack.Name, root.Name);
        Assert.Null(root.ParentNamespaceId);
        Assert.Equal(OutputSetDownstreamRestriction.All, root.DefaultOutputSetDownstreamRestriction);
        Assert.Equal(OutputRestrictionExemption.OwnNamespaceAndDescendants, root.DefaultOutputRestrictionExemption);

        foreach (var ns in new[] { sameName, other })
        {
            Assert.Equal(stack.Id, (await db.Namespaces.AsNoTracking().SingleAsync(n => n.Id == ns.Id)).ParentNamespaceId);
            Assert.Equal(1, await db.NamespaceAncestors.CountAsync(a => a.NamespaceId == ns.Id && a.AncestorNamespaceId == stack.Id && a.Depth == 1));
        }

        Assert.Equal(stack.Id, (await db.ModuleResolvedSettings.AsNoTracking().SingleAsync(r => r.ModuleId == module.Id)).OutputRestrictionExemptionNamespaceId);

        var given = await db.UserNamespaceRoleAssignments.AsNoTracking()
            .Where(r => r.NamespaceId == stack.Id && r.UserId == user.Id)
            .Select(r => new { r.Id, r.RoleName })
            .ToListAsync();
        Assert.Equal(
            [NamespaceRole.Contributor, NamespaceRole.Reader, NamespaceRole.NestedNamespaceCreator, NamespaceRole.NestedNamespaceContributor],
            given.Select(r => r.RoleName).Order());
        Assert.Equal(
            roles.Select(r => r.Id).Order(),
            given.Where(r => r.RoleName != NamespaceRole.NestedNamespaceContributor).Select(r => r.Id).Order());

        var runnerSupply = await db.RunnerNamespaceSupplies.AsNoTracking().SingleAsync(x => x.NamespaceId == stack.Id);
        var agentSupply = await db.AgentNamespaceSupplies.AsNoTracking().SingleAsync(x => x.NamespaceId == stack.Id);
        var integrationSupply = await db.IntegrationNamespaceSupplies.AsNoTracking().SingleAsync(x => x.NamespaceId == stack.Id);
        Assert.True(runnerSupply.InheritedByDescendants && agentSupply.InheritedByDescendants && integrationSupply.InheritedByDescendants);
        Assert.Equal(
            new[] { ((RunnerStackSupply)supplies[0]).Id, ((AgentStackSupply)supplies[1]).Id, ((IntegrationStackSupply)supplies[2]).Id },
            new[] { runnerSupply.Id, agentSupply.Id, integrationSupply.Id });

        Assert.Equal(mission.Id, (await db.NamespaceMissions.AsNoTracking().SingleAsync(x => x.NamespaceId == stack.Id)).Id);
        Assert.Equal(integrationEvent.Id, (await db.NamespaceIntegrationEvents.AsNoTracking().SingleAsync(x => x.NamespaceId == stack.Id)).Id);

        Assert.Equal(stack.Id, (await db.NamespaceSecrets.AsNoTracking().SingleAsync(x => x.Id == secret.Id)).NamespaceId);
        Assert.Equal(0, await Count(db, "dbo.Secrets WHERE Discriminator = 'StackSecret'"));

        var rows = await RowsInTheTargetTables(db);
        await RunTheMigrationsStatements(db);
        Assert.Equal(rows, await RowsInTheTargetTables(db));

        await transaction.RollbackAsync();
    }

    /// <summary>As the migration does: the name index is absent while the statements run and created after them.</summary>
    private static async Task RunTheMigrationsStatements(SnapCdDbContext db)
    {
        const string index = "IX_Namespaces_OrganizationId_StackId_ParentNamespaceId_Name";

        await db.Database.ExecuteSqlRawAsync($"DROP INDEX {index} ON dbo.Namespaces");

        foreach (var batch in Batches())
            await db.Database.ExecuteSqlRawAsync(batch);

        await db.Database.ExecuteSqlRawAsync(
            $"CREATE UNIQUE INDEX {index} ON dbo.Namespaces (OrganizationId, StackId, ParentNamespaceId, Name)");
    }

    private static async Task<List<int>> RowsInTheTargetTables(SnapCdDbContext db)
    {
        var counts = new List<int>();
        foreach (var table in new[]
                 {
                     "Namespaces", "NamespaceRoleAssignments", "RunnerNamespaceSupplies", "AgentNamespaceSupplies",
                     "IntegrationNamespaceSupplies", "NamespaceMissions", "NamespaceIntegrationEvents", "Secrets"
                 })
            counts.Add(await Count(db, $"dbo.{table}"));

        return counts;
    }

    private static Task<int> Count(SnapCdDbContext db, string fromAndWhere) =>
        db.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS Value FROM {fromAndWhere}").SingleAsync();

    private static List<string> Batches()
    {
        using var stream = typeof(SelfHostedSnapCdDbContext).Assembly.GetManifestResourceStream(SqlResource)!;
        using var reader = new StreamReader(stream);

        return Regex.Split(reader.ReadToEnd(), @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(batch => !string.IsNullOrWhiteSpace(batch))
            .ToList();
    }
}
