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

/// <summary>Creating, renaming and deleting a Module from the tree, and the trail in its header.</summary>
public class ModulePanelTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task A_module_created_three_levels_down_appears_and_the_open_rows_stay_open() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        var name = DashboardData.UniqueName("new");

        await tree.OpenNamespace(chain[2]);
        await tree.CreateModuleIn(chain[2]).ClickAsync();
        await tree.Page.GetByTestId("module-name").FillAsync(name);
        await tree.Page.GetByTestId("module-source-url").FillAsync("https://github.com/test/module");
        await tree.Page.GetByTestId("module-source-revision").FillAsync("main");
        await tree.SelectFirst("module-runner");
        await tree.Page.GetByTestId("module-create").ClickAsync();

        await Expect(tree.ModuleRowNamed(chain[2], name)).ToBeVisibleAsync();
        foreach (var ns in chain)
            await Expect(tree.NamespaceRow(ns)).ToHaveAttributeAsync("data-expanded", "true");
        await using var db = Data.CreateDbContext();
        Assert.Equal(chain[2].Id, (await db.Modules.SingleAsync(m => m.Name == name)).NamespaceId);
    });

    [Fact]
    public Task A_module_three_levels_down_shows_the_full_trail_and_each_link_opens_that_namespace() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);

        await Expect(tree.PanelTitle).ToContainTextAsync(module.Name);
        foreach (var ns in chain)
            await Expect(tree.BreadcrumbStep(ns)).ToHaveTextAsync($"{ns.Name} #{ns.Number}");

        await tree.BreadcrumbStep(chain[1]).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}(&|$)"));
        await Expect(tree.Page).Not.ToHaveURLAsync(new Regex(@"[?&]module="));
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task Renaming_a_module_shows_the_new_name_in_the_tree() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);
        var module = await Data.AddModule(chain[1]);
        var renamed = DashboardData.UniqueName("renamed");

        await tree.OpenModule(chain[1], module);
        await tree.OpenSection("edit");
        await tree.Page.GetByTestId("module-name").FillAsync(renamed);
        await tree.Page.GetByTestId("module-save").ClickAsync();

        await Expect(tree.ModuleRowNamed(chain[1], renamed)).ToBeVisibleAsync();
        await Expect(tree.ModuleRowNamed(chain[1], renamed)).ToHaveAttributeAsync("data-selected", "true");
        await Expect(tree.PanelTitle).ToContainTextAsync(renamed);
        await Expect(tree.ModuleRow(chain[1], module)).ToHaveCountAsync(0);
        await Expect(tree.NamespaceRow(chain[0])).ToHaveAttributeAsync("data-expanded", "true");
    });

    [Fact]
    public Task Deleting_a_module_takes_it_out_of_the_tree() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("delete");
        await tree.Page.GetByTestId("delete-confirm").ClickAsync();
        await tree.Confirm();

        await Expect(tree.ModuleRow(ns, module)).ToHaveCountAsync(0);
        await Expect(tree.NamespaceRow(ns)).ToBeVisibleAsync();
        await using var db = Data.CreateDbContext();
        Assert.False(await db.Modules.AnyAsync(m => m.Id == module.Id));
    });
}
