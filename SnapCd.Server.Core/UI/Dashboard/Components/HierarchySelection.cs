// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.UI.Dashboard.Components;

/// <summary>
/// What the hierarchy tree has selected, which decides what the panels beside it show. A Namespace
/// is named by its number, which reaches any depth and survives a rename and a move.
/// </summary>
/// <param name="NamespaceNumber">The selected Namespace, or the one a selected Module is in.</param>
/// <param name="ModuleName">The selected Module, where one is selected.</param>
public record HierarchySelection(int NamespaceNumber, string? ModuleName = null)
{
    public static HierarchySelection OfNamespace(int namespaceNumber) => new(namespaceNumber);

    public static HierarchySelection OfModule(int namespaceNumber, string moduleName) =>
        new(namespaceNumber, moduleName);
}
