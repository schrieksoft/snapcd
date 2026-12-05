// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.UI.Dashboard.Components.Namespace;

public static class NamespacePins
{
    /// <summary>Drops each pin whose default is empty, as the dashboard offers no pin on nothing.</summary>
    public static void ClearPinsOnNothing(Entities.Definition.Namespace n)
    {
        if (n.DefaultCleanInitEnabled is null) n.OverrideOnCleanInitEnabled = null;
        if (n.DefaultTriggerPathFilterEnabled is null) n.OverrideOnTriggerPathFilterEnabled = null;
        if (n.DefaultApplyApprovalThreshold is null) n.OverrideOnApplyApprovalThreshold = null;
        if (n.DefaultDestroyApprovalThreshold is null) n.OverrideOnDestroyApprovalThreshold = null;
        if (n.DefaultStateMigrationApprovalThreshold is null) n.OverrideOnStateMigrationApprovalThreshold = null;
        if (n.DefaultApprovalTimeoutMinutes is null) n.OverrideOnApprovalTimeoutMinutes = null;
        if (n.DefaultEngine is null) n.OverrideOnEngine = null;
        if (n.DefaultDriftCheckEnabled is null) n.OverrideOnDriftCheckEnabled = null;
        if (n.DefaultDriftCheckIntervalMinutes is null) n.OverrideOnDriftCheckIntervalMinutes = null;
        if (n.DefaultOutputSetDownstreamRestriction is null) n.OverrideOnOutputSetDownstreamRestriction = null;
        if (n.DefaultOutputSetDownstreamRestrictionExemption is null) n.OverrideOnOutputSetDownstreamRestrictionExemption = null;
    }
}
