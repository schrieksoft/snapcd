// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>Narrowing the tree to one Namespace, and what survives a reload.</summary>
public class TreePinTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task Every_namespace_row_has_the_pin_button_at_every_depth() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);

        await tree.OpenNamespace(chain[3]);

        foreach (var ns in chain)
            await Expect(tree.PinButton(ns)).ToHaveCountAsync(1);
    });

    [Fact]
    public Task Pinning_a_namespace_three_levels_down_shows_the_rows_above_it_and_everything_below() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);
        var besideTheSecond = await Data.AddNamespace(chain[0]);

        await tree.OpenNamespace(chain[3]);
        await Expect(tree.NamespaceRow(besideTheSecond)).ToBeVisibleAsync();
        await tree.Pin(chain[2]);

        await Expect(tree.TopLevelRows).ToHaveCountAsync(1);
        await Expect(tree.NamespaceRow(chain[0])).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(chain[2])).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(chain[3])).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(besideTheSecond)).ToHaveCountAsync(0);
    });

    [Fact]
    public Task The_bar_names_the_pin_and_its_button_brings_the_whole_tree_back() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);

        await tree.OpenNamespace(chain[2]);
        await tree.Pin(chain[2]);
        await Expect(tree.PinLabel).ToHaveTextAsync($"{chain[2].Name} #{chain[2].Number}");
        await Expect(tree.TopLevelRows).ToHaveCountAsync(1);

        await tree.PinClear.ClickAsync();

        await Expect(tree.PinBar).ToHaveCountAsync(0);
        await Expect(tree.TopLevelRows).Not.ToHaveCountAsync(1);
    });

    [Fact]
    public Task The_pin_is_still_there_after_a_reload() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);

        await tree.OpenNamespace(chain[1]);
        await tree.Pin(chain[1]);
        await tree.Page.ReloadAsync();

        await Expect(tree.PinLabel).ToHaveTextAsync($"{chain[1].Name} #{chain[1].Number}");
        await Expect(tree.TopLevelRows).ToHaveCountAsync(1);
        await Expect(tree.NamespaceRow(chain[1])).ToBeVisibleAsync();
    });

    [Fact]
    public Task A_pinned_namespace_that_is_moved_is_shown_in_its_new_place_after_a_reload() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var pinned = await Data.AddNamespace(oldParent);

        await tree.OpenNamespace(pinned);
        await tree.Pin(pinned);
        await Data.MoveNamespace(pinned, newParent);
        await tree.Page.ReloadAsync();

        await Expect(tree.PinBar).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(pinned)).ToBeVisibleAsync();
        await Expect(tree.NamespaceRow(newParent)).ToHaveAttributeAsync("data-expanded", "true");
        await Expect(tree.NamespaceRow(oldParent)).ToHaveCountAsync(0);
    });

    [Fact]
    public Task A_pin_on_a_namespace_that_is_deleted_is_gone_after_a_reload() => OnTree(async tree =>
    {
        var staying = await Data.AddNamespace();
        var pinned = await Data.AddNamespace();

        await tree.OpenNamespace(pinned);
        await tree.Pin(pinned);
        await Data.DeleteNamespace(pinned);
        await tree.Open();

        await Expect(tree.Tree).ToBeVisibleAsync();
        await Expect(tree.PinBar).ToHaveCountAsync(0);
        await Expect(tree.TopLevelRows).Not.ToHaveCountAsync(1);
        await Expect(tree.TopLevelRows).Not.ToHaveCountAsync(0);
    });

    [Fact]
    public Task A_pin_stored_in_a_form_the_tree_does_not_write_is_dropped() => OnTree(async tree =>
    {
        await tree.Open();
        await Expect(tree.Tree).ToBeVisibleAsync();
        await tree.Page.EvaluateAsync("localStorage.setItem('snapcd.tree.pin', 'stack:network/vpc')");
        await tree.Page.ReloadAsync();

        await Expect(tree.Tree).ToBeVisibleAsync();
        await Expect(tree.TopLevelRows).Not.ToHaveCountAsync(0);
        await Expect(tree.PinBar).ToHaveCountAsync(0);
        Assert.Null(await tree.Page.EvaluateAsync<string?>("localStorage.getItem('snapcd.tree.pin')"));
    });
}
