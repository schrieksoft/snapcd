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
