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
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A Namespace is found by its number, or by its name and the Namespace it sits in. A name is
/// unique among the Namespaces under one parent, and among those with no parent.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class NamespaceLookupTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private NamespaceSecuredRepository _asOwner = null!;
    private Guid _org;
    private Namespace _root = null!;
    private Namespace _child = null!;
    private Namespace _grandchild = null!;

    public async Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _org = _scenario.OrganizationId;
        _asOwner = _scenario.NamespaceRepositoryFor(fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id);

        _root = await Create(null, $"lookup_{Guid.NewGuid():N}");
        _child = await Create(_root.Id, "payments");
        _grandchild = await Create(_child.Id, "payments");
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task A_namespace_is_found_by_its_number()
    {
        Assert.True(_grandchild.Number > 0);
        Assert.NotEqual(_child.Number, _grandchild.Number);

        Assert.Equal(_grandchild.Id, (await _asOwner.GetByNumber(_grandchild.Number, _org)).Id);
        Assert.Equal(_grandchild.Id, (await _asOwner.GetMetadataByNumber(_grandchild.Number, _org)).Id);

        using var service = new NamespaceService(_asOwner);
        Assert.Equal(_grandchild.Number, (await service.GetByNumber(_grandchild.Number, _org)).Number);
    }

    [Fact]
    public async Task A_namespace_is_found_by_its_name_and_the_namespace_it_sits_in()
    {
        Assert.Equal(_child.Id, (await _asOwner.GetByParent(_root.Id, "payments", _org)).Id);
        Assert.Equal(_grandchild.Id, (await _asOwner.GetByParent(_child.Id, "payments", _org)).Id);
        Assert.Equal(_grandchild.Id, (await _asOwner.GetMetadataByParent(_child.Id, "payments", _org)).Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _asOwner.GetByParent(_grandchild.Id, "payments", _org));
    }

    [Fact]
    public async Task A_namespace_with_no_parent_is_found_by_its_name_alone()
    {
        Assert.Equal(_root.Id, (await _asOwner.GetRoot(_root.Name, _org)).Id);
        Assert.Equal(_root.Id, (await _asOwner.GetRootMetadata(_root.Name, _org)).Id);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _asOwner.GetRoot("payments", _org));
    }

    [Fact]
    public async Task The_lookup_by_topLevel_and_name_finds_the_namespace_directly_under_that_root()
    {
        Assert.Equal(_child.Id, (await _asOwner.Get(_root.Id, "payments", _org)).Id);
        Assert.Equal(_child.Id, (await _asOwner.Get(_root.Name, "payments", _org)).Id);
        Assert.Equal(_child.Id, (await _asOwner.GetMetadata(_root.Name, "payments", _org)).Id);
    }

    [Fact]
    public async Task A_number_or_a_name_someone_may_not_read_is_refused_and_not_reported_missing()
    {
        var user = await _scenario.AddUser();
        var asUser = _scenario.NamespaceRepositoryFor(user.Id);

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => asUser.GetByNumber(_child.Number, _org));
        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => asUser.GetByParent(_root.Id, "payments", _org));
        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(() => asUser.GetMetadataByNumber(_child.Number, _org));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => asUser.GetByNumber(int.MaxValue, _org));
    }

    [Fact]
    public async Task A_name_is_taken_once_under_one_parent_and_once_among_those_with_none()
    {
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => Create(_root.Id, "payments"));
        await Assert.ThrowsAnyAsync<Exception>(() => Create(null, _root.Name));

        var elsewhere = await Create(null, $"lookup_{Guid.NewGuid():N}");
        Assert.NotNull(await Create(elsewhere.Id, "payments"));
    }

    private async Task<Namespace> Create(Guid? parentId, string name)
    {
        // A fresh repository each time: one that had an insert refused still tracks the refused row.
        var repository = _scenario.NamespaceRepositoryFor(fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id);
        var created = await repository.Create(new Namespace
        {
            Id = Guid.NewGuid(), Name = name, OrganizationId = _org, ParentNamespaceId = parentId
        });
        _scenario.Track(created);
        return await _scenario.Load(created.Id);
    }
}
