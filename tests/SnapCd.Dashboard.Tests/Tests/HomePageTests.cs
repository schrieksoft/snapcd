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

/// <summary>How the home page names a Module, and where its two links lead.</summary>
public class HomePageTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task A_starred_module_is_shown_with_its_namespace_name_and_number_and_both_parts_are_links() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(2);
        var module = await Data.AddModule(chain[1]);

        await tree.OpenModule(chain[1], module);
        await tree.Page.GetByTestId("favorite-toggle").ClickAsync();
        await Expect(tree.Page.GetByTestId("favorite-toggle")).ToHaveAttributeAsync("data-starred", "true");
        await tree.Page.GotoAsync("/Dashboard");

        var path = tree.Page.GetByTestId($"home-module-{chain[1].Number}-{module.Name}").First;
        await Expect(path).ToHaveTextAsync($"{chain[1].Name} #{chain[1].Number}/{module.Name}");

        await path.GetByTestId("home-module-link").ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"/Tree\?namespace={chain[1].Number}&module={module.Name}"));
        await Expect(tree.ModuleRow(chain[1], module)).ToHaveAttributeAsync("data-selected", "true");

        await tree.Page.GotoAsync("/Dashboard");
        await tree.Page.GetByTestId($"home-module-{chain[1].Number}-{module.Name}").First.GetByTestId("home-namespace-link").ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"/Tree\?namespace={chain[1].Number}$"));
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-selected", "true");
    });
}
