// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>What someone sees who holds roles on some Namespaces only.</summary>
public class SecondUserTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public async Task Someone_with_a_role_on_a_deep_namespace_only_sees_the_names_of_the_ones_above_it_in_the_trail()
    {
        var chain = await Data.AddNamespaceChain(3);
        var who = await Data.AddUser();
        await Data.Grant(who.User, chain[2], NamespaceRole.Reader);

        await OnTreeAs(who, async tree =>
        {
            await tree.OpenNamespace(chain[2]);

            await Expect(tree.PanelTitle).ToContainTextAsync(chain[2].Name);
            await Expect(tree.BreadcrumbStep(chain[0])).ToHaveTextAsync($"{chain[0].Name} #{chain[0].Number}");
            await Expect(tree.BreadcrumbStep(chain[1])).ToHaveTextAsync($"{chain[1].Name} #{chain[1].Number}");
            await Expect(tree.TopLevelRows).ToHaveCountAsync(1);
        });
    }

    [Fact]
    public async Task The_page_count_is_right_for_someone_with_several_roles_on_the_same_namespaces()
    {
        var who = await Data.AddUser();
        var prefix = DashboardData.UniqueName("roles");
        for (var i = 0; i < 30; i++)
        {
            var ns = await Data.AddNamespace(name: $"{prefix}-{i:D2}");
            await Data.Grant(who.User, ns, NamespaceRole.Reader);
            await Data.Grant(who.User, ns, NamespaceRole.Contributor);
            await Data.Grant(who.User, ns, NamespaceRole.JobManager);
        }

        await OnTreeAs(who, async tree =>
        {
            await tree.Open();
            await Expect(tree.PageNumber(2)).ToBeVisibleAsync();
            var onFirstPage = await tree.SettledTopLevelRowCount();
            var expectedPages = (int)Math.Ceiling(30.0 / onFirstPage);

            await Expect(tree.PageNumber(expectedPages)).ToBeVisibleAsync();
            await Expect(tree.PageNumber(expectedPages + 1)).ToHaveCountAsync(0);
            await tree.TurnToPage(expectedPages);
            await Expect(tree.TopLevelRows).ToHaveCountAsync(30 - onFirstPage * (expectedPages - 1));
        });
    }

    [Fact]
    public async Task Someone_who_may_change_a_namespace_but_may_nest_under_nothing_else_is_told_there_is_nowhere_to_move_it()
    {
        var parent = await Data.AddNamespace();
        var moving = await Data.AddNamespace(parent);
        var who = await Data.AddUser();
        await Data.Grant(who.User, moving, NamespaceRole.Owner);

        await OnTreeAs(who, async tree =>
        {
            await tree.OpenNamespace(moving);
            await tree.OpenSection("edit");
            await tree.Page.GetByTestId("namespace-move").ClickAsync();

            await Expect(tree.Page.GetByText("There is nowhere you may move this Namespace to.")).ToBeVisibleAsync();
            await Expect(tree.Page.GetByTestId("move-confirm")).ToBeDisabledAsync();
        });
    }

    [Fact]
    public async Task A_module_someone_may_not_run_jobs_on_is_counted_out_of_apply_all()
    {
        var ns = await Data.AddNamespace();
        await Data.AddModule(ns, "readable");
        var who = await Data.AddUser();
        await Data.Grant(who.User, ns, NamespaceRole.Reader);

        await OnTreeAs(who, async tree =>
        {
            await tree.OpenNamespace(ns);
            await tree.Page.GetByTestId("apply-all").ClickAsync();

            await Expect(tree.Page.GetByTestId("apply-list")).ToContainTextAsync("readable");
            await Expect(tree.Page.GetByTestId("apply-list").Locator(".mud-icon-root")).ToHaveCountAsync(1);
            await Expect(tree.Page.GetByTestId("apply-run")).ToContainTextAsync("0 modules");
            await Expect(tree.Page.GetByTestId("apply-run")).ToBeDisabledAsync();
        });
    }

    [Fact]
    public async Task Someone_who_may_not_read_a_namespace_above_is_not_shown_what_is_set_on_it()
    {
        var chain = await Data.AddNamespaceChain(2);
        await Data.AddSecret(chain[0], "top-secret");
        await Data.AddSecret(chain[1], "own-secret");
        var who = await Data.AddUser();
        await Data.Grant(who.User, chain[1], NamespaceRole.Owner);

        await OnTreeAs(who, async tree =>
        {
            await tree.OpenNamespace(chain[1]);
            await tree.OpenSection("secrets");

            await Expect(tree.Page.GetByTestId("section-secrets").GetByText("own-secret")).ToBeVisibleAsync();
            await Expect(tree.TabNamed("Inherited from the namespaces above")).ToHaveCountAsync(0);
            await Expect(tree.Page.GetByText("top-secret")).ToHaveCountAsync(0);
        });
    }

    [Fact]
    public async Task An_empty_tree_offers_to_create_the_first_namespace()
    {
        var who = await Data.AddUser();

        await OnTreeAs(who, async tree =>
        {
            await tree.Open();

            await Expect(tree.Page.GetByTestId("tree-empty")).ToBeVisibleAsync();
            await tree.CreateTopLevel.ClickAsync();
            await Expect(tree.NamespaceNameField).ToBeVisibleAsync();
        });
    }
}
