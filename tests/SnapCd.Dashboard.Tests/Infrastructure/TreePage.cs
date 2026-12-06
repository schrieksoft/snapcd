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
