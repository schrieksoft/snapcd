// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Services.Nonsecured.DependencyGraph;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// The graph of a Namespace follows a chain of dependencies to its end: everything that has to run
/// first for an apply, and everything that depends on its Modules for a destroy.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class NamespaceGraphChainTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task The_apply_graph_holds_what_a_prerequisite_elsewhere_needs_in_turn()
    {
        var w = await AddChain();

        using var apply = new ApplyModuleGraphService(fixture.CreateDbContext());
        var graph = await apply.BuildNamespaceApplyGraphAsync(w.First.Id, w.First.Name, includeBelow: true);

        Assert.Equal(new[] { w.Here.Id, w.Prerequisite.Id, w.Third.Id }.Order(), graph.NodeStates.Select(n => n.ModuleId).Order());
        Assert.Equal(new[] { w.Prerequisite.Id, w.Third.Id }.Order(), graph.ModulesElsewhereThatRunFirst().Select(n => n.ModuleId).Order());
    }

    [Fact]
    public async Task The_destroy_graph_holds_what_depends_on_a_dependent_elsewhere_in_turn()
    {
        var w = await AddChain();

        using var destroy = new DestroyModuleGraphService(fixture.CreateDbContext());
        var graph = await destroy.BuildNamespaceDestroyGraphAsync(w.Last.Id, w.Last.Name, includeBelow: true);

        Assert.Equal(new[] { w.Here.Id, w.Prerequisite.Id, w.Third.Id }.Order(), graph.NodeStates.Select(n => n.ModuleId).Order());
    }

    [Fact]
    public async Task The_graphs_of_a_module_follow_the_chain_to_its_end()
    {
        var w = await AddChain();
        var all = new[] { w.Here.Id, w.Prerequisite.Id, w.Third.Id }.Order();

        using var apply = new ApplyModuleGraphService(fixture.CreateDbContext());
        using var destroy = new DestroyModuleGraphService(fixture.CreateDbContext());

        var applied = await apply.BuildModuleApplyGraphAsync(w.Here.Id, w.Here.Name);
        var destroyed = await destroy.BuildModuleDestroyGraphAsync(w.Third.Id, w.Third.Name);

        Assert.Equal(all, applied.NodeStates.Select(n => n.ModuleId).Order());
        Assert.Equal(all, destroyed.NodeStates.Select(n => n.ModuleId).Order());
    }

    private sealed record Chain(Namespace First, Namespace Last, Module Here, Module Prerequisite, Module Third);

    /// <summary>Three Namespaces, each with one Module: here needs prerequisite, which needs third.</summary>
    private async Task<Chain> AddChain()
    {
        var first = await _scenario.AddNamespace();
        var middle = await _scenario.AddNamespace();
        var last = await _scenario.AddNamespace();
        var here = await _scenario.AddModule(first.Id);
        var prerequisite = await _scenario.AddModule(middle.Id);
        var third = await _scenario.AddModule(last.Id);

        await using var db = fixture.CreateDbContext();
        db.Add(new DependsOnModule { Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = here.Id, DependsOnModuleId = prerequisite.Id });
        db.Add(new DependsOnModule { Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = prerequisite.Id, DependsOnModuleId = third.Id });
        await db.SaveChangesAsync();

        return new Chain(first, last, here, prerequisite, third);
    }
}
