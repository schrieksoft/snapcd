// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Runtime.CompilerServices;
using Microsoft.Playwright;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

[Collection(DashboardCollection.Name)]
public class SignInTests(DashboardFixture dashboard)
{
    [Fact]
    public Task The_tree_page_opens_for_a_signed_in_user() => Run(async page =>
    {
        await page.GotoAsync("/Tree");

        await Expect(page.GetByTestId("tree")).ToBeVisibleAsync();
        await Expect(page).ToHaveTitleAsync("Tree");
    });

    private Task Run(Func<IPage, Task> test, [CallerMemberName] string name = "") => dashboard.RunAsync(name, test);
}
