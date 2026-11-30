// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Server.Core.UI.Dashboard.Components;

namespace SnapCd.Server.Core.Views;

/// <summary>
/// A supply row as the supplies list shows it: the Namespace by name and number, which is what
/// tells one "default" from another, and the Module where the supply is to one.
/// </summary>
public class SuppliedScopeRow
{
    public Guid SupplyId { get; set; }

    public string OwnerName { get; set; } = null!;

    public string NamespaceName { get; set; } = null!;

    public int NamespaceNumber { get; set; }

    /// <summary>Whether a supply to a Namespace also reaches the Namespaces below it.</summary>
    public bool InheritedByDescendants { get; set; }

    /// <summary>Null unless the supply is to a Module.</summary>
    public string? ModuleName { get; set; }

    /// <summary>The scope's own name.</summary>
    public string ScopeName => ModuleName ?? NamespaceName;

    /// <summary>The scope as the list shows it.</summary>
    public string ScopeLabel => ModuleName ?? ModuleAddress.Label(NamespaceName, NamespaceNumber);

    /// <summary>The Namespace a supplied Module is in, or null where the supply is to a Namespace.</summary>
    public string? ParentPath => ModuleName is not null ? ModuleAddress.Label(NamespaceName, NamespaceNumber) : null;

    /// <summary>Where the scope's own page lives.</summary>
    public string Href => ModuleName is not null
        ? HierarchyRoute.ForModule(NamespaceNumber, ModuleName)
        : HierarchyRoute.ForNamespace(NamespaceNumber);
}
