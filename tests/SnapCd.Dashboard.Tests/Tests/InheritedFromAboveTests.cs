// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Text.RegularExpressions;
using Microsoft.Playwright;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>The tab that lists what the Namespaces above set, on a Module's panel and on a Namespace's.</summary>
public class InheritedFromAboveTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    private const string Tab = "Inherited from the namespaces above";

    [Fact]
    public Task A_module_three_levels_down_lists_the_secrets_of_each_namespace_above_nearest_first() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddSecret(chain[0], "top-secret");
        await Data.AddSecret(chain[1], "middle-secret");
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("secrets");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.InheritedGroups).ToHaveCountAsync(2);
        await Expect(tree.InheritedGroups.Nth(0)).ToHaveAttributeAsync("data-namespace", chain[1].Number.ToString());
        await Expect(tree.InheritedGroups.Nth(1)).ToHaveAttributeAsync("data-namespace", chain[0].Number.ToString());
        await Expect(tree.InheritedLink(chain[1])).ToHaveTextAsync($"{chain[1].Name} #{chain[1].Number}");
        await Expect(tree.Page.GetByText("middle-secret")).ToBeVisibleAsync();
        await Expect(tree.Page.GetByText("top-secret")).ToBeVisibleAsync();
    });

    [Fact]
    public Task The_link_of_a_group_leads_to_that_namespace_and_not_to_the_top_one() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddSecret(chain[0], "top-secret");
        await Data.AddSecret(chain[1], "middle-secret");
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("secrets");
        await tree.TabNamed(Tab).ClickAsync();
        await tree.InheritedLink(chain[1]).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}&action=configure&section=secrets"));
        await Expect(tree.PanelTitle).ToContainTextAsync($"{chain[1].Name} #{chain[1].Number}");
        await Expect(tree.NamespaceRow(chain[1])).ToHaveAttributeAsync("data-selected", "true");
    });

    [Fact]
    public Task The_link_of_a_group_opens_the_secrets_of_that_namespace_and_not_of_the_top_one() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddSecret(chain[0], "top-secret");
        await Data.AddSecret(chain[1], "middle-secret");
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("secrets");
        await tree.TabNamed(Tab).ClickAsync();
        await tree.InheritedLink(chain[1]).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}&action=configure&section=secrets"));
        await Expect(tree.PanelTitle).ToContainTextAsync($"{chain[1].Name} #{chain[1].Number}");
        await Expect(tree.Page.GetByTestId("section-secrets").GetByText("middle-secret")).ToBeVisibleAsync();
    });

    [Fact]
    public Task The_link_from_a_modules_missions_opens_the_missions_of_its_namespace() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        await Data.AddMission(ns);
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("missions");
        await tree.TabNamed("Inherited from Namespace").ClickAsync();
        await tree.Page.GetByTestId("section-missions").GetByRole(AriaRole.Link, new() { Name = "here" }).ClickAsync();

        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={ns.Number}&action=configure&section=missions"));
        await Expect(tree.PanelTitle).ToContainTextAsync($"{ns.Name} #{ns.Number}");
        await Expect(tree.Page.GetByTestId("section-missions").GetByText("Agent:")).ToBeVisibleAsync();
    });

    [Fact]
    public Task An_open_section_of_a_namespace_is_in_the_address_and_opens_again_from_it() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        await Data.AddSecret(ns, "kept-secret");

        await tree.OpenNamespace(ns);
        await tree.OpenSection("secrets");
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={ns.Number}&action=configure&section=secrets"));

        await tree.Page.ReloadAsync();
        await Expect(tree.Page.GetByTestId("section-secrets").GetByText("kept-secret")).ToBeVisibleAsync();

        await tree.Tab("Dependencies").ClickAsync();
        await Expect(tree.Page).Not.ToHaveURLAsync(new Regex("action="));
    });

    [Fact]
    public Task A_module_lists_the_missions_of_each_namespace_above_nearest_first() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddMission(chain[0]);
        await Data.AddMission(chain[1]);
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("missions");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.InheritedGroups).ToHaveCountAsync(2);
        await Expect(tree.InheritedGroups.Nth(0)).ToHaveAttributeAsync("data-namespace", chain[1].Number.ToString());
        await Expect(tree.InheritedGroups.Nth(1)).ToHaveAttributeAsync("data-namespace", chain[0].Number.ToString());

        await tree.InheritedLink(chain[1]).ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}&action=configure&section=missions"));
    });

    [Fact]
    public Task The_supplied_badge_of_a_mission_from_above_follows_the_supply_of_the_namespace_it_is_set_on() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(4);
        var agent = await Data.AddAgent();
        await Data.AddMission(chain[1], agent);
        await Data.AddMission(chain[2], agent);
        await Data.SupplyAgent(agent, chain[2], inheritedByDescendants: true);
        var module = await Data.AddModule(chain[3]);

        await tree.OpenModule(chain[3], module);
        await tree.OpenSection("missions");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.InheritedGroups).ToHaveCountAsync(2);
        await Expect(tree.InheritedGroups.Nth(0)).ToHaveAttributeAsync("data-namespace", chain[2].Number.ToString());
        var badges = tree.Page.GetByTestId("agent-supply");
        await Expect(badges).ToHaveCountAsync(2);
        await Expect(badges.Nth(0)).ToHaveAttributeAsync("data-supplied", "true");
        await Expect(badges.Nth(1)).ToHaveAttributeAsync("data-supplied", "false");
    });

    [Fact(Skip = "Stage 12m: the badge answers for the Namespace the mission is set on, and the dispatch asks about the Module.")]
    public Task The_supplied_badge_of_a_mission_from_above_says_whether_it_reaches_this_module() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        var agent = await Data.AddAgent();
        await Data.AddMission(chain[0], agent);
        await Data.SupplyAgent(agent, chain[2], inheritedByDescendants: false);
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("missions");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.Page.GetByTestId("agent-supply")).ToHaveAttributeAsync("data-supplied", "true");
    });

    [Fact]
    public Task A_module_lists_the_events_of_each_namespace_above_nearest_first() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddIntegrationEvent(chain[0]);
        await Data.AddIntegrationEvent(chain[1]);
        var module = await Data.AddModule(chain[2]);

        await tree.OpenModule(chain[2], module);
        await tree.OpenSection("integrationevents");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.InheritedGroups).ToHaveCountAsync(2);
        await Expect(tree.InheritedGroups.Nth(0)).ToHaveAttributeAsync("data-namespace", chain[1].Number.ToString());
        await Expect(tree.InheritedGroups.Nth(1)).ToHaveAttributeAsync("data-namespace", chain[0].Number.ToString());

        await tree.InheritedLink(chain[1]).ClickAsync();
        await Expect(tree.Page).ToHaveURLAsync(new Regex($@"[?&]namespace={chain[1].Number}&action=configure&section=integrationevents"));
    });

    [Fact]
    public Task A_namespace_lists_the_secrets_of_the_namespaces_above_it() => OnTree(async tree =>
    {
        var chain = await Data.AddNamespaceChain(3);
        await Data.AddSecret(chain[0], "top-secret");
        await Data.AddSecret(chain[1], "middle-secret");

        await tree.OpenNamespace(chain[2]);
        await tree.OpenSection("secrets");
        await tree.TabNamed(Tab).ClickAsync();

        await Expect(tree.InheritedGroups).ToHaveCountAsync(2);
        await Expect(tree.InheritedGroups.Nth(0)).ToHaveAttributeAsync("data-namespace", chain[1].Number.ToString());
        await Expect(tree.InheritedGroups.Nth(1)).ToHaveAttributeAsync("data-namespace", chain[0].Number.ToString());
    });

    [Fact]
    public Task A_top_level_namespace_has_no_tab_for_what_is_inherited_from_above() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace();
        await Data.AddSecret(top, "own-secret");

        await tree.OpenNamespace(top);
        await tree.OpenSection("secrets");

        await Expect(tree.Page.GetByTestId("section-secrets").GetByText("own-secret")).ToBeVisibleAsync();
        await Expect(tree.TabNamed(Tab)).ToHaveCountAsync(0);
    });
}
