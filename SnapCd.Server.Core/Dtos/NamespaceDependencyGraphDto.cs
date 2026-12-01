// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;

namespace SnapCd.Server.Core.Dtos;

public class NamespaceDependencyGraphDto : IDependencyGraphDto
{
    public Guid NamespaceId { get; set; }
    public string NamespaceName { get; set; } = null!;

    /// <summary>The Namespaces the graph was built for: this one, and those below it where they were asked for.</summary>
    public HashSet<Guid> ScopeNamespaceIds { get; set; } = new();
    public string Direction { get; set; } = "Apply"; // "Apply" or "Destroy"
    public DesiredStateHeadline TargetState { get; set; }
    public List<DependencyGraphNodeStateDto> NodeStates { get; set; } = new();

    Guid IDependencyGraphDto.ScopeId => NamespaceId;

    string IDependencyGraphDto.ScopeName => NamespaceName;
}