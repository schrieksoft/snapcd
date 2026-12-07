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

/// <summary>What the tree carries besides its rows: the menu entry, the headings and the pager.</summary>
public class TreeShapeTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task The_tree_menu_entry_opens_the_page_and_is_highlighted_on_it() => OnTree(async tree =>
    {
        await tree.Page.GotoAsync("/Dashboard");
        await tree.Page.GetByTestId("nav-Tree").ClickAsync();

        await Expect(tree.Tree).ToBeVisibleAsync();
        await Expect(tree.Page.Locator("[data-testid='nav-Tree'].active, [data-testid='nav-Tree'] .active").First).ToBeVisibleAsync();
    });

    [Fact]
    public Task The_headings_carry_the_create_buttons_and_no_row_can_be_ticked() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        await Data.AddNamespace(ns);
        await Data.AddModule(ns);

        await tree.OpenNamespace(ns);

        await Expect(tree.CreateTopLevel).ToBeVisibleAsync();
        await Expect(tree.CreateNamespaceIn(ns)).ToBeVisibleAsync();
        await Expect(tree.CreateModuleIn(ns)).ToBeVisibleAsync();
        await Expect(tree.Tree.Locator("input[type='checkbox']")).ToHaveCountAsync(0);
    });

    [Fact]
    public Task The_first_rows_listed_are_already_as_many_as_fit() => OnTree(async tree =>
    {
        await AddTopLevels(60);

        await tree.Open();
        await Expect(tree.TopLevelRows.First).ToBeVisibleAsync();
        var first = await tree.TopLevelRows.CountAsync();

        Assert.NotEqual(10, first);
        Assert.Equal(first, await tree.SettledTopLevelRowCount());
    });

    [Fact]
    public Task A_page_turned_by_hand_stays_turned_when_the_window_changes_size() => OnTree(async tree =>
    {
        await AddTopLevels(60);

        await tree.Open();
        await Expect(tree.TopLevelRows.First).ToBeVisibleAsync();
        await tree.TurnToPage(2);
        var rowsBefore = await tree.TopLevelRows.CountAsync();
        await tree.Page.SetViewportSizeAsync(1600, 700);

        await Expect(tree.TopLevelRows).Not.ToHaveCountAsync(rowsBefore);
        await Expect(tree.PageNumber(2)).ToHaveAttributeAsync("data-current", "true");
        await Expect(tree.PageNumber(1)).ToHaveAttributeAsync("data-current", "false");
    });

    [Fact]
    public Task A_namespace_renamed_on_page_two_stays_selected_and_on_screen() => OnTree(async tree =>
    {
        await AddTopLevels(60);

        await tree.Open();
        await tree.SettledTopLevelRowCount();
        await tree.TurnToPage(2);
        await tree.SelectFirstTopLevelRow(Artifacts);
        await tree.OpenSection("edit");
        var renamed = DashboardData.UniqueName("mmm");
        await tree.NamespaceNameField.FillAsync(renamed);
        await tree.Page.GetByTestId("namespace-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");

        var selected = tree.TopLevelRows.And(tree.Page.Locator("[data-selected='true']"));
        await Expect(selected).ToBeVisibleAsync();
        await Expect(selected).ToContainTextAsync(renamed);
    });

    private async Task AddTopLevels(int count)
    {
        var prefix = DashboardData.UniqueName("mmm");
        for (var i = 0; i < count; i++)
            await Data.AddNamespace(name: $"{prefix}-{i:D2}");
    }
}
