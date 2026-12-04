// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Server.Core.UI.Dashboard.Components;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

public class HierarchyPinTests
{
    [Fact]
    public void A_pin_is_read_back_from_what_it_stored()
    {
        Assert.Equal(new HierarchyPin(1063), HierarchyPin.FromStorageValue(new HierarchyPin(1063).ToStorageValue()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("topLevel:default")]
    [InlineData("namespace:default/prod")]
    [InlineData("namespace:-4")]
    [InlineData("namespace: 12")]
    [InlineData("namespace:99999999999")]
    public void Anything_else_in_storage_is_no_pin(string? stored)
    {
        Assert.Null(HierarchyPin.FromStorageValue(stored));
    }
}
