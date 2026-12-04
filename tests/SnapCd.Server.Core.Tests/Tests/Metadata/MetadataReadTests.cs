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
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Tests.Infrastructure;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Services.Secured.Crud;

namespace SnapCd.Server.Core.Tests.Tests.Metadata;

/// <summary>
/// Metadata read resolves names and ids for a principal who cannot read the object itself, and
/// stops at the subtree the role was granted on. Each test also asserts the full read is still
/// refused, since a metadata role that accidentally granted read would otherwise pass.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class MetadataReadTests : IAsyncLifetime
{
    private readonly Fixture _fixture;
    private SnapCdDbContext _dbContext = null!;
    private Guid _organizationId;

    public MetadataReadTests(Fixture fixture) => _fixture = fixture;

    public Task InitializeAsync()
    {
        _dbContext = _fixture.CreateDbContext();
        _organizationId = _fixture.Organizations["0"].Id;
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _dbContext?.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task TopLevelMetadataReader_Resolves_Its_Own_TopLevel()
    {
        var ids = await TopLevelMetadataIds("TopLevel00.MetadataReader");
        Assert.Contains(_fixture.TopLevels["00"].Id, ids);
    }

    [Fact]
    public async Task TopLevelMetadataReader_Does_Not_Resolve_A_Sibling_TopLevel()
    {
        var ids = await TopLevelMetadataIds("TopLevel00.MetadataReader");
        Assert.DoesNotContain(_fixture.TopLevels["01"].Id, ids);
    }

    [Fact]
    public async Task TopLevelMetadataReader_Cannot_Read_The_TopLevel_Itself()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.MetadataReader"];
        Assert.False(TopLevelRepo(user.Id).CanRead(_fixture.TopLevels["00"].Id, _organizationId));
    }

    [Fact]
    public async Task TopLevelMetadataReader_Reaches_Namespaces_And_Modules_Below_It()
    {
        var namespaceIds = await NamespaceMetadataIds("TopLevel00.MetadataReader");
        var moduleIds = await ModuleMetadataIds("TopLevel00.MetadataReader");

        Assert.Contains(_fixture.Namespaces["000"].Id, namespaceIds);
        Assert.Contains(_fixture.Modules["0000"].Id, moduleIds);
    }

    [Fact]
    public async Task NamespaceMetadataReader_Does_Not_Reach_A_Sibling_Namespace()
    {
        var ids = await NamespaceMetadataIds("Namespace000.MetadataReader");

        Assert.Contains(_fixture.Namespaces["000"].Id, ids);
        Assert.DoesNotContain(_fixture.Namespaces["001"].Id, ids);
    }

    [Fact]
    public async Task ModuleMetadataReader_Does_Not_Reach_A_Sibling_Module()
    {
        var ids = await ModuleMetadataIds("Module0000.MetadataReader");

        Assert.Contains(_fixture.Modules["0000"].Id, ids);
        Assert.DoesNotContain(_fixture.Modules["0001"].Id, ids);
    }

    // A Module role reverse-inherits onto its own ancestors, and must not spread sideways from there.
    [Fact]
    public async Task ModuleMetadataReader_Reaches_Its_Own_Ancestors_Only()
    {
        var namespaceIds = await NamespaceMetadataIds("Module0000.MetadataReader");

        Assert.Contains(_fixture.Namespaces["000"].Id, namespaceIds);
        Assert.DoesNotContain(_fixture.Namespaces["001"].Id, namespaceIds);
    }

    [Fact]
    public async Task OrganizationTopLevelMetadataReader_Resolves_Every_TopLevel()
    {
        var ids = await TopLevelMetadataIds("Org.StackMetadataReader");

        Assert.Contains(_fixture.TopLevels["00"].Id, ids);
        Assert.Contains(_fixture.TopLevels["01"].Id, ids);
    }

    [Fact]
    public async Task OrganizationTopLevelMetadataReader_Cannot_Read_A_TopLevel()
    {
        var user = _fixture.ScopeReaderUsers["Org.StackMetadataReader"];
        Assert.False(TopLevelRepo(user.Id).CanRead(_fixture.TopLevels["00"].Id, _organizationId));
    }

    // Read implies metadata read, so an ordinary Reader must still resolve metadata.
    [Fact]
    public async Task A_Full_Reader_Also_Resolves_Metadata()
    {
        var ids = await TopLevelMetadataIds("TopLevel00.Reader");
        Assert.Contains(_fixture.TopLevels["00"].Id, ids);
    }

    [Fact]
    public async Task A_Principal_With_No_Role_Resolves_Nothing()
    {
        var sp = _fixture.NoPermissionServicePrincipal;
        var pp = _fixture.CreatePrincipalProvider(sp.Id, PrincipalDiscriminator.ServicePrincipal, _organizationId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceRepositorySettings())),
            pp);

        Assert.Empty(await repo.ReadMetadataQuery(_organizationId).Select(x => x.Id).ToListAsync());
    }

    [Fact]
    public async Task GetMetadata_Resolves_For_A_Metadata_Reader()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.MetadataReader"];
        var result = await TopLevelRepo(user.Id).GetRootMetadata(_fixture.TopLevels["00"].Name, _organizationId);

        Assert.Equal(_fixture.TopLevels["00"].Id, result.Id);
        Assert.Equal(_fixture.TopLevels["00"].Name, result.Name);
    }

    [Fact]
    public async Task GetMetadata_Refuses_A_Sibling_TopLevel()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.MetadataReader"];

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(
            () => TopLevelRepo(user.Id).GetRootMetadata(_fixture.TopLevels["01"].Name, _organizationId));
    }

    // The projection is the point: what leaves the API cannot carry the full record.
    // OrganizationId is on the view for the permission predicate and must not reach the DTO.
    [Fact]
    public async Task The_Metadata_Dto_Exposes_Only_Name_And_Id()
    {
        var names = typeof(StackMetadataReadDto).GetProperties().Select(p => p.Name).OrderBy(n => n).ToList();

        Assert.Equal(new[] { "Id", "Name" }, names);
    }

    // The picker path: search by name, scoped to what the principal may discover.
    [Fact]
    public async Task ListMetadata_Filters_By_Search_Term()
    {
        var user = _fixture.ScopeReaderUsers["Org.StackMetadataReader"];
        var all = await TopLevelRepo(user.Id).ListMetadata(_organizationId);
        var filtered = await TopLevelRepo(user.Id).ListMetadata(_organizationId,
            q => q.Where(x => x.Name == _fixture.TopLevels["00"].Name));

        Assert.Contains(_fixture.TopLevels["00"].Id, filtered.Select(x => x.Id));
        Assert.True(filtered.Count < all.Count);
    }

    [Fact]
    public async Task ListMetadata_Respects_Paging()
    {
        var user = _fixture.ScopeReaderUsers["Org.StackMetadataReader"];
        var firstPage = await TopLevelRepo(user.Id).ListMetadata(_organizationId,
            orderBy: q => q.OrderBy(x => x.Name), pageNumber: 1, pageSize: 1);
        var secondPage = await TopLevelRepo(user.Id).ListMetadata(_organizationId,
            orderBy: q => q.OrderBy(x => x.Name), pageNumber: 2, pageSize: 1);

        Assert.Single(firstPage);
        Assert.Single(secondPage);
        Assert.NotEqual(firstPage[0].Id, secondPage[0].Id);
    }

    [Fact]
    public async Task ListMetadata_Excludes_A_TopLevel_The_Principal_Cannot_Discover()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.MetadataReader"];
        var ids = (await TopLevelRepo(user.Id).ListMetadata(_organizationId)).Select(x => x.Id).ToList();

        Assert.Contains(_fixture.TopLevels["00"].Id, ids);
        Assert.DoesNotContain(_fixture.TopLevels["01"].Id, ids);
    }

    [Fact]
    public async Task GetMetadata_By_Id_Refuses_A_TopLevel_The_Principal_Cannot_Discover()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.MetadataReader"];

        await Assert.ThrowsAsync<PrincipalNotAuthorizedException>(
            () => TopLevelRepo(user.Id).GetMetadata(_fixture.TopLevels["01"].Id, _organizationId));
    }

    // Metadata read must never imply full read. Without this, a metadata map that accidentally
    // carried the read roles would satisfy every other test in this file.
    [Theory]
    [InlineData("TopLevel00.MetadataReader")]
    [InlineData("Namespace000.MetadataReader")]
    [InlineData("Module0000.MetadataReader")]
    [InlineData("Org.StackMetadataReader")]
    public void A_Metadata_Role_Does_Not_Grant_Read_On_Any_Scope(string userKey)
    {
        var user = _fixture.ScopeReaderUsers[userKey];
        var pp = _fixture.CreatePrincipalProvider(user.Id, PrincipalDiscriminator.User, _organizationId);

        using var topLevelRepo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceRepositorySettings())), pp);
        using var namespaceRepo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceRepositorySettings())), pp);
        using var moduleRepo = new ModuleSecuredRepository(
            new ModuleRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new ModuleRepositorySettings())), pp);

        Assert.False(topLevelRepo.CanRead(_fixture.TopLevels["00"].Id, _organizationId));
        Assert.False(namespaceRepo.CanRead(_fixture.Namespaces["000"].Id, _organizationId));
        Assert.False(moduleRepo.CanRead(_fixture.Modules["0000"].Id, _organizationId));
    }

    // Read implies metadata read, so the ordinary Reader must satisfy both.
    [Fact]
    public void A_Read_Role_Grants_Both_Read_And_Metadata_Read()
    {
        var user = _fixture.ScopeReaderUsers["TopLevel00.Reader"];

        Assert.True(TopLevelRepo(user.Id).CanRead(_fixture.TopLevels["00"].Id, _organizationId));
        Assert.True(TopLevelRepo(user.Id).CanReadMetadata(_fixture.TopLevels["00"].Id, _organizationId));
    }

    private NamespaceSecuredRepository TopLevelRepo(Guid principalId)
    {
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, _organizationId);
        return new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceRepositorySettings())),
            pp);
    }

    private async Task<List<Guid>> TopLevelMetadataIds(string userKey)
    {
        var user = _fixture.ScopeReaderUsers[userKey];
        return await TopLevelRepo(user.Id).ReadMetadataQuery(_organizationId).Select(x => x.Id).Distinct().ToListAsync();
    }

    private async Task<List<Guid>> NamespaceMetadataIds(string userKey)
    {
        var user = _fixture.ScopeReaderUsers[userKey];
        var pp = _fixture.CreatePrincipalProvider(user.Id, PrincipalDiscriminator.User, _organizationId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new NamespaceRepositorySettings())),
            pp);
        return await repo.ReadMetadataQuery(_organizationId).Select(x => x.Id).Distinct().ToListAsync();
    }

    private async Task<List<Guid>> ModuleMetadataIds(string userKey)
    {
        var user = _fixture.ScopeReaderUsers[userKey];
        var pp = _fixture.CreatePrincipalProvider(user.Id, PrincipalDiscriminator.User, _organizationId);
        var repo = new ModuleSecuredRepository(
            new ModuleRepository(_dbContext, pp, _fixture.CreateMockBus(), Options.Create(new ModuleRepositorySettings())),
            pp);
        return await repo.ReadMetadataQuery(_organizationId).Select(x => x.Id).Distinct().ToListAsync();
    }
}
