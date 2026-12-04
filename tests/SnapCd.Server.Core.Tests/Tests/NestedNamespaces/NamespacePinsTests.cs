// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.UI.Dashboard.Components.Namespace;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>The dashboard saves no pin beside a default that is empty.</summary>
public class NamespacePinsTests
{
    [Fact]
    public void A_pin_beside_an_empty_default_is_dropped_and_one_beside_a_value_is_kept()
    {
        var ns = new Namespace
        {
            DefaultEngine = StateManagementEngine.Pulumi,
            OverrideOnEngine = OverridePolicy.Forbidden,
            DefaultApplyApprovalThreshold = 2,
            OverrideOnApplyApprovalThreshold = OrderedOverridePolicy.OnlyStricter,
            OverrideOnDriftCheckEnabled = OrderedOverridePolicy.Forbidden,
            OverrideOnApprovalTimeoutMinutes = OverridePolicy.Forbidden
        };

        NamespacePins.ClearPinsOnNothing(ns);

        Assert.Equal(OverridePolicy.Forbidden, ns.OverrideOnEngine);
        Assert.Equal(OrderedOverridePolicy.OnlyStricter, ns.OverrideOnApplyApprovalThreshold);
        Assert.Null(ns.OverrideOnDriftCheckEnabled);
        Assert.Null(ns.OverrideOnApprovalTimeoutMinutes);
    }

    [Fact]
    public void Every_pin_has_its_default_checked()
    {
        var ns = new Namespace();
        var pins = typeof(Namespace).GetProperties().Where(p => p.Name.StartsWith("OverrideOn")).ToList();

        foreach (var pin in pins)
            pin.SetValue(ns, Enum.GetValues(Nullable.GetUnderlyingType(pin.PropertyType)!).GetValue(0));

        NamespacePins.ClearPinsOnNothing(ns);

        Assert.Equal(11, pins.Count);
        Assert.All(pins, pin => Assert.Null(pin.GetValue(ns)));
    }
}
