// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.Playwright;
using SnapCd.Server.Core.Entities.Definition;

namespace SnapCd.Dashboard.Tests.Infrastructure;

/// <summary>The Tree page, by the ids its rows and controls carry.</summary>
public sealed class TreePage(IPage page)
{
    public IPage Page => page;

    public Task Open(string query = "") => page.GotoAsync(query.Length == 0 ? "/Tree" : $"/Tree?{query}");

    public Task OpenNamespace(Namespace ns) => Open($"namespace={ns.Number}");

    public Task OpenModule(Namespace ns, Module module) => Open($"namespace={ns.Number}&module={module.Name}");

    public ILocator Tree => page.GetByTestId("tree");

    public ILocator NamespaceRow(Namespace ns) => page.GetByTestId($"tree-namespace-{ns.Number}");

    public ILocator NamespaceName(Namespace ns) => page.GetByTestId($"tree-namespace-name-{ns.Number}");

    public ILocator ModuleRow(Namespace ns, Module module) => page.GetByTestId($"tree-module-{ns.Number}-{module.Name}");

    public ILocator ModuleName(Namespace ns, Module module) => page.GetByTestId($"tree-module-name-{ns.Number}-{module.Name}");

    public ILocator MoreNamespaces(Namespace parent) => page.GetByTestId($"tree-more-namespaces-{parent.Number}");

    public ILocator MoreModules(Namespace ns) => page.GetByTestId($"tree-more-modules-{ns.Number}");

    public ILocator TopLevelRows => page.GetByTestId("tree-top-level").Locator("> [data-testid^='tree-namespace-']");

    public ILocator PinButton(Namespace ns) => page.GetByTestId($"tree-pin-{ns.Number}");

    public ILocator PinBar => page.GetByTestId("tree-pin-bar");

    public ILocator PinLabel => page.GetByTestId("tree-pin-label");

    public ILocator PinClear => page.GetByTestId("tree-pin-clear");

    public async Task Pin(Namespace ns)
    {
        await NamespaceRow(ns).HoverAsync();
        await PinButton(ns).ClickAsync();
        await Assertions.Expect(PinBar).ToBeVisibleAsync();

        // The bar shows before the pin is written to the browser, and a reload sooner than that loses it.
        await page.WaitForFunctionAsync($"localStorage.getItem('snapcd.tree.pin') === 'namespace:{ns.Number}'");
    }

    public ILocator CreateTopLevel => page.GetByTestId("tree-create-namespace-top");

    public ILocator CreateNamespaceIn(Namespace parent) => page.GetByTestId($"tree-create-namespace-{parent.Number}");

    public ILocator ChildrenOf(Namespace parent) => page.GetByTestId($"tree-children-{parent.Number}");

    public ILocator PanelTitle => page.GetByTestId("panel-title");

    public ILocator Breadcrumb => page.GetByTestId("breadcrumb");

    public ILocator BreadcrumbStep(Namespace ns) => page.GetByTestId($"breadcrumb-{ns.Number}");

    public ILocator Tab(string key) => page.GetByTestId($"tab-{key}");

    public ILocator CreateModuleIn(Namespace ns) => page.GetByTestId($"tree-create-module-{ns.Number}");

    public ILocator ModuleRowNamed(Namespace ns, string name) => page.GetByTestId($"tree-module-{ns.Number}-{name}");

    /// <summary>Opens a dropdown and takes its first option.</summary>
    public async Task SelectFirst(string fieldTestId)
    {
        await page.Locator($".mud-select:has([data-testid='{fieldTestId}'])").First.ClickAsync();
        await page.Locator(".mud-popover-open .mud-list-item").First.ClickAsync();
    }

    public ILocator SearchTerms => page.GetByTestId("tree-search-terms");

    public ILocator PageNumber(int number) => page.GetByTestId($"page-{number}");

