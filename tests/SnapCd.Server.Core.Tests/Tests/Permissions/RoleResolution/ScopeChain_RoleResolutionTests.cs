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
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.Permissions.RoleResolution;

/// <summary>
/// Tier B — per-family wiring verification for the scope generic bases
/// (GenericNamespaceChildSecuredRepository,
/// GenericModuleChildSecuredRepository).
///
/// Each test seeds a principal holding the minimum sufficient role from one declared role family
/// and asserts the corresponding ReadQuery returns a non-empty result. A failing test indicates
/// the family's join is missing or wrong in that generic base's RoleQuery override.
///
/// OrganizationRoles wiring is already covered by Tier A smoke; only the non-Org families are
/// verified here.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class ScopeChain_RoleResolutionTests : IAsyncLifetime
{
    private readonly Fixture _fixture;
    private SnapCdDbContext _dbContext = null!;

    public ScopeChain_RoleResolutionTests(Fixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        _dbContext = _fixture.CreateDbContext();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _dbContext?.Dispose();
        return Task.CompletedTask;
    }

    // ---- NamespaceSecuredRepository at the top level: NamespaceRole + reverse inheritance ----

    [Fact]
    public async Task TopLevel_TopLevelRoles_AreWired()
    {
        // NamespaceSecuredRepository declares NamespaceRoles. If the join is wired, a user with
        // NamespaceRole.Reader on TopLevel00 should see TopLevel00 in the list.
        var principal = _fixture.ScopeReaderUsers["TopLevel00.Reader"];
        var visible = await ListTopLevels(principal.Id);
        Assert.Contains(visible, s => s.Id == _fixture.TopLevels["00"].Id);
    }

    [Fact]
    public async Task TopLevel_TopLevelRoles_DoNotLeakAcrossTopLevels()
    {
        // NamespaceRole.Reader on TopLevel00 should NOT see TopLevel01.
        var principal = _fixture.ScopeReaderUsers["TopLevel00.Reader"];
        var visible = await ListTopLevels(principal.Id);
        Assert.DoesNotContain(visible, s => s.Id == _fixture.TopLevels["01"].Id);
    }

    [Fact]
    public async Task TopLevel_ReverseInheritance_NamespaceRoleGrantsTopLevelRead()
    {
        // NamespaceRole.Reader on Namespace000 lets the principal discover TopLevel00 (parent), so
        // they can navigate to the Namespace. It does not grant read on the top-level Namespace itself.
        var principal = _fixture.ScopeReaderUsers["Namespace000.Reader"];

        var discoverable = await ListTopLevelMetadata(principal.Id);
        Assert.Contains(discoverable, s => s.Id == _fixture.TopLevels["00"].Id);

        var readable = await ListTopLevels(principal.Id);
        Assert.DoesNotContain(readable, s => s.Id == _fixture.TopLevels["00"].Id);
    }

    [Fact]
    public async Task TopLevel_ReverseInheritance_NamespaceRoleDoesNotLeakAcrossTopLevels()
    {
        // NamespaceRole.Reader on Namespace000 (in TopLevel00) should NOT see TopLevel01.
        var principal = _fixture.ScopeReaderUsers["Namespace000.Reader"];
        var visible = await ListTopLevels(principal.Id);
        Assert.DoesNotContain(visible, s => s.Id == _fixture.TopLevels["01"].Id);
    }

    [Fact]
    public async Task TopLevel_ReverseInheritance_ModuleRoleGrantsTopLevelRead()
    {
        // ModuleRole.Reader on Module0000 lets the principal discover TopLevel00 (grandparent), so
        // they can navigate to the Module. It does not grant read on the top-level Namespace itself.
        var principal = _fixture.ScopeReaderUsers["Module0000.Reader"];

        var discoverable = await ListTopLevelMetadata(principal.Id);
        Assert.Contains(discoverable, s => s.Id == _fixture.TopLevels["00"].Id);

        var readable = await ListTopLevels(principal.Id);
        Assert.DoesNotContain(readable, s => s.Id == _fixture.TopLevels["00"].Id);
    }

    [Fact]
    public async Task TopLevel_ReverseInheritance_ModuleRoleDoesNotLeakAcrossTopLevels()
    {
        // ModuleRole.Reader on Module0000 (in TopLevel00) must not discover TopLevel01.
        var principal = _fixture.ScopeReaderUsers["Module0000.Reader"];
        var visible = await ListTopLevelMetadata(principal.Id);
        Assert.DoesNotContain(visible, s => s.Id == _fixture.TopLevels["01"].Id);
    }

    // ---- Namespace: reverse inheritance ----

    [Fact]
    public async Task Namespace_ReverseInheritance_ModuleRoleGrantsNamespaceRead()
    {
        // ModuleRole.Reader on Module0000 lets the principal discover Namespace000 (parent), so
        // they can navigate to the Module. It does not grant read on the Namespace itself.
        var principal = _fixture.ScopeReaderUsers["Module0000.Reader"];

        var discoverable = await ListNamespaceMetadata(principal.Id);
        Assert.Contains(discoverable, n => n.Id == _fixture.Namespaces["000"].Id);

        var readable = await ListNamespaces(principal.Id);
        Assert.DoesNotContain(readable, n => n.Id == _fixture.Namespaces["000"].Id);
    }

    [Fact]
    public async Task Namespace_ReverseInheritance_ModuleRoleDoesNotLeakAcrossNamespaces()
    {
        // ModuleRole.Reader on Module0000 (in Namespace000) must not discover Namespace001.
        var principal = _fixture.ScopeReaderUsers["Module0000.Reader"];
        var visible = await ListNamespaceMetadata(principal.Id);
        Assert.DoesNotContain(visible, n => n.Id == _fixture.Namespaces["001"].Id);
    }

    // ---- A Namespace below a top-level one ----

    [Fact]
    public async Task GenericTopLevelChild_TopLevelRoles_AreWired()
    {
        // Namespace's PermissionMap declares NamespaceRoles. If the join is wired, a user with
        // NamespaceRole.Reader on TopLevel00 should see Namespace000 (a child of TopLevel00).
        var principal = _fixture.ScopeReaderUsers["TopLevel00.Reader"];
        var visible = await ListNamespaces(principal.Id);
        Assert.NotEmpty(visible);
    }

    // ---- GenericNamespaceChildSecuredRepository (Module as rep) ----

    [Fact]
    public async Task GenericNamespaceChild_TopLevelRoles_AreWired()
    {
        // Module's PermissionMap declares NamespaceRoles. If the join is wired, a user with
        // NamespaceRole.Reader on TopLevel00 should see Module0000 (a transitive child of TopLevel00).
        var principal = _fixture.ScopeReaderUsers["TopLevel00.Reader"];
        var visible = await ListModules(principal.Id);
        Assert.NotEmpty(visible);
    }

    [Fact]
    public async Task GenericNamespaceChild_NamespaceRoles_AreWired()
    {
        // Module's PermissionMap declares NamespaceRoles. If wired, NamespaceRole.Reader on
        // Namespace000 should see Module0000.
        var principal = _fixture.ScopeReaderUsers["Namespace000.Reader"];
        var visible = await ListModules(principal.Id);
        Assert.NotEmpty(visible);
    }

    // ---- GenericModuleChildSecuredRepository (ModuleHook as rep) ----

    [Fact]
    public async Task GenericModuleChild_TopLevelRoles_AreWired()
    {
        var principal = _fixture.ScopeReaderUsers["TopLevel00.Reader"];
        var visible = await ListModuleHooks(principal.Id);
        Assert.NotEmpty(visible);
    }

    [Fact]
    public async Task GenericModuleChild_NamespaceRoles_AreWired()
    {
        var principal = _fixture.ScopeReaderUsers["Namespace000.Reader"];
        var visible = await ListModuleHooks(principal.Id);
        Assert.NotEmpty(visible);
    }

    [Fact]
    public async Task GenericModuleChild_ModuleRoles_AreWired()
    {
        var principal = _fixture.ScopeReaderUsers["Module0000.Reader"];
        var visible = await ListModuleHooks(principal.Id);
        Assert.NotEmpty(visible);
    }

    /// <summary>The Namespaces with nothing above them, which is what a top-level Namespace is.</summary>
    private async Task<List<Views.Metadata.NamespaceMetadata>> ListTopLevelMetadata(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(), _fixture.CreateNamespaceSettings()),
            pp);
        return await repo.ListMetadata(orgId, q => q.Where(n => n.ParentNamespaceId == null));
    }

    private async Task<List<Views.Metadata.NamespaceMetadata>> ListNamespaceMetadata(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(),
                Options.Create(new NamespaceRepositorySettings())),
            pp);
        return await repo.ListMetadata(orgId);
    }

    /// <summary>The Namespaces with nothing above them, which is what a top-level Namespace is.</summary>
    private async Task<List<Entities.Definition.Namespace>> ListTopLevels(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(),
                Options.Create(new NamespaceRepositorySettings())),
            pp);
        return await repo.List(orgId, q => q.Where(n => n.ParentNamespaceId == null));
    }

    private async Task<List<Entities.Definition.Namespace>> ListNamespaces(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new NamespaceSecuredRepository(
            new NamespaceRepository(_dbContext, pp, _fixture.CreateMockBus(),
                Options.Create(new NamespaceRepositorySettings())),
            pp);
        return await repo.List(orgId);
    }

    private async Task<List<Entities.Definition.Module>> ListModules(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new ModuleSecuredRepository(
            new ModuleRepository(_dbContext, pp, _fixture.CreateMockBus(),
                Options.Create(new ModuleRepositorySettings())),
            pp);
        return await repo.List(orgId);
    }

    private async Task<List<Entities.Definition.ModuleHook>> ListModuleHooks(Guid principalId)
    {
        var orgId = _fixture.Organizations["0"].Id;
        var pp = _fixture.CreatePrincipalProvider(principalId, PrincipalDiscriminator.User, orgId);
        var repo = new ModuleHookSecuredRepository(
            new ModuleHookRepository(_dbContext, pp, _fixture.CreateMockBus(),
                Options.Create(new ModuleHookRepositorySettings())),
            pp);
        return await repo.List(orgId);
    }
}
