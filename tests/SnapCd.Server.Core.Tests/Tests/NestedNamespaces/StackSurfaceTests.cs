// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>The Stack surface reads and writes root Namespaces, in the shapes it always had.</summary>
[Collection("NewRoleBasedSharedFixture")]
public class StackSurfaceTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private StackService _stacks = null!;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _stacks = StacksFor(fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task A_created_stack_is_a_root_namespace_of_the_same_id_with_a_stacks_boundary()
    {
        var stack = await Create(StackTriggerBehaviour.TriggerAllImmediately);

        var root = await _scenario.Load(stack.Id);
        Assert.Null(root.ParentNamespaceId);
        Assert.Equal(stack.Name, root.Name);
        Assert.Equal(NamespaceTriggerBehaviour.TriggerAllImmediately, root.TriggerBehaviourOnModified);
        Assert.Equal(OutputSetDownstreamRestriction.All, root.DefaultOutputSetDownstreamRestriction);
        Assert.Equal(OutputSetDownstreamRestrictionExemption.OwnNamespaceAndDescendants, root.DefaultOutputSetDownstreamRestrictionExemption);
        Assert.Equal(StackTriggerBehaviour.TriggerAllImmediately, stack.TriggerBehaviourOnModified);
    }

    [Fact]
    public async Task A_stack_is_read_by_id_and_by_name_and_listed()
    {
        var stack = await Create();

        Assert.Equal(stack.Name, (await _stacks.Get(stack.Id, _scenario.OrganizationId)).Name);
        Assert.Equal(stack.Id, (await _stacks.GetByName(stack.Name, _scenario.OrganizationId)).Id);
        Assert.Equal(stack.Id, (await _stacks.GetMetadataByName(stack.Name, _scenario.OrganizationId)).Id);
        Assert.Equal(stack.Name, (await _stacks.GetMetadata(stack.Id, _scenario.OrganizationId)).Name);
        Assert.Contains(await _stacks.List(_scenario.OrganizationId), s => s.Id == stack.Id);
        Assert.Contains(await _stacks.ListMetadata(_scenario.OrganizationId), s => s.Id == stack.Id);
    }

    [Fact]
    public async Task A_namespace_that_is_not_a_root_is_not_a_stack()
    {
        var stack = await Create();
        var child = await _scenario.AddNamespace(stack.Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _stacks.Get(child.Id, _scenario.OrganizationId));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _stacks.GetMetadata(child.Id, _scenario.OrganizationId));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _stacks.GetByName(child.Name, _scenario.OrganizationId));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _stacks.Delete(child.Id, _scenario.OrganizationId));
        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            _stacks.Update(new StackUpdateDto { Id = child.Id, Name = "renamed" }, child.Id, _scenario.OrganizationId));

        Assert.DoesNotContain(await _stacks.List(_scenario.OrganizationId), s => s.Id == child.Id);
        Assert.DoesNotContain(await _stacks.ListMetadata(_scenario.OrganizationId), s => s.Id == child.Id);
    }

    [Fact]
    public async Task Updating_a_stack_changes_its_two_fields_and_leaves_the_rest_of_the_namespace_alone()
    {
        var stack = await Create();
        var name = $"renamed_{Guid.NewGuid():N}";

        var updated = await _stacks.Update(
            new StackUpdateDto { Id = stack.Id, Name = name, TriggerBehaviourOnModified = StackTriggerBehaviour.TriggerAllImmediately },
            stack.Id, _scenario.OrganizationId);

        Assert.Equal(name, updated.Name);

        var root = await _scenario.Load(stack.Id);
        Assert.Equal(name, root.Name);
        Assert.Equal(NamespaceTriggerBehaviour.TriggerAllImmediately, root.TriggerBehaviourOnModified);
        Assert.Equal(OutputSetDownstreamRestriction.All, root.DefaultOutputSetDownstreamRestriction);
    }

    [Fact]
    public async Task A_stack_is_deleted_once_nothing_is_in_it()
    {
        var stack = await Create();
        var child = await _scenario.AddNamespace(stack.Id);

        await Assert.ThrowsAsync<InvalidNamespaceRefereceException>(() => _stacks.Delete(stack.Id, _scenario.OrganizationId));

        await using (var db = fixture.CreateDbContext())
            await db.Namespaces.Where(n => n.Id == child.Id).ExecuteDeleteAsync();

        await _stacks.Delete(stack.Id, _scenario.OrganizationId);

        await Assert.ThrowsAnyAsync<Exception>(() => _stacks.Get(stack.Id, _scenario.OrganizationId));
    }

    [Fact]
    public async Task A_stack_is_not_created_by_someone_with_no_role_on_the_organization()
    {
        var user = await _scenario.AddUser();

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() =>
            StacksFor(user.Id).Create(new StackCreateDto { Name = $"nested_{Guid.NewGuid():N}" }, _scenario.OrganizationId));
    }

    [Fact]
    public async Task A_metadata_reader_of_one_stack_sees_its_name_and_no_more()
    {
        var stack = await Create();
        var sibling = await Create();
        var user = await _scenario.AddUser();
        await _scenario.Grant(user.Id, stack.Id, NamespaceRole.MetadataReader);
        using var asReader = StacksFor(user.Id);

        Assert.Equal(stack.Id, (await asReader.GetMetadataByName(stack.Name, _scenario.OrganizationId)).Id);
        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => asReader.GetByName(stack.Name, _scenario.OrganizationId));

        var listed = (await asReader.ListMetadata(_scenario.OrganizationId)).Select(s => s.Id).ToList();
        Assert.Contains(stack.Id, listed);
        Assert.DoesNotContain(sibling.Id, listed);
    }

    private StackService StacksFor(Guid userId) => new(_scenario.NamespaceRepositoryFor(userId));

    private async Task<StackReadDto> Create(StackTriggerBehaviour? behaviour = null)
    {
        var stack = await _stacks.Create(
            new StackCreateDto { Name = $"nested_{Guid.NewGuid():N}", TriggerBehaviourOnModified = behaviour }, _scenario.OrganizationId);
        _scenario.TrackId(stack.Id);
        return stack;
    }
}
