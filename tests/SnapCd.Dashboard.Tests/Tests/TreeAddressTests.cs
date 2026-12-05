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

/// <summary>What an address in the address bar opens in the tree, and what the tree writes back to it.</summary>
public class TreeAddressTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task A_link_to_a_namespace_by_number_highlights_its_row() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);

        await Expect(tree.NamespaceRow(ns)).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_link_to_a_module_opens_the_row_of_its_namespace() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);

        await Expect(tree.NamespaceRow(ns)).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.ModuleRow(ns, module)).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_link_to_a_namespace_four_levels_down_opens_every_row_on_the_way() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);

        await tree.OpenNamespace(chain[3]);

        foreach (var above in chain.Take(3))
            await Expect(tree.NamespaceRow(above)).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(chain[3])).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(chain[3])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_namespace_four_levels_down_can_be_reached_by_opening_rows() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);

        await tree.OpenNamespace(chain[0]);
        await Expect(tree.NamespaceRow(chain[0])).ToHaveAttributeAsync("data-expanded", "true");
        await tree.Expand(chain[1]);
        await tree.Expand(chain[2]);

        await Expect(tree.NamespaceRow(chain[3])).ToBeVisibleAsync();
    });

    [Fact]
    public Task Clicking_a_row_changes_the_address() => OnTree(async tree =>
    {
        var first = await Data.AddNamespace();
        var second = await Data.AddNamespace();

        await tree.OpenNamespace(first);
        await tree.OpenNamespace(second);
        await tree.NamespaceName(second).ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={second.Number}(&|$)"));
    });

    [Fact]
    public Task An_old_link_by_names_lands_on_the_number_form_and_keeps_action_and_job() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace();
        var child = await Data.AddNamespace(top);
        var module = await Data.AddModule(child);
        var job = Guid.NewGuid();

        await tree.Open($"stack={top.Name}&namespace={child.Name}&module={module.Name}&action=Jobs&job={job}");

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={child.Number}&module={module.Name}"));
        await Expect(tree.Page).ToHaveURLAsync(new Regex(@"[?&]action=Jobs(&|$)"));
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]job={job}(&|$)"));
        await Expect(tree.Page).Not.ToHaveURLAsync(new Regex(@"[?&]stack="));
        await Expect(tree.ModuleRow(child, module)).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task An_old_link_whose_names_find_nothing_says_so_and_shows_the_bare_tree() => OnTree(async tree =>
    {
        await tree.Open($"stack={DashboardData.UniqueName("gone")}");

        await Expect(tree.Snackbar).ToContainTextAsync("no longer exists");
        await Expect(tree.Page).ToHaveURLAsync(new Regex(@"/Tree$"));
        await Expect(tree.Tree).ToBeVisibleAsync();
    });
}
