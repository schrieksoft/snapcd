// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.Extensions.Options;
using SnapCd.Contracts;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.Secrets;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Repositories.Organizations.Secured.Secrets.Scoped;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A role on a Namespace acts below it. Contributor changes, deletes and moves the Namespaces
/// below the one it is on, and not that one. NestedNamespaceCreator creates Namespaces below and
/// does nothing else.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class NestedNamespaceRoleTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private Namespace _top = null!;
    private Namespace _middle = null!;
    private Namespace _bottom = null!;
    private User _user = null!;

    public async Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _top = await _scenario.AddNamespace("00");
        _middle = await _scenario.AddNamespace("00", _top.Id);
        _bottom = await _scenario.AddNamespace("00", _middle.Id);
        _user = await _scenario.AddUser();
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Theory]
    [InlineData(NamespaceRole.Owner)]
    [InlineData(NamespaceRole.Contributor)]
    [InlineData(NamespaceRole.NestedNamespaceCreator)]
    public async Task These_roles_on_a_namespace_allow_nesting_under_it_and_under_what_is_below_it(NamespaceRole role)
    {
        await _scenario.Grant(_user.Id, _top.Id, role);

        Assert.Null(await Record.ExceptionAsync(() => CreateUnder(_top.Id)));
        Assert.Null(await Record.ExceptionAsync(() => CreateUnder(_bottom.Id)));
    }

    [Theory]
    [InlineData(NamespaceRole.Reader)]
    [InlineData(NamespaceRole.MetadataReader)]
    [InlineData(NamespaceRole.ModuleCreator)]
    [InlineData(NamespaceRole.IdentityAccessManager)]
    [InlineData(NamespaceRole.JobManager)]
    public async Task These_roles_on_a_namespace_do_not_allow_nesting_under_it(NamespaceRole role)
    {
        await _scenario.Grant(_user.Id, _top.Id, role);

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => CreateUnder(_top.Id));
    }

    [Fact]
    public async Task A_role_on_a_namespace_does_not_allow_nesting_under_the_one_above_it()
    {
        await _scenario.Grant(_user.Id, _middle.Id, NamespaceRole.Owner);

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => CreateUnder(_top.Id));
    }

    [Fact]
    public async Task What_was_namespace_creator_on_a_stack_creates_namespaces_anywhere_in_it_and_changes_none()
    {
        var root = fixture.Stacks["00"].Id;
        var inStack = await _scenario.AddNamespace("00", root);
        await _scenario.Grant(_user.Id, root, NamespaceRole.NestedNamespaceCreator);

        Assert.Null(await Record.ExceptionAsync(() => CreateUnder(null)));
        Assert.Null(await Record.ExceptionAsync(() => CreateUnder(inStack.Id)));

        var asUser = _scenario.NamespaceRepositoryFor(_user.Id);
        Assert.False(asUser.CanUpdate(inStack.Id, _scenario.OrganizationId));
        Assert.False(asUser.CanUpdate(root, _scenario.OrganizationId));
    }

    [Fact]
    public async Task A_contributor_changes_deletes_and_moves_what_is_below_and_not_the_namespace_it_is_on()
    {
        await _scenario.Grant(_user.Id, _top.Id, NamespaceRole.Contributor);
        var repository = _scenario.NamespaceRepositoryFor(_user.Id);

        Assert.True(repository.CanUpdate(_middle.Id, _scenario.OrganizationId));
        Assert.True(repository.CanDelete(_bottom.Id, _scenario.OrganizationId));

        Assert.True(repository.CanRead(_top.Id, _scenario.OrganizationId));
        Assert.False(repository.CanUpdate(_top.Id, _scenario.OrganizationId));
        Assert.False(repository.CanDelete(_top.Id, _scenario.OrganizationId));

        var moved = await _scenario.Load(_bottom.Id);
        moved.ParentNamespaceId = _top.Id;
        await repository.Update(moved);

        Assert.Equal([_top.Id], await _scenario.AncestorsOf(_bottom.Id));
    }

    [Fact]
    public async Task A_contributor_on_a_namespace_changes_nothing_above_it()
    {
        await _scenario.Grant(_user.Id, _middle.Id, NamespaceRole.Contributor);
        var repository = _scenario.NamespaceRepositoryFor(_user.Id);

        Assert.False(repository.CanUpdate(_top.Id, _scenario.OrganizationId));
        Assert.False(repository.CanUpdate(_middle.Id, _scenario.OrganizationId));
        Assert.True(repository.CanUpdate(_bottom.Id, _scenario.OrganizationId));
    }

    [Fact]
    public async Task The_namespace_creator_reads_and_changes_nothing_below()
    {
        await _scenario.Grant(_user.Id, _top.Id, NamespaceRole.NestedNamespaceCreator);
        var module = await _scenario.AddModule(_middle.Id);
        var input = await AddInput(_middle.Id);
        var principal = fixture.CreatePrincipalProvider(_user.Id, PrincipalDiscriminator.User, _scenario.OrganizationId);

        var namespaces = _scenario.NamespaceRepositoryFor(_user.Id);
        Assert.False(namespaces.CanRead(_middle.Id, _scenario.OrganizationId));
        Assert.False(namespaces.CanUpdate(_middle.Id, _scenario.OrganizationId));
        Assert.False(namespaces.CanDelete(_middle.Id, _scenario.OrganizationId));

        var inputs = Inputs();
        Assert.False(inputs.CanRead(input.Id, _scenario.OrganizationId));
        Assert.False(inputs.CanCreate(_middle.Id, _scenario.OrganizationId));

        var modules = new ModuleSecuredRepository(
            new ModuleRepository(fixture.CreateDbContext(), principal, fixture.CreateMockBus(), fixture.CreateModuleSettings()),
            principal);
        Assert.False(modules.CanRead(module.Id, _scenario.OrganizationId));
        Assert.False(modules.CanReadMetadata(module.Id, _scenario.OrganizationId));
        Assert.False(modules.CanCreate(_middle.Id, _scenario.OrganizationId));

        var secrets = new NamespaceSecretSecuredRepository(
            new NamespaceSecretRepository(
                fixture.CreateDbContext(), principal, fixture.CreateMockBus(),
                Options.Create(new NamespaceSecretRepositorySettings())),
            principal);
        Assert.False(secrets.CanCreate(_middle.Id, _scenario.OrganizationId));
    }

    private NamespaceInputFromLiteralSecuredRepository<NamespaceParamFromLiteral> Inputs()
    {
        var principal = fixture.CreatePrincipalProvider(_user.Id, PrincipalDiscriminator.User, _scenario.OrganizationId);

        return new NamespaceInputFromLiteralSecuredRepository<NamespaceParamFromLiteral>(
            new NamespaceInputFromLiteralRepository<NamespaceParamFromLiteral>(
                fixture.CreateDbContext(), principal, fixture.CreateMockBus(),
                Options.Create(new NamespaceInputFromLiteralRepositorySettings())),
            principal);
    }

    private async Task<NamespaceParamFromLiteral> AddInput(Guid namespaceId)
    {
        var input = new NamespaceParamFromLiteral
        {
            Id = Guid.NewGuid(),
            Name = $"input_{Guid.NewGuid():N}",
            NamespaceId = namespaceId,
            OrganizationId = _scenario.OrganizationId,
            LiteralValue = "value",
            UsageMode = NamespaceInputUsageMode.UseIfSelected
        };

        await using var db = fixture.CreateDbContext();
        db.NamespaceInputs.Add(input);
        await db.SaveChangesAsync();

        return input;
    }

    private async Task CreateUnder(Guid? parentId)
    {
        var child = new Namespace
        {
            Id = Guid.NewGuid(),
            Name = $"nested_{Guid.NewGuid():N}",
            StackId = fixture.Stacks["00"].Id,
            OrganizationId = _scenario.OrganizationId,
            ParentNamespaceId = parentId
        };

        await _scenario.NamespaceRepositoryFor(_user.Id).Create(child);
        _scenario.Track(child);
    }
}
