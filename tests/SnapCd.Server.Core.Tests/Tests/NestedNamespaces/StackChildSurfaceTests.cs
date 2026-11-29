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
using SnapCd.Contracts.Dto.AgentStackSupplies;
using SnapCd.Contracts.Dto.IntegrationEvents;
using SnapCd.Contracts.Dto.IntegrationStackSupplies;
using SnapCd.Contracts.Dto.Missions;
using SnapCd.Contracts.Dto.RunnerStackSupplies;
using SnapCd.Contracts.Dto.Secrets.Scoped;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.AgentSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.RunnerSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured.Secrets;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Repositories.Organizations.Secured.AgentSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Secured.IntegrationSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RunnerSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Secured.Secrets.Scoped;
using SnapCd.Server.Core.Services.Interfaces.PrincipalProvider;
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Services.Secured.Crud.Secrets.Scoped;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// What belonged to a Stack is read and written as rows of the root Namespace of that id, through
/// the Stack surface and in its shapes.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class StackChildSurfaceTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;
    private IPrincipalProvider _owner = null!;
    private Guid _org;
    private StackReadDto _stack = null!;
    private Namespace _child = null!;

    public async Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _owner = _scenario.Owner();
        _org = _scenario.OrganizationId;

        using var stacks = new StackService(_scenario.NamespaceRepositoryFor(
            fixture.OrganizationPrincipals["0"][OrganizationRole.Owner].DirectUser.Id));
        _stack = await stacks.Create(new StackCreateDto { Name = $"nested_{Guid.NewGuid():N}" }, _org);
        _scenario.TrackId(_stack.Id);
        _child = await _scenario.AddNamespace("00", _stack.Id);
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task A_runner_supplied_to_a_stack_is_an_inherited_supply_on_its_root()
    {
        var runner = await _scenario.AddRunner();
        using var service = Runners();

        var created = await service.Create(new RunnerStackSupplyCreateDto { StackId = _stack.Id, RunnerId = runner.Id }, _org);

        await using var db = fixture.CreateDbContext();
        var row = await db.RunnerNamespaceSupplies.SingleAsync(s => s.Id == created.Id);
        Assert.Equal(_stack.Id, row.NamespaceId);
        Assert.True(row.InheritedByDescendants);

        Assert.Equal(_stack.Id, created.StackId);
        Assert.Equal(runner.Id, (await service.Get(created.Id, _org)).RunnerId);
        Assert.Contains(await service.List(_org), s => s.Id == created.Id);
        Assert.Contains(await service.ListMetadata(_org), s => s.Id == created.Id && s.StackId == _stack.Id);
        Assert.Equal(runner.Id, (await service.GetMetadata(created.Id, _org)).RunnerId);

        await service.Delete(created.Id, _org);
        Assert.False(await db.RunnerNamespaceSupplies.AnyAsync(s => s.Id == created.Id));
    }

    [Fact]
    public async Task A_supply_is_not_created_on_a_namespace_that_is_not_a_root()
    {
        var runner = await _scenario.AddRunner();
        using var service = Runners();

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            service.Create(new RunnerStackSupplyCreateDto { StackId = _child.Id, RunnerId = runner.Id }, _org));
    }

    [Fact]
    public async Task A_supply_on_a_namespace_that_is_not_a_root_is_not_a_stack_supply()
    {
        var runner = await _scenario.AddRunner();
        var onChild = Guid.NewGuid();

        await using (var db = fixture.CreateDbContext())
        {
            db.RunnerNamespaceSupplies.Add(new()
            {
                Id = onChild, OrganizationId = _org, RunnerId = runner.Id, NamespaceId = _child.Id, InheritedByDescendants = true
            });
            await db.SaveChangesAsync();
        }

        using var service = Runners();

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Get(onChild, _org));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.GetMetadata(onChild, _org));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.Delete(onChild, _org));
        Assert.DoesNotContain(await service.List(_org), s => s.Id == onChild);
        Assert.DoesNotContain(await service.ListMetadata(_org), s => s.Id == onChild);
    }

    [Fact]
    public async Task An_agent_and_an_integration_supplied_to_a_stack_are_inherited_supplies_on_its_root()
    {
        using var agents = new AgentStackSupplyService(new AgentNamespaceSupplySecuredRepository(
            new AgentNamespaceSupplyRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
                Options.Create(new AgentNamespaceSupplyRepositorySettings())), _owner));
        using var integrations = new IntegrationStackSupplyService(new IntegrationNamespaceSupplySecuredRepository(
            new IntegrationNamespaceSupplyRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
                Options.Create(new IntegrationNamespaceSupplyRepositorySettings())), _owner));

        var agent = await agents.Create(
            new AgentStackSupplyCreateDto { StackId = _stack.Id, AgentId = fixture.Agents["0"].Id }, _org);
        var integration = await integrations.Create(
            new IntegrationStackSupplyCreateDto { StackId = _stack.Id, IntegrationId = fixture.Integrations["Unsupplied"].Id }, _org);

        await using var db = fixture.CreateDbContext();
        Assert.True((await db.AgentNamespaceSupplies.SingleAsync(s => s.Id == agent.Id)).InheritedByDescendants);
        Assert.True((await db.IntegrationNamespaceSupplies.SingleAsync(s => s.Id == integration.Id)).InheritedByDescendants);
        Assert.Equal(_stack.Id, (await agents.Get(agent.Id, _org)).StackId);
        Assert.Equal(_stack.Id, (await integrations.Get(integration.Id, _org)).StackId);
    }

    [Fact]
    public async Task A_stack_mission_is_a_mission_on_its_root()
    {
        using var service = new StackMissionService(new NamespaceMissionSecuredRepository(
            new NamespaceMissionRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
                Options.Create(new NamespaceMissionRepositorySettings())), _owner));
        var agentId = fixture.Agents["0"].Id;

        var created = await service.Create(
            new StackMissionCreateDto { StackId = _stack.Id, AgentId = agentId, MissionType = MissionType.AutoDiagnose }, _org);

        await using var db = fixture.CreateDbContext();
        Assert.Equal(_stack.Id, (await db.NamespaceMissions.SingleAsync(m => m.Id == created.Id)).NamespaceId);
        Assert.Contains(await service.ListByStack(_stack.Id, _org), m => m.Id == created.Id);
        Assert.Contains(await service.ListByAgent(agentId, _org), m => m.Id == created.Id);

        var updated = await service.Update(
            new StackMissionUpdateDto { Id = created.Id, StackId = _stack.Id, AgentId = agentId, MissionType = MissionType.AutoDiagnose, IsDisabled = true },
            created.Id, _org);
        Assert.True(updated.IsDisabled);
    }

    [Fact]
    public async Task A_stack_integration_event_is_an_event_on_its_root()
    {
        using var service = new StackIntegrationEventService(new NamespaceIntegrationEventSecuredRepository(
            new NamespaceIntegrationEventRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
                Options.Create(new NamespaceIntegrationEventRepositorySettings())), _owner));
        var integrationId = fixture.Integrations["Unsupplied"].Id;

        var created = await service.Create(
            new StackIntegrationEventCreateDto { StackId = _stack.Id, IntegrationId = integrationId, Trigger = Enum.GetValues<IntegrationTrigger>()[0] },
            _org);

        await using var db = fixture.CreateDbContext();
        Assert.Equal(_stack.Id, (await db.NamespaceIntegrationEvents.SingleAsync(e => e.Id == created.Id)).NamespaceId);
        Assert.Contains(await service.ListByStack(_stack.Id, _org), e => e.Id == created.Id);
        Assert.Contains(await service.ListByIntegration(integrationId, _org), e => e.Id == created.Id);
    }

    [Fact]
    public async Task A_stack_secret_is_a_secret_of_its_root_and_is_found_by_name()
    {
        using var service = new StackSecretService(new NamespaceSecretSecuredRepository(
            new NamespaceSecretRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
                Options.Create(new NamespaceSecretRepositorySettings())), _owner));
        var name = $"nested_{Guid.NewGuid():N}";

        var created = await service.Create(new StackSecretDto { StackId = _stack.Id, Name = name }, _org);

        await using var db = fixture.CreateDbContext();
        Assert.Equal(_stack.Id, (await db.NamespaceSecrets.SingleAsync(s => s.Id == created.Id)).NamespaceId);
        Assert.Equal(created.Id, (await service.GetByName(name, _org)).Id);
        Assert.Equal(_stack.Id, (await service.GetMetadataByName(name, _org)).StackId);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.GetByName("no_such_secret", _org));
    }

    private RunnerStackSupplyService Runners() => new(new RunnerNamespaceSupplySecuredRepository(
        new RunnerNamespaceSupplyRepository(fixture.CreateDbContext(), _owner, fixture.CreateMockBus(),
            Options.Create(new RunnerNamespaceSupplyRepositorySettings())), _owner));
}
