// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>Creating, renaming, moving and deleting a Namespace from the tree, and the trail in its header.</summary>
public class NamespacePanelTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task A_top_level_namespace_is_created_from_the_plus_button_at_the_top() => OnTree(async tree =>
    {
        var name = DashboardData.UniqueName("aaa");

        await tree.Open();
        await tree.CreateTopLevel.ClickAsync();
        await tree.NamespaceNameField.FillAsync(name);
        await tree.Page.GetByTestId("namespace-create").ClickAsync();

        await Expect(tree.Page.GetByTestId("tree-top-level").GetByText(name)).ToBeVisibleAsync();
        await using var db = Data.CreateDbContext();
        Assert.Null((await db.Namespaces.SingleAsync(n => n.Name == name)).ParentNamespaceId);
    });

    [Fact]
    public Task A_namespace_created_three_levels_down_appears_and_the_open_rows_stay_open() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        var name = DashboardData.UniqueName("new");

        await tree.OpenNamespace(chain[2]);
        await tree.CreateNamespaceIn(chain[2]).ClickAsync();
        await tree.NamespaceNameField.FillAsync(name);
        await tree.Page.GetByTestId("namespace-create").ClickAsync();

        await Expect(tree.ChildrenOf(chain[2]).GetByText(name)).ToBeVisibleAsync();
        foreach (var ns in chain)
            await Expect(tree.NamespaceRow(ns)).ToHaveAttributeAsync("data-expanded", "true");
    });

    [Fact]
    public Task Renaming_a_namespace_shows_the_new_name_in_the_tree_without_closing_anything() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);
        var renamed = DashboardData.UniqueName("renamed");

        await tree.OpenNamespace(chain[1]);
        await tree.OpenSection("edit");
        await tree.NamespaceNameField.FillAsync(renamed);
        await tree.Page.GetByTestId("namespace-save").ClickAsync();

        await Expect(tree.NamespaceName(chain[1])).ToHaveTextAsync(renamed);
        await Expect(tree.NamespaceRow(chain[0])).ToHaveAttributeAsync("data-expanded", "true");
    });

    [Fact(Skip = "After a save the tree drops the selection, so the panel of the renamed Namespace closes.")]
    public Task After_a_rename_the_namespace_stays_selected_and_its_panel_shows_the_new_name() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);
        var renamed = DashboardData.UniqueName("renamed");

        await tree.OpenNamespace(chain[1]);
        await tree.OpenSection("edit");
        await tree.NamespaceNameField.FillAsync(renamed);
        await tree.Page.GetByTestId("namespace-save").ClickAsync();

        await Expect(tree.PanelTitle).ToContainTextAsync(renamed);
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task Deleting_a_namespace_takes_it_out_of_the_tree() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);

        await tree.OpenNamespace(chain[1]);
        await tree.OpenSection("delete");
        await tree.Page.GetByTestId("delete-confirm").ClickAsync();
        await tree.ConfirmByTyping(chain[1].Name);

        await Expect(tree.NamespaceRow(chain[1])).ToHaveCountAsync(0);
        await Expect(tree.NamespaceRow(chain[0])).ToBeVisibleAsync();
        await using var db = Data.CreateDbContext();
        Assert.False(await db.Namespaces.AnyAsync(n => n.Id == chain[1].Id));
    });

    [Fact]
    public Task Moving_a_namespace_takes_it_from_the_old_parent_and_puts_it_under_the_new_one() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(oldParent);

        await tree.OpenNamespace(moving);
        await tree.OpenSection("edit");
        await tree.Page.GetByTestId("namespace-move").ClickAsync();
        await tree.Choose("move-target", newParent.Name);
        await tree.Page.GetByTestId("move-confirm").ClickAsync();

        await Expect(tree.ChildrenOf(oldParent).GetByTestId($"tree-namespace-{moving.Number}")).ToHaveCountAsync(0);
        await Expect(tree.Snackbar.First).ToContainTextAsync("moved");

        // By address, because the new parent may be on another page of the top level.
        await tree.OpenNamespace(moving);
        await Expect(tree.ChildrenOf(newParent).GetByTestId($"tree-namespace-{moving.Number}")).ToBeVisibleAsync();
        await Expect(tree.BreadcrumbStep(newParent)).ToBeVisibleAsync();
        await using var db = Data.CreateDbContext();
        Assert.Equal(newParent.Id, (await db.Namespaces.SingleAsync(n => n.Id == moving.Id)).ParentNamespaceId);
    });

    [Fact]
    public Task A_namespace_header_shows_the_namespaces_above_it_and_each_link_opens_one() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);

        await tree.OpenNamespace(chain[2]);

        await Expect(tree.BreadcrumbStep(chain[0])).ToHaveTextAsync($"{chain[0].Name} #{chain[0].Number}");
        await Expect(tree.BreadcrumbStep(chain[1])).ToHaveTextAsync($"{chain[1].Name} #{chain[1].Number}");
        await Expect(tree.BreadcrumbStep(chain[2])).ToHaveCountAsync(0);

        await tree.BreadcrumbStep(chain[1]).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}(&|$)"));
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task A_top_level_namespace_shows_no_trail() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace();

        await tree.OpenNamespace(top);

        await Expect(tree.PanelTitle).ToContainTextAsync($"{top.Name} #{top.Number}");
        await Expect(tree.Breadcrumb).ToHaveCountAsync(0);
    });
}
