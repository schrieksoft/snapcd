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
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>The kinds of input a Module and a Namespace offer: an Unset beside From Literal, and nothing "From Namespace".</summary>
public class InputTabsTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Theory]
    [InlineData("Inputs (Parameters)")]
    [InlineData("Inputs (Environment Variables)")]
    public Task A_module_offers_unset_beside_from_literal_and_nothing_from_namespace(string part) => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");
        await tree.OpenFormPart(part);

        var tabs = tree.FormPart(part).Locator(".mud-tab");
        await Expect(tabs.Filter(new LocatorFilterOptions { HasText = "From Literal" })).ToHaveCountAsync(1);
        await Expect(tabs.Filter(new LocatorFilterOptions { HasText = "Unset" })).ToHaveCountAsync(1);
        await Expect(tabs.Filter(new LocatorFilterOptions { HasText = "Namespace" })).ToHaveCountAsync(0);
    }, $"{nameof(A_module_offers_unset_beside_from_literal_and_nothing_from_namespace)}.{part.Length}");

    [Theory]
    [InlineData("Parameters")]
    [InlineData("Environment Variables")]
    public Task A_namespace_offers_unset_beside_from_literal(string part) => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await tree.OpenFormPart(part);

        var tabs = tree.FormPart(part).Locator(".mud-tab");
        await Expect(tabs.Filter(new LocatorFilterOptions { HasText = "From Literal" })).ToHaveCountAsync(1);
        await Expect(tabs.Filter(new LocatorFilterOptions { HasText = "Unset" })).ToHaveCountAsync(1);
    }, $"{nameof(A_namespace_offers_unset_beside_from_literal)}.{part.Length}");

    [Fact]
    public Task Saving_an_unset_on_a_module_stores_the_name_as_unset() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);
        var name = DashboardData.UniqueName("unset").Replace('-', '_');

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");
        await tree.OpenFormPart("Inputs (Parameters)");
        var part = tree.FormPart("Inputs (Parameters)");
        await part.Locator(".mud-tab").Filter(new LocatorFilterOptions { HasText = "Unset" }).ClickAsync();
        await Expect(part.Locator(".mud-tab.mud-tab-active")).ToHaveTextAsync("Unset");
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Add New" }).ClickAsync();
        await part.GetByLabel("Name", new LocatorGetByLabelOptions { Exact = true }).FillAsync(name);
        await part.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Create", Exact = true }).ClickAsync();

        await Expect(part.Locator(".mud-expand-panel-header").GetByText(name)).ToBeVisibleAsync();
        await using var db = Data.CreateDbContext();
        Assert.True(await db.ModuleParamUnsets.AnyAsync(u => u.ModuleId == module.Id && u.Name == name));
    });
}
