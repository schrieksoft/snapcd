// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Server.Core.Views;

namespace SnapCd.Server.Core.UI.Dashboard.Components;

/// <summary>
/// Links into the one hierarchy page. The selection is a query string, so a caller holding only a
/// Module address does not have to take it apart itself.
/// </summary>
public static class HierarchyRoute
{
    public const string Page = "/Tree";

    public static string ForTopLevelName(string topLevelName) =>
        $"{Page}?stack={Uri.EscapeDataString(topLevelName)}";

    public static string ForNamespace(string topLevelName, string namespaceName) =>
        $"{ForTopLevelName(topLevelName)}&namespace={Uri.EscapeDataString(namespaceName)}";

    public static string ForModule(string topLevelName, string namespaceName, string moduleName) =>
        $"{ForNamespace(topLevelName, namespaceName)}&module={Uri.EscapeDataString(moduleName)}";

    public static string ForNamespace(int namespaceNumber) =>
        $"{Page}?namespace={namespaceNumber}";

    public static string ForModule(int namespaceNumber, string moduleName) =>
        $"{ForNamespace(namespaceNumber)}&module={Uri.EscapeDataString(moduleName)}";

    /// <summary>
    /// The link for a Module address, "namespaceNumber/moduleName", with an optional query of its
    /// own to carry onto it. An address of three names, as stored before Namespaces had numbers, links to the deepest level it
    /// names.
    /// </summary>
    public static string ForDisplayName(string displayName, string? extraQuery = null)
    {
        var parts = displayName.Split('/');

        var link = ModuleAddress.Parse(displayName) is { } address
            ? ForModule(address.NamespaceNumber, address.ModuleName)
            : parts.Length switch
            {
                >= 3 => ForModule(parts[0], parts[1], parts[2]),
                2 => ForNamespace(parts[0], parts[1]),
                _ => ForTopLevelName(displayName)
            };

        return string.IsNullOrEmpty(extraQuery) ? link : $"{link}&{extraQuery}";
    }
}
