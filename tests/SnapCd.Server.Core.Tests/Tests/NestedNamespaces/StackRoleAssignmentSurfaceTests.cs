// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SnapCd.Contracts;
using SnapCd.Contracts.Dto.RoleAssignments.Base;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.RoleAssignments;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.RoleAssignments.Base;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RoleAssignments;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RoleAssignments.Base;
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Services.Secured.Crud.RoleAssignment;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A role on a Stack is a role on the root Namespace of that id. Contributor is two rows there,
/// and the Stack surface shows them as one.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class StackRoleAssignmentSurfaceTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private StackRoleAssignmentService _roles = null!;
    private Guid _org;
    private StackReadDto _stack = null!;
    private Namespace _child = null!;
    private User _user = null!;

    public async Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _org = _scenario.OrganizationId;

        using var stacks = new StackService(_scenario.NamespaceRepositoryFor(
            fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id));
        _stack = await stacks.Create(new StackCreateDto { Name = $"nested_{Guid.NewGuid():N}" }, _org);
        _scenario.TrackId(_stack.Id);
        _child = await _scenario.AddNamespace("00", _stack.Id);
        _user = await _scenario.AddUser();

        var owner = _scenario.Owner();
        var bus = fixture.CreateMockBus();
        _roles = new StackRoleAssignmentService(
            new NamespaceRoleAssignmentSecuredRepository(
                new NamespaceRoleAssignmentRepository(fixture.CreateDbContext(), owner, bus, Options.Create(new NamespaceRoleAssignmentRepositorySettings())), owner),
            new UserNamespaceRoleAssignmentSecuredRepository(
                new UserNamespaceRoleAssignmentRepository(fixture.CreateDbContext(), owner, bus, Options.Create(new UserNamespaceRoleAssignmentRepositorySettings())), owner),
            new ServicePrincipalNamespaceRoleAssignmentSecuredRepository(
                new ServicePrincipalNamespaceRoleAssignmentRepository(fixture.CreateDbContext(), owner, bus, Options.Create(new ServicePrincipalNamespaceRoleAssignmentRepositorySettings())), owner),
            new GroupNamespaceRoleAssignmentSecuredRepository(
                new GroupNamespaceRoleAssignmentRepository(fixture.CreateDbContext(), owner, bus, Options.Create(new GroupNamespaceRoleAssignmentRepositorySettings())), owner));
    }

    public async Task DisposeAsync()
    {
        _roles.Dispose();
        await _scenario.DisposeAsync();
    }

    [Fact]
    public async Task Contributor_on_a_stack_is_two_roles_on_its_root_and_reads_back_as_one()
    {
        var created = await Assign(StackRole.Contributor);

        var held = await RolesHeld();
        Assert.Equal([NamespaceRole.Contributor, NamespaceRole.NestedNamespaceContributor], held.Select(r => r.RoleName).Order());
        Assert.Equal(created.Id, held.Single(r => r.RoleName == NamespaceRole.Contributor).Id);

        Assert.Equal(StackRole.Contributor, (await _roles.Get(created.Id, _org)).RoleName);
        Assert.Single(await _roles.List(_org), r => r.StackId == _stack.Id && r.PrincipalId == _user.Id);

        var asUser = _scenario.NamespaceRepositoryFor(_user.Id);
        Assert.True(asUser.CanUpdate(_child.Id, _org));
        Assert.False(asUser.CanUpdate(_stack.Id, _org));
    }

    [Theory]
    [InlineData(StackRole.Owner, NamespaceRole.Owner)]
    [InlineData(StackRole.Reader, NamespaceRole.Reader)]
    [InlineData(StackRole.MetadataReader, NamespaceRole.MetadataReader)]
    [InlineData(StackRole.NamespaceCreator, NamespaceRole.NestedNamespaceCreator)]
    [InlineData(StackRole.IdentityAccessManager, NamespaceRole.IdentityAccessManager)]
    [InlineData(StackRole.JobManager, NamespaceRole.JobManager)]
    public async Task Every_other_stack_role_is_one_role_on_the_root(StackRole stackRole, NamespaceRole namespaceRole)
    {
        var created = await Assign(stackRole);

        var held = Assert.Single(await RolesHeld());
        Assert.Equal(namespaceRole, held.RoleName);
        Assert.Equal(created.Id, held.Id);
        Assert.Equal(stackRole, (await _roles.Get(created.Id, _org)).RoleName);
    }

    [Fact]
    public async Task Changing_a_role_to_and_from_contributor_adds_and_removes_the_nested_role()
    {
        var created = await Assign(StackRole.Reader);

        await _roles.Update(Changed(created, StackRole.Contributor), created.Id, _org);
        Assert.Equal(2, (await RolesHeld()).Count);

        var updated = await _roles.Update(Changed(created, StackRole.Reader), created.Id, _org);
        Assert.Equal(StackRole.Reader, updated.RoleName);
        Assert.Equal(NamespaceRole.Reader, Assert.Single(await RolesHeld()).RoleName);
    }

    [Fact]
    public async Task Deleting_contributor_removes_both_roles()
    {
        var created = await Assign(StackRole.Contributor);

        await _roles.Delete(created.Id, _org);

        Assert.Empty(await RolesHeld());
    }

    [Fact]
    public async Task Contributor_on_a_root_without_the_nested_role_is_not_a_stack_role()
    {
        await _scenario.Grant(_user.Id, _stack.Id, NamespaceRole.Contributor);
        var plain = Assert.Single(await RolesHeld());

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _roles.Get(plain.Id, _org));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _roles.Delete(plain.Id, _org));
        Assert.DoesNotContain(await _roles.List(_org), r => r.Id == plain.Id);
    }

    [Fact]
    public async Task A_role_on_a_namespace_that_is_not_a_root_is_not_a_stack_role()
    {
        await _scenario.Grant(_user.Id, _child.Id, NamespaceRole.Reader);

        await using var db = fixture.CreateDbContext();
        var onChild = await db.UserNamespaceRoleAssignments.SingleAsync(r => r.UserId == _user.Id && r.NamespaceId == _child.Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _roles.Get(onChild.Id, _org));
        Assert.DoesNotContain(await _roles.List(_org), r => r.Id == onChild.Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _roles.Create(new StackRoleAssignmentDto
        {
            StackId = _child.Id, PrincipalId = _user.Id, PrincipalDiscriminator = RoleAssignmentPrincipalDiscriminator.User, RoleName = StackRole.Reader
        }, _org));
    }

    private Task<StackRoleAssignmentDto> Assign(StackRole role) => _roles.Create(new StackRoleAssignmentDto
    {
        StackId = _stack.Id, PrincipalId = _user.Id, PrincipalDiscriminator = RoleAssignmentPrincipalDiscriminator.User, RoleName = role
    }, _org);

    private StackRoleAssignmentUpdateDto Changed(StackRoleAssignmentDto from, StackRole role) => new()
    {
        Id = from.Id, StackId = from.StackId, PrincipalId = from.PrincipalId, PrincipalDiscriminator = from.PrincipalDiscriminator, RoleName = role
    };

    private async Task<List<(Guid Id, NamespaceRole RoleName)>> RolesHeld()
    {
        await using var db = fixture.CreateDbContext();
        return (await db.UserNamespaceRoleAssignments
                .Where(r => r.UserId == _user.Id && r.NamespaceId == _stack.Id)
                .Select(r => new { r.Id, r.RoleName })
                .ToListAsync())
            .Select(r => (r.Id, r.RoleName))
            .ToList();
    }
}
