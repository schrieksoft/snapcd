// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.
using SnapCd.Contracts.Interfaces;

namespace SnapCd.Contracts.Dto.Namespaces;

/// <summary>Name and id of a Namespace, for callers who may discover it without reading it.</summary>
public class NamespaceMetadataReadDto : IDto
{
    /// <summary>Unique ID of the Namespace.</summary>
    public Guid Id { get; set; }

    /// <summary>Name of the Namespace.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Deprecated. ID of the top-level Namespace above this one.</summary>
    [DeprecatedField]
    public Guid? StackId { get; set; }
}
