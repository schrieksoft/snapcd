// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Server.Core.Database;

namespace SnapCd.Server.Core.Views;

/// <summary>The Namespace at the top of the tree a Namespace is in. A top-level Namespace is its own.</summary>
public class NamespaceRoot
{
    public Guid NamespaceId { get; set; }
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public int Number { get; set; }

    public static IQueryable<NamespaceRoot> Of(SnapCdDbContext db) =>
        from a in db.NamespaceAncestors
        join r in db.Namespaces on a.AncestorNamespaceId equals r.Id
        where r.ParentNamespaceId == null
        select new NamespaceRoot { NamespaceId = a.NamespaceId, Id = r.Id, Name = r.Name, Number = r.Number };

    public static Task<NamespaceRoot> Of(SnapCdDbContext db, Guid namespaceId, CancellationToken ct = default) =>
        Of(db).SingleAsync(r => r.NamespaceId == namespaceId, ct);
}
