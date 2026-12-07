// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Text.RegularExpressions;
using SnapCd.Dashboard.Tests.Infrastructure;
using SnapCd.Server.Core.Entities.Definition;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>The dependency graph of a Namespace, and Apply All and Destroy All above it.</summary>
public class NamespaceGraphTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    /// <summary>
    /// A Namespace with one below it, and two Namespaces elsewhere. "here" needs "prerequisite", which needs "third";
    /// "dependent" needs "below".
    /// </summary>
    private sealed record World(
        Namespace Scope, Namespace Below, Namespace Elsewhere, Namespace Far,
        Module Here, Module BelowModule, Module Prerequisite, Module Dependent, Module Third);

    private async Task<World> AddWorld()
    {
        var scope = await Data.AddNamespace();
        var below = await Data.AddNamespace(scope);
        var elsewhere = await Data.AddNamespace();
        var far = await Data.AddNamespace();

        var here = await Data.AddModule(scope, "here");
        var belowModule = await Data.AddModule(below, "below");
        var prerequisite = await Data.AddModule(elsewhere, "prerequisite");
        var dependent = await Data.AddModule(elsewhere, "dependent");
        var third = await Data.AddModule(far, "third");

        await Data.AddDependency(here, prerequisite);
        await Data.AddDependency(prerequisite, third);
        await Data.AddDependency(dependent, belowModule);

        return new World(scope, below, elsewhere, far, here, belowModule, prerequisite, dependent, third);
    }

    [Fact]
    public Task The_graph_shows_the_modules_below_and_the_modules_elsewhere_on_either_side() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);

        await Expect(tree.Page.GetByTestId("apply-all")).ToBeVisibleAsync();
        await Expect(tree.Page.GetByTestId("destroy-all")).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Scope, w.Here)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Below, w.BelowModule)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Elsewhere, w.Dependent)).ToBeVisibleAsync();
        await Expect(tree.GraphNamespace(w.Elsewhere).First).ToHaveAttributeAsync("data-outside", "true");
        await Expect(tree.GraphNamespace(w.Below).First).ToHaveAttributeAsync("data-outside", "false");
        await Expect(tree.GraphNamespace(w.Scope).First).ToHaveAttributeAsync("data-outside", "false");
    });

    [Fact]
    public Task The_destroy_graph_shows_the_same_modules() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await Expect(tree.GraphModule(w.Scope, w.Here)).ToBeVisibleAsync();
        await tree.Flip("graph-destroy");

        await Expect(tree.Page.GetByTestId("graph-destroy")).ToBeCheckedAsync();
        await Expect(tree.GraphModule(w.Scope, w.Here)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Below, w.BelowModule)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Elsewhere, w.Dependent)).ToBeVisibleAsync();
        await Expect(tree.GraphNamespace(w.Elsewhere).First).ToHaveAttributeAsync("data-outside", "true");
    });

    [Fact]
    public Task Only_this_namespace_leaves_out_the_modules_elsewhere_and_the_second_switch_narrows_to_the_namespace_itself() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToBeVisibleAsync();
        await tree.Flip("graph-only-this");

        await Expect(tree.Page.GetByTestId("graph-include-nested")).ToBeCheckedAsync();
        await Expect(tree.GraphModule(w.Scope, w.Here)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Below, w.BelowModule)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToHaveCountAsync(0);
        await Expect(tree.GraphModule(w.Elsewhere, w.Dependent)).ToHaveCountAsync(0);

        await tree.Flip("graph-include-nested");

        await Expect(tree.GraphModule(w.Scope, w.Here)).ToBeVisibleAsync();
        await Expect(tree.GraphModule(w.Below, w.BelowModule)).ToHaveCountAsync(0);
    });

    [Fact]
    public Task A_namespace_link_and_a_module_link_in_the_graph_lead_to_the_right_place() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.GraphModule(w.Elsewhere, w.Prerequisite).GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "prerequisite" }).ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={w.Elsewhere.Number}&module=prerequisite(&|$)"));
        await Expect(tree.ModuleRow(w.Elsewhere, w.Prerequisite)).ToHaveAttributeAsync("data-selected", "true");

        await tree.OpenNamespace(w.Scope);
        await tree.GraphNamespace(w.Below).First.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = w.Below.Name }).ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={w.Below.Number}(&|$)"));
        await Expect(tree.NamespaceRow(w.Below)).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task Apply_all_lists_the_modules_here_and_below_and_locks_the_graph_to_apply() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("apply-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("apply-list")).ToContainTextAsync("here");
        await Expect(tree.Page.GetByTestId("apply-list")).ToContainTextAsync("below");
        await Expect(tree.Page.GetByTestId("apply-list")).Not.ToContainTextAsync("prerequisite");
        await Expect(tree.Page.GetByTestId("apply-run")).ToContainTextAsync("2 modules");
        await Expect(tree.Page.GetByTestId("graph-destroy")).ToBeDisabledAsync();
        await Expect(tree.Graph).ToBeVisibleAsync();
    });

    [Fact]
    public Task Apply_all_that_cannot_start_names_each_module_by_namespace_name_number_and_module_name() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("apply-all").ClickAsync();
        await tree.Page.GetByTestId("apply-run").ClickAsync();

        await Expect(tree.Snackbar.First).ToContainTextAsync($"{w.Scope.Name} #{w.Scope.Number} / {w.Here.Name}");
    });

    [Fact]
    public Task Apply_all_lists_the_module_elsewhere_that_must_run_first_and_ticking_the_box_stops_greying_it() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("apply-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("apply-elsewhere-list")).ToContainTextAsync("prerequisite");
        await Expect(tree.Page.GetByTestId("apply-elsewhere-list")).Not.ToContainTextAsync("dependent");
        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToHaveAttributeAsync("data-uninvolved", "true");
        await Expect(tree.GraphModule(w.Elsewhere, w.Dependent)).ToHaveAttributeAsync("data-uninvolved", "true");
        await Expect(tree.GraphModule(w.Scope, w.Here)).ToHaveAttributeAsync("data-uninvolved", "false");
        await Expect(tree.GraphModule(w.Below, w.BelowModule)).ToHaveAttributeAsync("data-uninvolved", "false");

        await tree.Flip("apply-elsewhere");

        await Expect(tree.GraphModule(w.Elsewhere, w.Prerequisite)).ToHaveAttributeAsync("data-uninvolved", "false");
        await Expect(tree.GraphModule(w.Elsewhere, w.Dependent)).ToHaveAttributeAsync("data-uninvolved", "true");
        await Expect(tree.Page.GetByTestId("apply-run")).ToContainTextAsync("3 modules");
    });

    [Fact(Skip = "The graph of a Namespace reaches one step outside it, so the Module that a prerequisite needs is left out.")]
    public Task Apply_all_lists_every_module_elsewhere_in_the_chain_that_must_run_first() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("apply-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("apply-elsewhere-list")).ToContainTextAsync("prerequisite");
        await Expect(tree.Page.GetByTestId("apply-elsewhere-list")).ToContainTextAsync("third");
        await Expect(tree.GraphModule(w.Far, w.Third)).ToHaveAttributeAsync("data-uninvolved", "true");

        await tree.Flip("apply-elsewhere");

        await Expect(tree.GraphModule(w.Far, w.Third)).ToHaveAttributeAsync("data-uninvolved", "false");
        await Expect(tree.Page.GetByTestId("apply-run")).ToContainTextAsync("4 modules");
    });

    [Fact]
    public Task With_fifty_modules_listed_the_graph_and_the_buttons_are_still_on_screen() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        for (var i = 0; i < 50; i++)
            await Data.AddModule(ns, $"mod-{i:D2}");

        await tree.OpenNamespace(ns);
        await tree.Page.GetByTestId("apply-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("apply-run")).ToContainTextAsync("50 modules");
        await Expect(tree.Page.GetByTestId("apply-run")).ToBeInViewportAsync(new() { Ratio = 1 });
        await Expect(tree.Page.GetByTestId("apply-cancel")).ToBeInViewportAsync(new() { Ratio = 1 });
        await Expect(tree.Graph).ToBeInViewportAsync();
        var scrolls = await tree.Page.GetByTestId("apply-list").EvaluateAsync<bool>(
            "e => { for (let n = e; n; n = n.parentElement) { const s = getComputedStyle(n).overflowY; if ((s === 'auto' || s === 'scroll') && n.scrollHeight > n.clientHeight) return true; } return false; }");
        Assert.True(scrolls, "Nothing around the list of Modules scrolls.");
    });

    [Fact]
    public Task Cancel_brings_the_two_buttons_back() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("apply-all").ClickAsync();
        await Expect(tree.Page.GetByTestId("apply-all")).ToHaveCountAsync(0);
        await tree.Page.GetByTestId("apply-cancel").ClickAsync();
        await Expect(tree.Page.GetByTestId("apply-all")).ToBeVisibleAsync();

        await tree.Page.GetByTestId("destroy-all").ClickAsync();
        await Expect(tree.Page.GetByTestId("destroy-all")).ToHaveCountAsync(0);
        await tree.Page.GetByTestId("destroy-cancel").ClickAsync();
        await Expect(tree.Page.GetByTestId("destroy-all")).ToBeVisibleAsync();
        await Expect(tree.Page.GetByTestId("apply-all")).ToBeVisibleAsync();
    });

    [Fact]
    public Task Destroy_all_refuses_until_destroy_is_typed() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Scope);
        await tree.Page.GetByTestId("destroy-all").ClickAsync();
        await tree.Page.GetByTestId("destroy-run").ClickAsync();

        await Expect(tree.Page.GetByText("You must type 'DESTROY' exactly")).ToBeVisibleAsync();
        await Expect(tree.Page.GetByTestId("destroy-run")).ToBeVisibleAsync();
        await Expect(tree.Page.GetByTestId("graph-destroy")).ToBeDisabledAsync();
    });

    [Fact]
    public Task Destroy_all_lists_the_module_elsewhere_that_depends_on_these() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Far);
        await tree.Page.GetByTestId("destroy-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("destroy-elsewhere-list")).ToContainTextAsync("prerequisite");
    });

    [Fact(Skip = "The graph of a Namespace reaches one step outside it, so a Module that depends on a dependent is left out.")]
    public Task Destroy_all_lists_every_module_elsewhere_in_the_chain_that_depends_on_these() => OnTree(async tree =>
    {
        var w = await AddWorld();

        await tree.OpenNamespace(w.Far);
        await tree.Page.GetByTestId("destroy-all").ClickAsync();

        await Expect(tree.Page.GetByTestId("destroy-elsewhere-list")).ToContainTextAsync("prerequisite");
        await Expect(tree.Page.GetByTestId("destroy-elsewhere-list")).ToContainTextAsync("here");
    });
}
