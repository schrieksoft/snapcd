// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.Extensions.Options;
using SnapCd.Contracts;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.Permissions.RoleResolution;

/// <summary>
/// Creating an entity is allowed for exactly the organization roles in the repository's
/// CreatePermissionMap, however the principal holds the role.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class CreatePermissionMapTests : IAsyncLifetime
{
    private readonly Fixture _fixture;
    private SnapCdDbContext _dbContext = null!;

    public CreatePermissionMapTests(Fixture fixture) { _fixture = fixture; }

    public Task InitializeAsync() { _dbContext = _fixture.CreateDbContext(); return Task.CompletedTask; }
    public Task DisposeAsync() { _dbContext?.Dispose(); return Task.CompletedTask; }

    private Guid OrganizationId => _fixture.Organizations["0"].Id;

    [Theory]
    [InlineData(OrganizationRole.Owner, true)]
    [InlineData(OrganizationRole.Contributor, true)]
    [InlineData(OrganizationRole.RunnerContributor, true)]
    [InlineData(OrganizationRole.RunnerCreator, true)]
    [InlineData(OrganizationRole.Reader, false)]
    [InlineData(OrganizationRole.IdentityAccessManager, false)]
    public void Runner_Create_Follows_The_Permission_Map(OrganizationRole role, bool expected)
    {
        foreach (var (principalId, discriminator) in Holders(role))
            Assert.Equal(expected, RunnerRepo(principalId, discriminator).CanCreate(OrganizationId, OrganizationId));
    }

    [Theory]
    [InlineData(OrganizationRole.Owner, true)]
    [InlineData(OrganizationRole.IdentityAccessManager, true)]
    [InlineData(OrganizationRole.Contributor, false)]
    [InlineData(OrganizationRole.Reader, false)]
    public void ServicePrincipal_Create_Follows_The_Permission_Map(OrganizationRole role, bool expected)
    {
        foreach (var (principalId, discriminator) in Holders(role))
            Assert.Equal(expected, ServicePrincipalRepo(principalId, discriminator).CanCreate(OrganizationId, OrganizationId));
    }

    [Theory]
    [InlineData(OrganizationRole.Owner, true)]
    [InlineData(OrganizationRole.Contributor, true)]
    [InlineData(OrganizationRole.NamespaceContributor, true)]
    [InlineData(OrganizationRole.StackContributor, true)]
    [InlineData(OrganizationRole.AgentContributor, true)]
    [InlineData(OrganizationRole.Reader, false)]
    [InlineData(OrganizationRole.RunnerCreator, false)]
    public void NamespaceMission_Create_Follows_The_Permission_Map(OrganizationRole role, bool expected)
    {
        var namespaceId = _fixture.TopLevels["00"].Id;

        foreach (var (principalId, discriminator) in Holders(role))
            Assert.Equal(expected, NamespaceMissionRepo(principalId, discriminator).CanCreate(namespaceId, OrganizationId));
    }

    [Theory]
    [InlineData(OrganizationRole.Owner, true)]
    [InlineData(OrganizationRole.Contributor, true)]
    [InlineData(OrganizationRole.NamespaceContributor, true)]
    [InlineData(OrganizationRole.StackContributor, true)]
    [InlineData(OrganizationRole.Reader, false)]
    [InlineData(OrganizationRole.RunnerCreator, false)]
    public void NamespaceHook_Create_Follows_The_Permission_Map(OrganizationRole role, bool expected)
    {
        var namespaceId = _fixture.Namespaces["000"].Id;

        foreach (var (principalId, discriminator) in Holders(role))
            Assert.Equal(expected, NamespaceHookRepo(principalId, discriminator).CanCreate(namespaceId, OrganizationId));
    }

    [Fact]
    public async Task Refused_Create_Names_The_Organization()
    {
        var runner = new Runner
        {
            Id = Guid.NewGuid(),
            Name = $"{nameof(Refused_Create_Names_The_Organization)}_{Guid.NewGuid():N}",
            OrganizationId = OrganizationId,
            ServicePrincipalId = _fixture.OrganizationPrincipals["0"][OrganizationRole.Reader].DirectServicePrincipal.Id,
        };

        var exception = await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(
            () => RunnerRepo(_fixture.NoPermissionUser.Id, PrincipalDiscriminator.User).Create(runner));

        Assert.Contains($"Organization with ID {OrganizationId}", exception.Message);
        Assert.DoesNotContain(runner.Id.ToString(), exception.Message);
    }

    private IEnumerable<(Guid, PrincipalDiscriminator)> Holders(OrganizationRole role)
    {
        var principals = _fixture.OrganizationPrincipals["0"][role];

        yield return (principals.DirectUser.Id, PrincipalDiscriminator.User);
        yield return (principals.DirectServicePrincipal.Id, PrincipalDiscriminator.ServicePrincipal);
        yield return (principals.GroupUser.Id, PrincipalDiscriminator.User);
        yield return (principals.GroupServicePrincipal.Id, PrincipalDiscriminator.ServicePrincipal);
        yield return (principals.NestedGroupUser.Id, PrincipalDiscriminator.User);
        yield return (principals.NestedGroupServicePrincipal.Id, PrincipalDiscriminator.ServicePrincipal);
    }

    private RunnerSecuredRepository RunnerRepo(Guid principalId, PrincipalDiscriminator discriminator)
    {
        var pp = _fixture.CreatePrincipalProvider(principalId, discriminator, OrganizationId);
        return new RunnerSecuredRepository(
            new RunnerRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new RunnerRepositorySettings())),
            pp);
    }

    private NamespaceMissionSecuredRepository NamespaceMissionRepo(Guid principalId, PrincipalDiscriminator discriminator)
    {
        var pp = _fixture.CreatePrincipalProvider(principalId, discriminator, OrganizationId);
        return new NamespaceMissionSecuredRepository(
            new NamespaceMissionRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceMissionRepositorySettings())),
            pp);
    }

    private NamespaceHookSecuredRepository NamespaceHookRepo(Guid principalId, PrincipalDiscriminator discriminator)
    {
        var pp = _fixture.CreatePrincipalProvider(principalId, discriminator, OrganizationId);
        return new NamespaceHookSecuredRepository(
            new NamespaceHookRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceHookRepositorySettings())),
            pp);
    }

    private ServicePrincipalSecuredRepository ServicePrincipalRepo(Guid principalId, PrincipalDiscriminator discriminator)
    {
        var pp = _fixture.CreatePrincipalProvider(principalId, discriminator, OrganizationId);
        return new ServicePrincipalSecuredRepository(
            new ServicePrincipalRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new ServicePrincipalRepositorySettings())),
            pp);
    }
}
