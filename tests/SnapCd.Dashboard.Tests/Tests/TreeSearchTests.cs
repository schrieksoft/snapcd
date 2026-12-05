// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Text.RegularExpressions;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>Searching the tree, at each of its three levels.</summary>
public class TreeSearchTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task Searching_top_level_namespaces_filters_the_top_of_the_tree() => OnTree(async tree =>
    {
        var token = DashboardData.UniqueName("find");
        var first = await Data.AddNamespace(name: $"{token}-a");
        var second = await Data.AddNamespace(name: $"{token}-b");
        var other = await Data.AddNamespace();
        await Data.AddNamespace(other, $"{token}-below");

        await tree.Open();
        await tree.Search("Top-level namespaces", token);

        await Expect(tree.TopLevelRows).ToHaveCountAsync(2);
        await Expect(tree.NamespaceRow(first)).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(second)).ToBeVisibleAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]search={token}(&|$)"));
    });

    [Fact]
    public Task Searching_modules_for_one_four_levels_down_opens_the_path_to_it() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);
        var module = await Data.AddModule(chain[3]);

        await tree.Open();
        await tree.Search("Modules", module.Name);

        await Expect(tree.ModuleRow(chain[3], module)).ToBeVisibleAsync();
        foreach (var ns in chain)
            await Expect(tree.NamespaceRow(ns)).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.TopLevelRows).ToHaveCountAsync(1);
    });

    [Fact]
    public Task The_trail_in_a_module_header_keeps_the_search() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);
        var module = await Data.AddModule(chain[1]);

        await tree.Open($"search={module.Name}&namespace={chain[1].Number}&module={module.Name}");
        await Expect(tree.PanelTitle).ToContainTextAsync(module.Name);
        await tree.BreadcrumbStep(chain[0]).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[0].Number}(&|$)"));
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]search={module.Name}(&|$)"));
        await Expect(tree.SearchTerms).ToContainTextAsync(module.Name);
    });
}
