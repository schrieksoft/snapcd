// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.Views;

/// <summary>One Namespace on the way from the top of a tree down to another.</summary>
/// <param name="Name">Null where the reader may not name this Namespace.</param>
public record NamespacePathStep(Guid Id, int Number, string? Name)
{
    public string Label => Name is null ? $"#{Number}" : ModuleAddress.Label(Name, Number);
}
