// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Dashboard.Tests.Infrastructure;
using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

public class SignInTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task The_tree_page_opens_for_a_signed_in_user() => OnTree(async tree =>
    {
        await tree.Open();

        await Expect(tree.Tree).ToBeVisibleAsync();
        await Expect(tree.Page).ToHaveTitleAsync("Tree");
    });

    [Fact]
    public Task Signing_in_on_a_fresh_browser_with_the_tree_as_return_address_shows_the_tree() => FromSignIn("/Tree", async tree =>
    {
        await Expect(tree.Tree).ToBeVisibleAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex("/Tree$"));
    });
}
