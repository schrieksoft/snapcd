// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>The dialog behind the Move button of a Namespace: what it says, what it offers and what it refuses.</summary>
public class MoveNamespaceDialogTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task The_dialog_says_what_moves_along_and_offers_neither_the_namespace_nor_anything_below_it_nor_its_parent() => OnTree(async tree =>
    {
        var token = DashboardData.UniqueName("mv");
        var parent = await Data.AddNamespace(name: $"{token}-parent");
        var moving = await Data.AddNamespace(parent, $"{token}-moving");
        var below = await Data.AddNamespace(moving, $"{token}-below");
        await Data.AddModule(below);
        var other = await Data.AddNamespace(name: $"{token}-other");

        await tree.OpenMoveDialog(moving);

        await Expect(tree.Page.GetByTestId("move-summary")).ToContainTextAsync($"{moving.Name} #{moving.Number}");
        await Expect(tree.Page.GetByTestId("move-summary")).ToContainTextAsync("with the 1 Namespace and 1 Module below it");

        await tree.Page.GetByTestId("move-target").FillAsync(token);

        await Expect(tree.OpenOptions).ToHaveCountAsync(1);
        await Expect(tree.OpenOptions).ToHaveTextAsync($"{other.Name} #{other.Number}");
    });

    [Fact]
    public Task A_namespace_with_nothing_below_it_is_described_without_a_count() => OnTree(async tree =>
    {
        var parent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(parent);

        await tree.OpenMoveDialog(moving);

        await Expect(tree.Page.GetByTestId("move-summary")).ToHaveTextAsync($"Moves {moving.Name} #{moving.Number}.");
    });

    [Fact]
    public Task Top_level_is_offered_for_a_nested_namespace_and_moves_it_to_the_top() => OnTree(async tree =>
    {
        var parent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(parent);

        await tree.OpenMoveDialog(moving);
        await tree.Choose("move-target", "Top level");
        await tree.Page.GetByTestId("move-confirm").ClickAsync();

        await Expect(tree.Snackbar.First).ToContainTextAsync("moved to Top level");
        await Expect(tree.Page.GetByTestId("move-confirm")).ToHaveCountAsync(0);
        await using var db = Data.CreateDbContext();
        Assert.Null((await db.Namespaces.SingleAsync(n => n.Id == moving.Id)).ParentNamespaceId);
    });

    [Fact]
    public Task Top_level_is_not_offered_for_a_namespace_that_is_already_there() => OnTree(async tree =>
    {
        var moving = await Data.AddNamespace();
        var other = await Data.AddNamespace();

        await tree.OpenMoveDialog(moving);
        await tree.Page.GetByTestId("move-target").FillAsync(other.Name);
        await Expect(tree.OpenOptions).ToHaveCountAsync(1);
        await tree.Page.GetByTestId("move-target").FillAsync("Top level");

        await Expect(tree.OpenOptions).ToHaveCountAsync(0);
    });

    [Fact]
    public Task A_change_typed_into_the_form_is_not_saved_by_a_move() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(oldParent);

        await tree.OpenNamespace(moving);
        await tree.OpenSection("edit");
        await tree.NamespaceNameField.FillAsync(DashboardData.UniqueName("unsaved"));
        await tree.Page.GetByTestId("namespace-move").ClickAsync();
        await tree.Choose("move-target", newParent.Name);
        await tree.Page.GetByTestId("move-confirm").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("moved");

        await using var db = Data.CreateDbContext();
        var stored = await db.Namespaces.SingleAsync(n => n.Id == moving.Id);
        Assert.Equal(newParent.Id, stored.ParentNamespaceId);
        Assert.Equal(moving.Name, stored.Name);
    });

    [Fact]
    public Task A_move_the_server_refuses_shows_the_reason_and_leaves_the_dialog_open() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(oldParent);
        await Data.AddNamespace(newParent, moving.Name);

        await tree.OpenMoveDialog(moving);
        await tree.Choose("move-target", $"{newParent.Name} #{newParent.Number}");
        await tree.Page.GetByTestId("move-confirm").ClickAsync();

        await Expect(tree.Snackbar.First).ToContainTextAsync("Could not move the Namespace");
        await Expect(tree.Page.GetByTestId("move-confirm")).ToBeEnabledAsync();
        await using var db = Data.CreateDbContext();
        Assert.Equal(oldParent.Id, (await db.Namespaces.SingleAsync(n => n.Id == moving.Id)).ParentNamespaceId);
    });

    [Fact]
    public Task After_a_move_the_namespace_stays_selected_and_its_trail_shows_the_new_parent() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(oldParent);

        await tree.OpenMoveDialog(moving);
        await tree.Choose("move-target", newParent.Name);
        await tree.Page.GetByTestId("move-confirm").ClickAsync();

        await Expect(tree.NamespaceRow(moving)).ToHaveAttributeAsync("data-selected", "true");
        await Expect(tree.ChildrenOf(newParent).GetByTestId($"tree-namespace-{moving.Number}")).ToBeVisibleAsync();
        await Expect(tree.BreadcrumbStep(newParent)).ToBeVisibleAsync();
    });

    [Fact]
    public Task A_save_after_a_move_keeps_the_new_parent() => OnTree(async tree =>
    {
        var oldParent = await Data.AddNamespace();
        var newParent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(oldParent);
        var renamed = DashboardData.UniqueName("after-move");

        await tree.OpenMoveDialog(moving);
        await tree.Choose("move-target", newParent.Name);
        await tree.Page.GetByTestId("move-confirm").ClickAsync();
        await Expect(tree.BreadcrumbStep(newParent)).ToBeVisibleAsync();

        await tree.OpenSection("edit");
        await tree.NamespaceNameField.FillAsync(renamed);
        await tree.Page.GetByTestId("namespace-save").ClickAsync();
        await Expect(tree.PanelTitle).ToContainTextAsync(renamed);

        await using var db = Data.CreateDbContext();
        var saved = await db.Namespaces.AsNoTracking().SingleAsync(n => n.Id == moving.Id);
        Assert.Equal(newParent.Id, saved.ParentNamespaceId);
        Assert.Equal(renamed, saved.Name);
    });
}
