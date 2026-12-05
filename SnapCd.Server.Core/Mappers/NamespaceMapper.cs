// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.Namespaces;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Views.Metadata;

namespace SnapCd.Server.Core.Mappers;

public static class NamespaceMapper
{
    public static Namespace ToEntity(NamespaceCreateDto dto, Guid organizationId)
    {
        return new Namespace
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = dto.Name,
            DefaultCleanInitEnabled = dto.DefaultCleanInitEnabled,
            DefaultTriggerPathFilterEnabled = dto.DefaultTriggerPathFilterEnabled,
            DefaultApplyApprovalThreshold = dto.DefaultApplyApprovalThreshold,
            DefaultDestroyApprovalThreshold = dto.DefaultDestroyApprovalThreshold,
            DefaultStateMigrationApprovalThreshold = dto.DefaultStateMigrationApprovalThreshold,
            DefaultApprovalTimeoutMinutes = dto.DefaultApprovalTimeoutMinutes,
            TriggerBehaviourOnModified = dto.TriggerBehaviourOnModified,
            DefaultEngine = dto.DefaultEngine,
            DefaultDriftCheckEnabled = dto.DefaultDriftCheckEnabled,
            DefaultDriftCheckIntervalMinutes = dto.DefaultDriftCheckIntervalMinutes,
            // A caller that names only a Stack means the top-level Namespace of that id.
            ParentNamespaceId = dto.ParentNamespaceId ?? dto.StackId,
            DefaultOutputSetDownstreamRestriction = dto.DefaultOutputSetDownstreamRestriction,
            DefaultOutputSetDownstreamRestrictionExemption = dto.DefaultOutputSetDownstreamRestrictionExemption,
            IgnoreInheritedExtraFiles = dto.IgnoreInheritedExtraFiles,
            IgnoreInheritedFlags = dto.IgnoreInheritedFlags,
            IgnoreInheritedHooks = dto.IgnoreInheritedHooks,
            IgnoreInheritedPolicies = dto.IgnoreInheritedPolicies,
            IgnoreInheritedMissions = dto.IgnoreInheritedMissions,
            IgnoreInheritedIntegrationEvents = dto.IgnoreInheritedIntegrationEvents,
            IgnoreInheritedTriggerPaths = dto.IgnoreInheritedTriggerPaths,
            OverrideOnCleanInitEnabled = dto.OverrideOnCleanInitEnabled,
            OverrideOnTriggerPathFilterEnabled = dto.OverrideOnTriggerPathFilterEnabled,
            OverrideOnApplyApprovalThreshold = dto.OverrideOnApplyApprovalThreshold,
            OverrideOnDestroyApprovalThreshold = dto.OverrideOnDestroyApprovalThreshold,
            OverrideOnStateMigrationApprovalThreshold = dto.OverrideOnStateMigrationApprovalThreshold,
            OverrideOnApprovalTimeoutMinutes = dto.OverrideOnApprovalTimeoutMinutes,
            OverrideOnEngine = dto.OverrideOnEngine,
            OverrideOnDriftCheckEnabled = dto.OverrideOnDriftCheckEnabled,
            OverrideOnDriftCheckIntervalMinutes = dto.OverrideOnDriftCheckIntervalMinutes,
            OverrideOnOutputSetDownstreamRestriction = dto.OverrideOnOutputSetDownstreamRestriction,
            OverrideOnOutputSetDownstreamRestrictionExemption = dto.OverrideOnOutputSetDownstreamRestrictionExemption,
        };
    }

    public static NamespaceReadDto ToDto(Namespace entity)
    {
        return new NamespaceReadDto
        {
            Id = entity.Id,
            Name = entity.Name,
            DefaultCleanInitEnabled = entity.DefaultCleanInitEnabled,
            DefaultTriggerPathFilterEnabled = entity.DefaultTriggerPathFilterEnabled,
            DefaultApplyApprovalThreshold = entity.DefaultApplyApprovalThreshold,
            DefaultDestroyApprovalThreshold = entity.DefaultDestroyApprovalThreshold,
            DefaultStateMigrationApprovalThreshold = entity.DefaultStateMigrationApprovalThreshold,
            DefaultApprovalTimeoutMinutes = entity.DefaultApprovalTimeoutMinutes,
            TriggerBehaviourOnModified = entity.TriggerBehaviourOnModified,
            DefaultEngine = entity.DefaultEngine,
            DefaultDriftCheckEnabled = entity.DefaultDriftCheckEnabled,
            DefaultDriftCheckIntervalMinutes = entity.DefaultDriftCheckIntervalMinutes,
            ParentNamespaceId = entity.ParentNamespaceId,
            Number = entity.Number,
            DefaultOutputSetDownstreamRestriction = entity.DefaultOutputSetDownstreamRestriction,
            DefaultOutputSetDownstreamRestrictionExemption = entity.DefaultOutputSetDownstreamRestrictionExemption,
            IgnoreInheritedExtraFiles = entity.IgnoreInheritedExtraFiles,
            IgnoreInheritedFlags = entity.IgnoreInheritedFlags,
            IgnoreInheritedHooks = entity.IgnoreInheritedHooks,
            IgnoreInheritedPolicies = entity.IgnoreInheritedPolicies,
            IgnoreInheritedMissions = entity.IgnoreInheritedMissions,
            IgnoreInheritedIntegrationEvents = entity.IgnoreInheritedIntegrationEvents,
            IgnoreInheritedTriggerPaths = entity.IgnoreInheritedTriggerPaths,
            OverrideOnCleanInitEnabled = entity.OverrideOnCleanInitEnabled,
            OverrideOnTriggerPathFilterEnabled = entity.OverrideOnTriggerPathFilterEnabled,
            OverrideOnApplyApprovalThreshold = entity.OverrideOnApplyApprovalThreshold,
            OverrideOnDestroyApprovalThreshold = entity.OverrideOnDestroyApprovalThreshold,
            OverrideOnStateMigrationApprovalThreshold = entity.OverrideOnStateMigrationApprovalThreshold,
            OverrideOnApprovalTimeoutMinutes = entity.OverrideOnApprovalTimeoutMinutes,
            OverrideOnEngine = entity.OverrideOnEngine,
            OverrideOnDriftCheckEnabled = entity.OverrideOnDriftCheckEnabled,
            OverrideOnDriftCheckIntervalMinutes = entity.OverrideOnDriftCheckIntervalMinutes,
            OverrideOnOutputSetDownstreamRestriction = entity.OverrideOnOutputSetDownstreamRestriction,
            OverrideOnOutputSetDownstreamRestrictionExemption = entity.OverrideOnOutputSetDownstreamRestrictionExemption,
        };
    }

    public static NamespaceMetadataReadDto ToMetadataDto(NamespaceMetadata view)
    {
        return new NamespaceMetadataReadDto
        {
            Id = view.Id,
            Name = view.Name,
            StackId = view.RootId,
        };
    }

    public static void UpdateEntity(Namespace entity, NamespaceUpdateDto dto)
    {
        entity.Name = dto.Name;
        entity.DefaultCleanInitEnabled = dto.DefaultCleanInitEnabled;
        entity.DefaultTriggerPathFilterEnabled = dto.DefaultTriggerPathFilterEnabled;
        entity.DefaultApplyApprovalThreshold = dto.DefaultApplyApprovalThreshold;
        entity.DefaultDestroyApprovalThreshold = dto.DefaultDestroyApprovalThreshold;
        entity.DefaultStateMigrationApprovalThreshold = dto.DefaultStateMigrationApprovalThreshold;
        entity.DefaultApprovalTimeoutMinutes = dto.DefaultApprovalTimeoutMinutes;
        entity.TriggerBehaviourOnModified = dto.TriggerBehaviourOnModified;
        entity.DefaultEngine = dto.DefaultEngine;
        entity.DefaultDriftCheckEnabled = dto.DefaultDriftCheckEnabled;
        entity.DefaultDriftCheckIntervalMinutes = dto.DefaultDriftCheckIntervalMinutes;
        // A caller that names only a Stack does not know the parent, so the parent stays.
        if (dto.ParentNamespaceId != null || dto.StackId == null)
            entity.ParentNamespaceId = dto.ParentNamespaceId;
        entity.DefaultOutputSetDownstreamRestriction = dto.DefaultOutputSetDownstreamRestriction;
        entity.DefaultOutputSetDownstreamRestrictionExemption = dto.DefaultOutputSetDownstreamRestrictionExemption;
        entity.IgnoreInheritedExtraFiles = dto.IgnoreInheritedExtraFiles;
        entity.IgnoreInheritedFlags = dto.IgnoreInheritedFlags;
        entity.IgnoreInheritedHooks = dto.IgnoreInheritedHooks;
        entity.IgnoreInheritedPolicies = dto.IgnoreInheritedPolicies;
        entity.IgnoreInheritedMissions = dto.IgnoreInheritedMissions;
        entity.IgnoreInheritedIntegrationEvents = dto.IgnoreInheritedIntegrationEvents;
        entity.IgnoreInheritedTriggerPaths = dto.IgnoreInheritedTriggerPaths;
        entity.OverrideOnCleanInitEnabled = dto.OverrideOnCleanInitEnabled;
        entity.OverrideOnTriggerPathFilterEnabled = dto.OverrideOnTriggerPathFilterEnabled;
        entity.OverrideOnApplyApprovalThreshold = dto.OverrideOnApplyApprovalThreshold;
        entity.OverrideOnDestroyApprovalThreshold = dto.OverrideOnDestroyApprovalThreshold;
        entity.OverrideOnStateMigrationApprovalThreshold = dto.OverrideOnStateMigrationApprovalThreshold;
        entity.OverrideOnApprovalTimeoutMinutes = dto.OverrideOnApprovalTimeoutMinutes;
        entity.OverrideOnEngine = dto.OverrideOnEngine;
        entity.OverrideOnDriftCheckEnabled = dto.OverrideOnDriftCheckEnabled;
        entity.OverrideOnDriftCheckIntervalMinutes = dto.OverrideOnDriftCheckIntervalMinutes;
        entity.OverrideOnOutputSetDownstreamRestriction = dto.OverrideOnOutputSetDownstreamRestriction;
        entity.OverrideOnOutputSetDownstreamRestrictionExemption = dto.OverrideOnOutputSetDownstreamRestrictionExemption;
    }
}
