// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.Views;

/// <summary>
/// One reachable pair in the dependency closure: Root depends on Defined, which depends on
/// Referenced, Depth hops down. Direction 1 is the apply order, 2 the destroy order.
///
/// Read-only: sp_RecomputeRecursiveDependencyEdges and the trigger on DependencyEdges maintain it.
/// </summary>
public class RecursiveDependencyEdge
{
    public Guid RootModuleId { get; set; }
    public Guid DefinedModuleId { get; set; }
    public Guid ReferencedModuleId { get; set; }
    public int Depth { get; set; }
    public Guid OrganizationId { get; set; }

    /// <summary>1 for apply, 2 for destroy. The two recursive views differ only by this.</summary>
    public byte Direction { get; set; }
}
