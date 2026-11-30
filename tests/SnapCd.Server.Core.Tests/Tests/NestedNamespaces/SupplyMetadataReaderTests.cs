// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org;
using SnapCd.Server.Core.Entities.Definition.RunnerSupplies;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A Runner supplied to a Namespace can be named by whoever holds a role on that Namespace or on
/// one above it, and by whoever holds a role on one below it when the supply is inherited.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class SupplyMetadataReaderTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private Namespace _top = null!;
    private Namespace _middle = null!;
    private Namespace _bottom = null!;
    private User _user = null!;
    private Runner _runner = null!;

    public async Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _top = await _scenario.AddNamespace();
        _middle = await _scenario.AddNamespace(_top.Id);
        _bottom = await _scenario.AddNamespace(_middle.Id);
        _user = await _scenario.AddUser();
        _runner = await _scenario.AddRunner();
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task A_role_above_the_namespace_supplied_names_the_runner()
    {
        await _scenario.Grant(_user.Id, _top.Id, NamespaceRole.Reader);
        await Supply(_bottom.Id, inherited: false);

        Assert.True(await NamesTheRunner());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task A_role_below_the_namespace_supplied_names_the_runner_only_when_the_supply_is_inherited(bool inherited, bool names)
    {
        await _scenario.Grant(_user.Id, _bottom.Id, NamespaceRole.Reader);
        await Supply(_top.Id, inherited);

        Assert.Equal(names, await NamesTheRunner());
    }

    [Fact]
    public async Task Turning_inheritance_off_takes_the_name_from_the_roles_below()
    {
        await _scenario.Grant(_user.Id, _bottom.Id, NamespaceRole.Reader);
        var supplyId = await Supply(_top.Id, inherited: true);

        await using (var db = fixture.CreateDbContext())
        {
            await db.RunnerNamespaceSupplies.Where(s => s.Id == supplyId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.InheritedByDescendants, false));
        }

        Assert.False(await NamesTheRunner());
    }

    [Fact]
    public async Task Moving_a_namespace_out_from_under_the_supply_takes_the_name_away()
    {
        var elsewhere = await _scenario.AddNamespace();
        await _scenario.Grant(_user.Id, _bottom.Id, NamespaceRole.Reader);
        await Supply(_top.Id, inherited: true);
        Assert.True(await NamesTheRunner());

        var moved = await _scenario.Load(_bottom.Id);
        moved.ParentNamespaceId = elsewhere.Id;
        await _scenario.NamespaceRepositoryFor(_scenario.Owner().GetUserId()).Update(moved);

        Assert.False(await NamesTheRunner());
    }

    [Fact]
    public async Task A_role_on_a_namespace_beside_the_one_supplied_does_not_name_the_runner()
    {
        var beside = await _scenario.AddNamespace(_top.Id);
        await _scenario.Grant(_user.Id, beside.Id, NamespaceRole.Reader);
        await Supply(_middle.Id, inherited: true);

        Assert.False(await NamesTheRunner());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task A_role_on_a_module_below_the_namespace_supplied_names_the_runner_only_when_the_supply_is_inherited(bool inherited, bool names)
    {
        var module = await _scenario.AddModule(_bottom.Id);
        await GrantOnModule(module.Id);
        await Supply(_top.Id, inherited);

        Assert.Equal(names, await NamesTheRunner());
    }

    [Fact]
    public async Task A_role_on_a_module_in_the_namespace_supplied_names_the_runner()
    {
        var module = await _scenario.AddModule(_top.Id);
        await Supply(_top.Id, inherited: false);
        await GrantOnModule(module.Id);

        Assert.True(await NamesTheRunner());
    }

    [Fact]
    public async Task Moving_a_module_reconciles_who_names_the_runner()
    {
        var elsewhere = await _scenario.AddNamespace();
        var module = await _scenario.AddModule(elsewhere.Id);
        await GrantOnModule(module.Id);
        await Supply(_top.Id, inherited: false);
        Assert.False(await NamesTheRunner());

        await MoveModule(module.Id, _top.Id);
        Assert.True(await NamesTheRunner());

        await MoveModule(module.Id, elsewhere.Id);
        Assert.False(await NamesTheRunner());
    }

    [Fact]
    public async Task Moving_a_module_supplied_a_runner_gives_the_name_to_the_roles_above_its_new_namespace()
    {
        var elsewhere = await _scenario.AddNamespace();
        var module = await _scenario.AddModule(elsewhere.Id);
        await _scenario.Grant(_user.Id, _top.Id, NamespaceRole.Reader);

        await using (var db = fixture.CreateDbContext())
        {
            db.Add(new RunnerModuleSupply
            {
                Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, RunnerId = _runner.Id, ModuleId = module.Id
            });
            await db.SaveChangesAsync();
        }

        Assert.False(await NamesTheRunner());

        await MoveModule(module.Id, _bottom.Id);
        Assert.True(await NamesTheRunner());

        await MoveModule(module.Id, elsewhere.Id);
        Assert.False(await NamesTheRunner());
    }

    private async Task GrantOnModule(Guid moduleId)
    {
        await using var db = fixture.CreateDbContext();
        db.UserModuleRoleAssignments.Add(new UserModuleRoleAssignment
        {
            Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = moduleId, UserId = _user.Id, RoleName = ModuleRole.Reader
        });
        await db.SaveChangesAsync();
    }

    private async Task MoveModule(Guid moduleId, Guid namespaceId)
    {
        await using var db = fixture.CreateDbContext();
        await db.Modules.Where(m => m.Id == moduleId)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.NamespaceId, namespaceId));
    }

    [Theory]
    [InlineData(OrganizationRole.StackReader)]
    [InlineData(OrganizationRole.NamespaceReader)]
    [InlineData(OrganizationRole.StackContributor)]
    [InlineData(OrganizationRole.NamespaceContributor)]
    public async Task A_role_that_reads_every_namespace_names_the_runner_under_either_of_its_names(OrganizationRole role)
    {
        await using (var db = fixture.CreateDbContext())
        {
            db.UserOrganizationRoleAssignments.Add(new UserOrganizationRoleAssignment
            {
                Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, UserId = _user.Id, RoleName = role
            });
            await db.SaveChangesAsync();
        }

        try
        {
            await Supply(_bottom.Id, inherited: false);

            Assert.True(await NamesTheRunner());
        }
        finally
        {
            await using var db = fixture.CreateDbContext();
            await db.UserOrganizationRoleAssignments.Where(r => r.UserId == _user.Id).ExecuteDeleteAsync();
        }
    }

    private async Task<Guid> Supply(Guid namespaceId, bool inherited)
    {
        var supply = new RunnerNamespaceSupply
        {
            Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId,
            RunnerId = _runner.Id, NamespaceId = namespaceId, InheritedByDescendants = inherited
        };

        await using var db = fixture.CreateDbContext();
        db.Add(supply);
        await db.SaveChangesAsync();

        return supply.Id;
    }

    private async Task<bool> NamesTheRunner()
    {
        await using var db = fixture.CreateDbContext();

        return await db.DerivedRunnerRoleAssignments
            .AnyAsync(d => d.RunnerId == _runner.Id && d.PrincipalId == _user.Id);
    }
}
