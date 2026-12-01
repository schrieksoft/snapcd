// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.UI.Dashboard.Components;

/// <summary>
/// The Namespace the tree is narrowed to. Held by number so it survives a rename and a move, and
/// in the browser across a reload.
/// </summary>
public record HierarchyPin(int NamespaceNumber)
{
    private const string Prefix = "namespace:";

    public string ToStorageValue() => $"{Prefix}{NamespaceNumber}";

    /// <summary>Reads back what <see cref="ToStorageValue"/> wrote, or null for anything else.</summary>
    public static HierarchyPin? FromStorageValue(string? value) =>
        value != null
        && value.StartsWith(Prefix, StringComparison.Ordinal)
        && int.TryParse(value[Prefix.Length..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? new HierarchyPin(number)
            : null;
}
