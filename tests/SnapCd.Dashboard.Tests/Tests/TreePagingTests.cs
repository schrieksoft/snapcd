// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Dashboard.Tests.Infrastructure;
using SnapCd.Server.Core.Entities.Definition;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>Levels with more rows than the tree shows at once.</summary>
public class TreePagingTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    private const int FirstBatch = 20;

    [Fact]
    public Task Show_more_adds_namespaces_without_closing_the_open_ones() => OnTree(async tree =>
    {
        var parent = await Data.AddNamespace();
        var children = await AddChildren(parent, FirstBatch + 5);
        var grandchild = await Data.AddNamespace(children[0]);

        await tree.OpenNamespace(grandchild);
        await Expect(tree.NamespaceRow(children[FirstBatch - 1])).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(children[FirstBatch])).ToHaveCountAsync(0);

        await tree.MoreNamespaces(parent).ClickAsync();

        await Expect(tree.NamespaceRow(children[^1])).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(children[0])).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(grandchild)).ToBeVisibleAsync();
        await Expect(tree.MoreNamespaces(parent)).ToHaveCountAsync(0);
    });

    [Fact]
    public Task Show_more_adds_modules() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var modules = new List<Module>();
        for (var i = 0; i < FirstBatch + 5; i++)
            modules.Add(await Data.AddModule(ns, $"mod-{i:D2}"));

        await tree.OpenModule(ns, modules[0]);
        await Expect(tree.ModuleRow(ns, modules[FirstBatch - 1])).ToBeVisibleAsync();
        await Expect(tree.ModuleRow(ns, modules[FirstBatch])).ToHaveCountAsync(0);

        await tree.MoreModules(ns).ClickAsync();

        await Expect(tree.ModuleRow(ns, modules[^1])).ToBeVisibleAsync();
        await Expect(tree.MoreModules(ns)).ToHaveCountAsync(0);
    });

    [Fact]
    public Task A_link_to_a_namespace_past_the_first_batch_shows_it() => OnTree(async tree =>
    {
        var parent = await Data.AddNamespace();
        var children = await AddChildren(parent, FirstBatch + 5);

        await tree.OpenNamespace(children[^1]);

        await Expect(tree.NamespaceRow(children[^1])).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(children[^1])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_link_to_a_module_past_the_first_batch_shows_it() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        Module last = null!;
        for (var i = 0; i < FirstBatch + 5; i++)
            last = await Data.AddModule(ns, $"mod-{i:D2}");

        await tree.OpenModule(ns, last);

        await Expect(tree.ModuleRow(ns, last)).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_link_to_a_top_level_namespace_on_a_later_page_turns_to_that_page() => OnTree(async tree =>
    {
        Namespace last = null!;
        var prefix = DashboardData.UniqueName("zzz");
        for (var i = 0; i < 40; i++)
            last = await Data.AddNamespace(name: $"{prefix}-{i:D2}");

        await tree.OpenNamespace(last);

        await Expect(tree.NamespaceRow(last)).ToHaveAttributeAsync("data-selected", "true");
        await Expect(tree.Pager.Locator("[data-current='true']")).Not.ToHaveTextAsync("1");
    });

    private async Task<List<Namespace>> AddChildren(Namespace parent, int count)
    {
        var prefix = DashboardData.UniqueName("child");
        var children = new List<Namespace>();
        for (var i = 0; i < count; i++)
            children.Add(await Data.AddNamespace(parent, $"{prefix}-{i:D2}"));
        return children;
    }
}
