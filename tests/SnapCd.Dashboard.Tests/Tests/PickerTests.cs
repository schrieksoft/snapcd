// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using SnapCd.Dashboard.Tests.Infrastructure;
using SnapCd.Server.Core.Entities.Definition;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>The fields that search for a Module as you type.</summary>
public class PickerTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task The_dependency_picker_finds_a_module_elsewhere_in_the_tree_and_saves_the_dependency() => OnTree(async tree =>
    {
        var (one, target, two, source) = await AddTwoModulesInOneTree();

        await tree.OpenModule(two, source);
        await tree.OpenSection("edit");
        var part = tree.FormPart("Depends on Modules");
        await part.Locator("> .mud-expand-panel-header").ClickAsync();
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Add New" }).ClickAsync();
        var picker = part.GetByLabel("Depends On Module");
        await picker.FillAsync(target.Name);

        await Expect(tree.OpenOptions).ToHaveCountAsync(1);
        await Expect(tree.OpenOptions).ToContainTextAsync(target.Name);
        await Expect(tree.OpenOptions).ToContainTextAsync(one.Name);

        await picker.PressAsync("Enter");
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Create", Exact = true }).ClickAsync();
        await Expect(tree.Snackbar.First).ToBeVisibleAsync();

        await using var db = Data.CreateDbContext();
        Assert.True(await db.DependsOnModules.AnyAsync(d => d.ModuleId == source.Id && d.DependsOnModuleId == target.Id));
    });

    [Fact]
    public Task The_dependency_picker_names_a_module_by_namespace_name_number_and_module_name() => OnTree(async tree =>
    {
        var (one, target, two, source) = await AddTwoModulesInOneTree();

        await tree.OpenModule(two, source);
        await tree.OpenSection("edit");
        var part = tree.FormPart("Depends on Modules");
        await part.Locator("> .mud-expand-panel-header").ClickAsync();
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Add New" }).ClickAsync();
        await part.GetByLabel("Depends On Module").FillAsync(target.Name);

        await Expect(tree.OpenOptions).ToContainTextAsync($"{one.Name} #{one.Number} / {target.Name}");
    });

    [Fact]
    public Task The_picker_of_a_namespace_to_supply_to_names_it_with_its_number() => OnTree(async tree =>
    {
        var (one, _, two, source) = await AddTwoModulesInOneTree();

        await tree.OpenModule(two, source);
        await tree.OpenSection("edit");
        var part = tree.FormPart("Single Outputs Supplied To");
        await part.Locator("> .mud-expand-panel-header").ClickAsync();
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Add New" }).First.ClickAsync();
        await part.GetByLabel("Supply To Namespace").FillAsync(one.Name);

        await Expect(tree.OpenOptions).ToContainTextAsync($"{one.Name} #{one.Number}");
    });

    private async Task<(Namespace One, Module Target, Namespace Two, Module Source)> AddTwoModulesInOneTree()
    {
        var top = await Data.AddNamespace();
        var one = await Data.AddNamespace(top);
        var two = await Data.AddNamespace(await Data.AddNamespace(top));
        var target = await Data.AddModule(one, DashboardData.UniqueName("target"));
        var source = await Data.AddModule(two);
        return (one, target, two, source);
    }
}
