// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;
using SnapCd.Server.Core.Misc.Helpers;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// An organization role named after Stack and the role that replaces it grant the same.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class DeprecatedOrganizationRoleTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Theory]
    [InlineData(OrganizationRole.StackCreator, OrganizationRole.NamespaceCreator)]
    [InlineData(OrganizationRole.StackContributor, OrganizationRole.NamespaceContributor)]
    [InlineData(OrganizationRole.StackReader, OrganizationRole.NamespaceReader)]
    [InlineData(OrganizationRole.StackMetadataReader, OrganizationRole.NamespaceMetadataReader)]
    public async Task Both_names_of_a_role_allow_the_same_on_a_namespace(OrganizationRole deprecated, OrganizationRole replacement)
    {
        var top = await _scenario.AddNamespace();
        var below = await _scenario.AddNamespace(top.Id);

        var withOldName = What(deprecated, below.Id);
        var withNewName = What(replacement, below.Id);

        Assert.Equal(withOldName, withNewName);
        Assert.Contains(true, new[] { withNewName.CreateRoot, withNewName.Read, withNewName.ReadMetadata });
    }

    [Fact]
    public void The_roles_differ_from_each_other_so_the_comparison_means_something()
    {
        Assert.NotEqual(What(OrganizationRole.NamespaceCreator, fixture.Namespaces["000"].Id), What(OrganizationRole.NamespaceContributor, fixture.Namespaces["000"].Id));
        Assert.NotEqual(What(OrganizationRole.NamespaceReader, fixture.Namespaces["000"].Id), What(OrganizationRole.NamespaceMetadataReader, fixture.Namespaces["000"].Id));
    }

    [Fact]
    public void A_permission_map_that_names_one_of_a_pair_holds_both()
    {
        var map = new PermissionMap { OrganizationRoles = [OrganizationRole.Owner, OrganizationRole.NamespaceReader] };

        Assert.Equal(
            new[] { OrganizationRole.Owner, OrganizationRole.NamespaceReader, OrganizationRole.StackReader }.Order(),
            map.OrganizationRoles.Order());
    }

    [Fact]
    public void Only_the_stack_names_are_deprecated_and_each_warning_names_its_replacement()
    {
        var deprecated = Enum.GetValues<OrganizationRole>().Where(DeprecatedOrganizationRoles.IsDeprecated).ToList();

        Assert.Equal(4, deprecated.Count);
        Assert.All(deprecated, r => Assert.StartsWith("Stack", r.ToString()));
        Assert.Contains("'NamespaceContributor'", DeprecatedOrganizationRoles.Warning(OrganizationRole.StackContributor));
    }

    private (bool CreateRoot, bool Read, bool ReadMetadata, bool Update, bool Delete, bool Nest) What(OrganizationRole role, Guid namespaceId)
    {
        var user = fixture.OrganizationPrincipals["0"][role].DirectUser.Id;
        var repository = _scenario.NamespaceRepositoryFor(user);
        var org = _scenario.OrganizationId;

        return (
            repository.CanCreateRoot(org),
            repository.CanRead(namespaceId, org),
            repository.CanReadMetadata(namespaceId, org),
            repository.CanUpdate(namespaceId, org),
            repository.CanDelete(namespaceId, org),
            repository.CanNestUnder(namespaceId, org));
    }
}