    /// <summary>Searches the tree the way a person does: the magnifier, the level, the text, Enter.</summary>
    public async Task Search(string level, string text)
    {
        await page.GetByTestId("tree-search-toggle").ClickAsync();
        await page.Locator(".mud-select:has([data-testid='tree-search-scope'])").First.ClickAsync();
        await page.Locator(".mud-popover-open .mud-list-item").GetByText(level, new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".mud-select:has([data-testid='tree-search-scope'])").First).ToContainTextAsync(level);
        await Assertions.Expect(page.Locator(".mud-popover-open .mud-list-item")).ToHaveCountAsync(0);
        await page.GetByTestId("tree-search-input").FillAsync(text);
        await page.GetByTestId("tree-search-input").PressAsync("Enter");
        await Assertions.Expect(SearchTerms).ToContainTextAsync(text);
    }

    public ILocator Graph => page.GetByTestId("graph");

    public ILocator GraphModule(Namespace ns, Module module) => Graph.GetByTestId($"graph-module-{ns.Number}-{module.Name}");

    public ILocator GraphNamespace(Namespace ns) => Graph.GetByTestId($"graph-namespace-{ns.Number}");

    /// <summary>Flips a switch or a checkbox by the label that carries it.</summary>
    public Task Flip(string testId) => page.Locator($"label:has([data-testid='{testId}'])").First.ClickAsync();

    public ILocator NamespaceNameField => page.GetByTestId("namespace-name");

    /// <summary>Opens a section of the Configuration tab by its heading.</summary>
    public async Task OpenSection(string section)
    {
        await Tab("Configure").ClickAsync();
        await page.GetByTestId($"section-{section}").Locator(".mud-expand-panel-header").First.ClickAsync();
    }

    /// <summary>Answers the dialog that asks for a name to be typed before it deletes.</summary>
    public async Task ConfirmByTyping(string text)
    {
        await page.GetByTestId("confirm-text").FillAsync(text);
        await page.GetByTestId("confirm-submit").ClickAsync();
    }

    /// <summary>Answers the dialog that only asks for a yes.</summary>
    public Task Confirm() => page.GetByTestId("confirm-submit").ClickAsync();

    /// <summary>
    /// Types into a search-as-you-type field and takes the one option that holds the text, by keyboard.
    /// A click on the option hands the focus back to the field, which opens the list again.
    /// </summary>
    public async Task Choose(string fieldTestId, string text)
    {
        var field = page.GetByTestId(fieldTestId);
        var options = page.Locator(".mud-popover-open .mud-list-item");

        await field.FillAsync(text);
        await Assertions.Expect(options).ToHaveCountAsync(1);
        await Assertions.Expect(options).ToContainTextAsync(text);
        await field.PressAsync("Enter");

        // The list sometimes opens once more with the chosen entry. It covers nothing a test clicks next, so it is left.
        await Assertions.Expect(field).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(System.Text.RegularExpressions.Regex.Escape(text)));
    }

    /// <summary>A dropdown on a form, by the label printed on it. Form fields are found by label; the tree and the panels by id.</summary>
    public ILocator SelectLabelled(string label) =>
        page.Locator($"div.mud-select:has(label:text-is(\"{label}\"))").First;

    /// <summary>The "Below this Namespace" dropdown that sits beside the default with this label.</summary>
    public ILocator PinBeside(string defaultLabel) =>
        page.Locator($".mud-grid-item:has(label:text-is(\"{defaultLabel}\")) + .mud-grid-item div.mud-select").First;

    public ILocator SwitchLabelled(string label) =>
        page.Locator("label.mud-switch").Filter(new LocatorFilterOptions { Has = page.GetByText(label, new PageGetByTextOptions { Exact = true }) });

    /// <summary>Picks an option of a dropdown and waits until the dropdown shows it.</summary>
    public async Task Pick(ILocator select, string option)
    {
        // The list opens beside the dropdown, and one near the bottom edge opens outside the window.
        await select.EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
        await select.ClickAsync();
        // Sent as an event, not a pointer click: a list that opens partly outside the window cannot be scrolled to.
        var entry = OpenOptions.Filter(new LocatorFilterOptions { Has = page.GetByText(option, new PageGetByTextOptions { Exact = true }) });
        await Assertions.Expect(entry).ToHaveCountAsync(1);
        await entry.DispatchEventAsync("click");
        await Assertions.Expect(select).ToContainTextAsync(option);
        await Assertions.Expect(OpenOptions).ToHaveCountAsync(0);
    }

    /// <summary>The options a dropdown offers, read by opening it and closing it again.</summary>
    public async Task<IReadOnlyList<string>> OptionsOf(ILocator select)
    {
        await select.EvaluateAsync("e => e.scrollIntoView({ block: 'center' })");
        await select.ClickAsync();
        await Assertions.Expect(OpenOptions.First).ToBeVisibleAsync();
        var texts = await OpenOptions.AllInnerTextsAsync();
        await page.Locator(".mud-overlay").Last.ClickAsync(new LocatorClickOptions { Position = new Position { X = 2, Y = 2 } });
        await Assertions.Expect(OpenOptions).ToHaveCountAsync(0);
        return texts.Select(t => t.Trim()).ToList();
    }

    /// <summary>The line under a Module's setting that says whether the value is its own or inherited.</summary>
    public ILocator InheritedLine(string fieldLabel) =>
        page.Locator($".mud-grid-item:has(label:text-is(\"{fieldLabel}\")) [data-testid='inherited-or-set']");

    /// <summary>The Namespaces whose settings are listed as inherited, by number, in the order shown.</summary>
    public ILocator InheritedGroups => page.GetByTestId("inherited-group");

    public ILocator InheritedLink(Namespace ns) => page.GetByTestId($"inherited-link-{ns.Number}");

    public ILocator TabNamed(string text) => page.Locator(".mud-tab").Filter(new LocatorFilterOptions { HasText = text });

    /// <summary>A collapsible part of a form, by the heading printed on it.</summary>
    public ILocator FormPart(string heading) => page.Locator(".mud-expand-panel").Filter(new LocatorFilterOptions
    {
        Has = page.Locator("> .mud-expand-panel-header").GetByText(heading, new LocatorGetByTextOptions { Exact = true })
    }).Last;

    public async Task OpenFormPart(string heading)
    {
        await FormPart(heading).Locator("> .mud-expand-panel-header").ClickAsync();
        await Assertions.Expect(FormPart(heading).Locator(".mud-tab").First).ToBeVisibleAsync();
    }

    public ILocator OpenOptions => page.Locator(".mud-popover-open .mud-list-item");

    /// <summary>Opens the move dialog of the Namespace the address names.</summary>
    public async Task OpenMoveDialog(Namespace ns)
    {
        await OpenNamespace(ns);
        await OpenSection("edit");
        await page.GetByTestId("namespace-move").ClickAsync();
        await Assertions.Expect(page.GetByTestId("move-summary")).ToBeVisibleAsync();
    }

    /// <summary>
    /// Selects the first top-level row by clicking its name. A click just after the page was turned is sometimes
    /// lost by the dashboard; it is clicked once more, and the retry is written down so the rate stays known.
    /// </summary>
    public async Task SelectFirstTopLevelRow(string artifactsDirectory)
    {
        var row = TopLevelRows.First;
        await row.Locator("[data-testid^='tree-namespace-name-']").ClickAsync();

        try
        {
            await Assertions.Expect(row).ToHaveAttributeAsync("data-selected", "true", new LocatorAssertionsToHaveAttributeOptions { Timeout = 4000 });
        }
        catch (PlaywrightException)
        {
            await File.AppendAllTextAsync(Path.Combine(artifactsDirectory, "lost-clicks.txt"), $"{DateTime.UtcNow:O} a click on a top-level row was lost{Environment.NewLine}");
            await TopLevelRows.First.Locator("[data-testid^='tree-namespace-name-']").ClickAsync();
            await Assertions.Expect(TopLevelRows.First).ToHaveAttributeAsync("data-selected", "true");
        }
    }

    /// <summary>
    /// How many top-level rows the first page holds, once the tree has counted the rows that fit.
    /// It opens with ten and loads again when it has measured its height.
    /// </summary>
    public async Task<int> SettledTopLevelRowCount()
    {
        var last = -1;
        var sameInARow = 0;
        for (var attempt = 0; attempt < 60 && sameInARow < 4; attempt++)
        {
            var now = await TopLevelRows.CountAsync();
            sameInARow = now == last && now > 0 ? sameInARow + 1 : 0;
            last = now;
            await page.WaitForTimeoutAsync(250);
        }

        return last;
    }

    /// <summary>Turns the top level to a page and waits until its rows have replaced the ones shown before.</summary>
    public async Task TurnToPage(int number)
    {
        var firstRowBefore = await TopLevelRows.First.GetAttributeAsync("data-testid");
        await PageNumber(number).ClickAsync();
        await Assertions.Expect(PageNumber(number)).ToHaveAttributeAsync("data-current", "true");
        await Assertions.Expect(TopLevelRows.First).Not.ToHaveAttributeAsync("data-testid", firstRowBefore!);
    }

    public ILocator Pager => page.GetByTestId("tree-pager");

    public ILocator Snackbar => page.Locator(".mud-snackbar");

    /// <summary>Opens a closed Namespace's row by its arrow. A Namespace selected by address is already open, and clicking would close it.</summary>
    public async Task Expand(Namespace ns)
    {
        await NamespaceRow(ns).Locator(".mud-expand-panel-icon").First.ClickAsync();
        await Assertions.Expect(NamespaceRow(ns)).ToHaveAttributeAsync("data-expanded", "true");
    }
}
