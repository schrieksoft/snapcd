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

/// <summary>The dialog behind a Module's destroy button.</summary>
public class ModuleDestroyDialogTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task The_destroy_dialog_of_a_module_lists_the_modules_that_depend_on_it_however_far_away() => OnTree(async tree =>
    {
        var here = await Data.AddNamespace();
        var elsewhere = await Data.AddNamespace();
        var below = await Data.AddNamespace(elsewhere);
        var target = await Data.AddModule(here, "target");
        var direct = await Data.AddModule(elsewhere, "direct");
        var indirect = await Data.AddModule(below, "indirect");
        await Data.AddDependency(direct, target);
        await Data.AddDependency(indirect, direct);

        await tree.OpenModule(here, target);
        await tree.Page.GetByTestId("module-destroy").ClickAsync();

        var dependents = tree.Page.GetByTestId("destroy-dependents");
        await Expect(dependents).ToContainTextAsync($"{elsewhere.Name} #{elsewhere.Number} / direct");
        await Expect(dependents).ToContainTextAsync($"{below.Name} #{below.Number} / indirect");
    });
}
