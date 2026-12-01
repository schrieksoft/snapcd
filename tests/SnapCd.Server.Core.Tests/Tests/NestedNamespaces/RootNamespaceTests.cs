// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Tests.Infrastructure;
using SnapCd.Server.Core.Views;
using SnapCd.Server.Core.Mappers;
using SnapCd.Contracts.Dto.Namespaces;
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A Namespace with nothing above it is at the top of its own tree, and every Namespace below
/// it has it as its top. A caller that names only a Stack means the top-level Namespace of that id.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class RootNamespaceTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private NamespaceSecuredRepository _asOwner = null!;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _asOwner = _scenario.NamespaceRepositoryFor(fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task A_namespace_created_with_nothing_above_it_is_its_own_top()
    {
        var root = await CreateRoot();

        Assert.Null(root.ParentNamespaceId);
        Assert.Equal(root.Id, await TopOf(root.Id));
    }

    [Fact]
    public async Task A_root_is_not_created_by_someone_with_no_role_on_the_organization()
    {
        var user = await _scenario.AddUser();

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => _scenario.NamespaceRepositoryFor(user.Id).Create(New()));
    }

    [Fact]
    public async Task A_namespace_under_a_root_has_that_root_as_its_top()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));

        Assert.Equal(root.Id, await TopOf(child.Id));
        Assert.Equal(root.Id, await TopOf(grandchild.Id));
    }

    [Fact]
    public async Task A_namespace_created_by_naming_only_the_stack_goes_under_the_root_of_that_id()
    {
        var root = await CreateRoot();

        var entity = NamespaceMapper.ToEntity(
            new NamespaceCreateDto { Name = $"nested_{Guid.NewGuid():N}", StackId = root.Id }, _scenario.OrganizationId);
        var child = await Create(entity);

        Assert.Equal(root.Id, child.ParentNamespaceId);
        Assert.Equal([root.Id], await _scenario.AncestorsOf(child.Id));
    }

    [Fact]
    public async Task An_update_that_names_only_the_stack_leaves_the_namespace_where_it_is()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));

        var stored = await _scenario.Load(grandchild.Id);
        NamespaceMapper.UpdateEntity(stored, new NamespaceUpdateDto { Name = stored.Name, StackId = root.Id });
        await _asOwner.Update(stored);

        Assert.Equal(child.Id, (await _scenario.Load(grandchild.Id)).ParentNamespaceId);
    }

    [Fact]
    public async Task A_root_moved_under_another_takes_what_is_below_it_along()
    {
        var destination = await CreateRoot();
        var moving = await CreateRoot();
        var below = await Create(New(parentId: moving.Id));

        var stored = await _scenario.Load(moving.Id);
        stored.ParentNamespaceId = destination.Id;
        await _asOwner.Update(stored);

        Assert.Equal(destination.Id, await TopOf(moving.Id));
        Assert.Equal(destination.Id, await TopOf(below.Id));
    }

    [Fact]
    public async Task A_namespace_moved_to_the_top_becomes_the_top_of_what_is_below_it()
    {
        var root = await CreateRoot();
        var moving = await Create(New(parentId: root.Id));
        var below = await Create(New(parentId: moving.Id));

        var stored = await _scenario.Load(moving.Id);
        stored.ParentNamespaceId = null;
        await _asOwner.Update(stored);

        Assert.Equal(moving.Id, await TopOf(moving.Id));
        Assert.Equal(moving.Id, await TopOf(below.Id));
    }

    [Fact]
    public async Task The_children_holding_a_match_are_found_however_far_down_the_match_is()
    {
        var root = await CreateRoot();
        var holding = await Create(New(parentId: root.Id));
        var other = await Create(New(parentId: root.Id));
        var middle = await Create(New(parentId: holding.Id));
        var match = await Create(New(parentId: middle.Id));
        var holdingMatch = new List<Guid> { match.Id };
        var ancestors = _asOwner.NamespaceAncestors();

        var found = await _asOwner.ListMetadata(
            _scenario.OrganizationId,
            q => q
                .Where(x => x.ParentNamespaceId == root.Id)
                .Where(x => ancestors.Any(a => a.AncestorNamespaceId == x.Id && holdingMatch.Contains(a.NamespaceId))));

        Assert.Equal([holding.Id], found.Select(x => x.Id));
        Assert.DoesNotContain(other.Id, found.Select(x => x.Id));
    }

    [Fact]
    public async Task The_children_sorting_before_a_name_are_counted_so_a_list_can_reach_it()
    {
        var root = await CreateRoot();
        var first = await Create(Named("a", root.Id));
        var second = await Create(Named("b", root.Id));
        var third = await Create(Named("c", root.Id));
        var name = third.Name;

        var before = await _asOwner.CountMetadata(
            _scenario.OrganizationId,
            q => q.Where(x => x.ParentNamespaceId == root.Id).Where(x => string.Compare(x.Name, name) < 0));
        var shown = await _asOwner.ListMetadata(
            _scenario.OrganizationId,
            q => q.Where(x => x.ParentNamespaceId == root.Id),
            orderBy: q => q.OrderBy(x => x.Name),
            pageNumber: 1,
            pageSize: 2);

        Assert.Equal(2, before);
        Assert.Equal([first.Id, second.Id], shown.Select(x => x.Id));
    }

    [Fact]
    public async Task The_path_to_a_namespace_lists_the_numbers_from_the_top_down_to_it()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));

        Assert.Equal(
            [root.Number, child.Number, grandchild.Number],
            await _asOwner.ListPathNumbers(grandchild.Number, _scenario.OrganizationId));
        Assert.Equal([root.Number], await _asOwner.ListPathNumbers(root.Number, _scenario.OrganizationId));
    }

    [Fact]
    public async Task The_trail_to_a_namespace_names_each_namespace_from_the_top_down_to_it()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));

        var trail = await _asOwner.ListPath(grandchild.Number, _scenario.OrganizationId);

        Assert.Equal(
            [new NamespacePathStep(root.Id, root.Number, root.Name), new NamespacePathStep(child.Id, child.Number, child.Name), new NamespacePathStep(grandchild.Id, grandchild.Number, grandchild.Name)],
            trail);
        Assert.Equal($"{child.Name} #{child.Number}", trail[1].Label);
    }

    [Fact]
    public async Task The_metadata_of_a_namespace_carries_its_number_and_the_number_of_its_top()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));

        var deep = await _asOwner.GetMetadata(grandchild.Id, _scenario.OrganizationId);
        var top = await _asOwner.GetMetadata(root.Id, _scenario.OrganizationId);

        Assert.Equal(grandchild.Number, deep.Number);
        Assert.Equal(root.Number, deep.RootNumber);
        Assert.Equal(root.Number, top.RootNumber);
    }

    [Fact]
    public async Task A_namespace_read_through_the_service_carries_the_id_of_its_top_as_its_stack()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));
        using var service = new NamespaceService(_asOwner);

        Assert.Equal(root.Id, (await service.Get(grandchild.Id, _scenario.OrganizationId)).StackId);
        Assert.Equal(root.Id, (await service.Get(root.Id, _scenario.OrganizationId)).StackId);
        Assert.Equal(root.Id, (await service.GetMetadata(grandchild.Id, _scenario.OrganizationId)).StackId);
        Assert.All(
            (await service.ListByParentId(child.Id, _scenario.OrganizationId)),
            dto => Assert.Equal(root.Id, dto.StackId));
    }

    [Fact]
    public async Task Modules_are_found_by_the_top_level_namespace_above_them()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));
        var inside = await _scenario.AddModule(grandchild.Id);
        var outside = await _scenario.AddModule((await CreateRoot()).Id);

        var owner = _scenario.Owner();
        using var modules = new ModuleRepository(fixture.CreateDbContext(), owner, fixture.CreateMockBus(), fixture.CreateModuleSettings());
        var roots = modules.NamespaceRoots();

        var found = await modules.List(_scenario.OrganizationId, q => q
            .Where(m => roots.Any(r => r.NamespaceId == m.NamespaceId && r.Id == root.Id))
            .Select(m => new { m.Id, Top = roots.Where(r => r.NamespaceId == m.NamespaceId).Select(r => r.Name).First() }));

        var only = Assert.Single(found);
        Assert.Equal(inside.Id, only.Id);
        Assert.Equal(root.Name, only.Top);
        Assert.NotEqual(outside.Id, only.Id);
    }

    [Fact]
    public async Task The_pickers_find_modules_and_namespaces_under_one_top_level_namespace_through_the_secured_repositories()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var inside = await _scenario.AddModule(child.Id);
        await _scenario.AddModule((await CreateRoot()).Id);

        var owner = _scenario.Owner();
        using var modules = new ModuleSecuredRepository(
            new ModuleRepository(fixture.CreateDbContext(), owner, fixture.CreateMockBus(), fixture.CreateModuleSettings()), owner);
        var moduleRoots = modules.NamespaceRoots();

        var foundModules = await modules.List(_scenario.OrganizationId, q => q
            .Where(m => moduleRoots.Any(r => r.NamespaceId == m.NamespaceId && r.Id == root.Id)
                        && (m.Name.Contains("") || m.Namespace.Name.Contains("")))
            .Select(m => m.Id));

        Assert.Equal([inside.Id], foundModules);

        var namespaceRoots = _asOwner.NamespaceRoots();
        var foundNamespaces = await _asOwner.List(_scenario.OrganizationId, q => q
            .Where(n => namespaceRoots.Any(r => r.NamespaceId == n.Id && r.Id == root.Id) && n.Name.Contains("nested"))
            .Select(n => n.Id));

        Assert.Equal(new[] { root.Id, child.Id }.Order(), foundNamespaces.Order());
    }

    [Fact]
    public async Task A_resolved_module_carries_its_namespace_number_and_the_name_of_its_top()
    {
        var root = await CreateRoot();
        var child = await Create(New(parentId: root.Id));
        var grandchild = await Create(New(parentId: child.Id));
        var module = await _scenario.AddModule(grandchild.Id);

        using var resolver = _scenario.Resolver();
        var resolved = await resolver.GetDeclared(module.Id, _scenario.OrganizationId);

        Assert.Equal(grandchild.Number, resolved.NamespaceNumber);
        Assert.Equal(grandchild.Name, resolved.NamespaceName);
        Assert.Equal(root.Name, resolved.RootNamespaceName);
    }

    private Task<Namespace> CreateRoot() => Create(New());

    private async Task<Namespace> Create(Namespace ns)
    {
        var created = await _asOwner.Create(ns);
        _scenario.Track(created);
        return await _scenario.Load(created.Id);
    }

    private Namespace New(Guid? parentId = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = $"nested_{Guid.NewGuid():N}",
        OrganizationId = _scenario.OrganizationId,
        ParentNamespaceId = parentId
    };

    private Namespace Named(string prefix, Guid parentId)
    {
        var ns = New(parentId);
        ns.Name = $"{prefix}_{Guid.NewGuid():N}";
        return ns;
    }

    private async Task<Guid> TopOf(Guid namespaceId)
    {
        await using var db = fixture.CreateDbContext();
        return (await NamespaceRoot.Of(db, namespaceId)).Id;
    }
}
