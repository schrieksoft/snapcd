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
using SnapCd.Server.Core.UI.Dashboard.Components;
using SnapCd.Server.Core.Views;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A Module is addressed as "namespaceNumber/moduleName" at any depth, shown with its Namespace's
/// name, and linked to by that number.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class ModuleAddressTests(Fixture fixture) : IAsyncLifetime
{
    private NestedScenario _scenario = null!;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public void An_address_is_the_namespace_number_and_the_module_name()
    {
        Assert.Equal("1063/vpc", ModuleAddress.Of(1063, "vpc"));
        Assert.Equal((1063, "vpc"), ModuleAddress.Parse("1063/vpc"));
        Assert.Equal("network #1063 / vpc", ModuleAddress.Label("network", 1063, "vpc"));
    }

    [Theory]
    [InlineData("platform/network/vpc")]
    [InlineData("network/vpc")]
    [InlineData("vpc")]
    [InlineData("1063/")]
    [InlineData("/vpc")]
    public void A_name_that_does_not_start_with_a_number_is_not_an_address(string text)
    {
        Assert.Null(ModuleAddress.Parse(text));
    }

    [Fact]
    public void A_link_for_an_address_carries_the_number_and_one_for_three_names_carries_the_names()
    {
        Assert.Equal("/Tree?namespace=1063&module=vpc", HierarchyRoute.ForDisplayName("1063/vpc"));
        Assert.Equal("/Tree?namespace=1063&module=vpc&action=Jobs", HierarchyRoute.ForDisplayName("1063/vpc", "action=Jobs"));
        Assert.Equal("/Tree?stack=platform&namespace=network&module=vpc", HierarchyRoute.ForDisplayName("platform/network/vpc"));
    }

    [Fact]
    public async Task A_dependency_three_levels_down_is_addressed_by_number_and_found_under_every_namespace_above_it()
    {
        var top = await _scenario.AddNamespace();
        var middle = await _scenario.AddNamespace(top.Id);
        var bottom = await _scenario.AddNamespace(middle.Id);
        var elsewhere = await _scenario.AddNamespace();
        var producer = await _scenario.AddModule(elsewhere.Id);
        var consumer = await _scenario.AddModule(bottom.Id);

        await using (var db = fixture.CreateDbContext())
        {
            db.Add(new DependsOnModule
            {
                Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = consumer.Id, DependsOnModuleId = producer.Id
            });
            await db.SaveChangesAsync();
        }

        var graph = new DependencyGraphService(fixture.CreateDbContext());

        var underTop = Assert.Single(await graph.ListForDefinedUnder(top.Id), d => d.DefinedModuleId == consumer.Id);
        Assert.Equal(ModuleAddress.Of(bottom.Number, consumer.Name), underTop.DefinedDisplayName);
        Assert.Equal(ModuleAddress.Label(bottom.Name, bottom.Number, consumer.Name), underTop.DefinedLabel);
        Assert.Equal(ModuleAddress.Of(elsewhere.Number, producer.Name), underTop.ReferencedDisplayName);

        Assert.Contains(await graph.ListForDefinedUnder(bottom.Id), d => d.DefinedModuleId == consumer.Id);
        Assert.DoesNotContain(await graph.ListForDefinedUnder(elsewhere.Id), d => d.DefinedModuleId == consumer.Id);
        Assert.Contains(await graph.ListForReferencedUnder(elsewhere.Id), d => d.DefinedModuleId == consumer.Id);

        var state = await graph.GetModuleStateAsync(consumer.Id);
        Assert.Equal(ModuleAddress.Of(bottom.Number, consumer.Name), state!.DisplayName);
        Assert.Equal(bottom.Number, state.NamespaceNumber);
    }

    [Fact]
    public async Task The_graph_of_a_namespace_reaches_the_namespaces_below_it_where_asked_and_the_modules_they_depend_on_anywhere()
    {
        var top = await _scenario.AddNamespace();
        var middle = await _scenario.AddNamespace(top.Id);
        var bottom = await _scenario.AddNamespace(middle.Id);
        var elsewhere = await _scenario.AddNamespace();
        var producer = await _scenario.AddModule(elsewhere.Id);
        var consumer = await _scenario.AddModule(bottom.Id);

        await using (var db = fixture.CreateDbContext())
        {
            db.Add(new DependsOnModule
            {
                Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = consumer.Id, DependsOnModuleId = producer.Id
            });
            await db.SaveChangesAsync();
        }

        using var apply = new ApplyModuleGraphService(fixture.CreateDbContext());
        using var destroy = new DestroyModuleGraphService(fixture.CreateDbContext());

        var withBelow = await apply.BuildNamespaceApplyGraphAsync(top.Id, top.Name, includeBelow: true);
        Assert.Equal(new[] { top.Id, middle.Id, bottom.Id }.Order(), withBelow.ScopeNamespaceIds.Order());
        Assert.Equal(new[] { producer.Id, consumer.Id }.Order(), withBelow.NodeStates.Select(n => n.ModuleId).Order());

        var alone = await apply.BuildNamespaceApplyGraphAsync(top.Id, top.Name);
        Assert.Equal([top.Id], alone.ScopeNamespaceIds);
        Assert.Empty(alone.NodeStates);

        var destroyed = await destroy.BuildNamespaceDestroyGraphAsync(top.Id, top.Name, includeBelow: true);
        Assert.Equal(new[] { producer.Id, consumer.Id }.Order(), destroyed.NodeStates.Select(n => n.ModuleId).Order());
    }
}
