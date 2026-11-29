-- SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
-- Copyright (c) 2026 Karl Schriek / Schrieksoft.
-- No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
-- embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
-- system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
-- Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
-- for terms covering either use.

-- Each Stack gets a root Namespace carrying the Stack's own id, and what belonged to the Stack is
-- given to that Namespace. The Stack rows stay.

INSERT INTO dbo.Namespaces
    (Id, OrganizationId, StackId, ParentNamespaceId, Name, TriggerBehaviourOnModified,
     DefaultOutputSetDownstreamRestriction, DefaultOutputRestrictionExemption,
     IgnoreInheritedExtraFiles, IgnoreInheritedFlags, IgnoreInheritedHooks, IgnoreInheritedIntegrationEvents,
     IgnoreInheritedMissions, IgnoreInheritedPolicies, IgnoreInheritedTriggerPaths,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT s.Id, s.OrganizationId, s.Id, NULL, s.Name, s.TriggerBehaviourOnModified,
       N'All', N'OwnNamespaceAndDescendants',
       0, 0, 0, 0, 0, 0, 0,
       s.CreatedBy, s.CreatedByAgentId, s.CreatedByPrincipalDiscriminator, s.CreatedDateTime,
       s.ModifiedBy, s.ModifiedByAgentId, s.ModifiedByPrincipalDiscriminator, s.ModifiedDateTime
FROM dbo.Stacks s
WHERE NOT EXISTS (SELECT 1 FROM dbo.Namespaces n WHERE n.Id = s.Id);
GO

-- A Namespace that already carries its Stack's id is that Stack's root, and gets the same boundary.
UPDATE n
SET DefaultOutputSetDownstreamRestriction = ISNULL(n.DefaultOutputSetDownstreamRestriction, N'All'),
    DefaultOutputRestrictionExemption = ISNULL(n.DefaultOutputRestrictionExemption, N'OwnNamespaceAndDescendants')
FROM dbo.Namespaces n
WHERE n.Id = n.StackId AND n.ParentNamespaceId IS NULL;
GO

UPDATE n
SET ParentNamespaceId = n.StackId
FROM dbo.Namespaces n
WHERE n.ParentNamespaceId IS NULL AND n.Id <> n.StackId;
GO

-- Each copy keeps the id of the row it was made from, so an id held outside the server still resolves.
INSERT INTO dbo.NamespaceRoleAssignments
    (Id, OrganizationId, NamespaceId, PrincipalDiscriminator, UserId, GroupId, ServicePrincipalId, RoleName,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT ra.Id, ra.OrganizationId, ra.StackId, ra.PrincipalDiscriminator, ra.UserId, ra.GroupId, ra.ServicePrincipalId,
       CASE ra.RoleName WHEN N'NamespaceCreator' THEN N'NestedNamespaceCreator' ELSE ra.RoleName END,
       ra.CreatedBy, ra.CreatedByAgentId, ra.CreatedByPrincipalDiscriminator, ra.CreatedDateTime,
       ra.ModifiedBy, ra.ModifiedByAgentId, ra.ModifiedByPrincipalDiscriminator, ra.ModifiedDateTime
FROM dbo.StackRoleAssignments ra
WHERE NOT EXISTS (SELECT 1 FROM dbo.NamespaceRoleAssignments c WHERE c.Id = ra.Id);
GO

-- A supply to a Stack reaches every Namespace in it, so the copy is inherited.
INSERT INTO dbo.RunnerNamespaceSupplies
    (Id, OrganizationId, RunnerId, NamespaceId, InheritedByDescendants,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT x.Id, x.OrganizationId, x.RunnerId, x.StackId, 1,
       x.CreatedBy, x.CreatedByAgentId, x.CreatedByPrincipalDiscriminator, x.CreatedDateTime,
       x.ModifiedBy, x.ModifiedByAgentId, x.ModifiedByPrincipalDiscriminator, x.ModifiedDateTime
FROM dbo.RunnerStackSupplies x
WHERE NOT EXISTS (SELECT 1 FROM dbo.RunnerNamespaceSupplies c
                  WHERE c.Id = x.Id OR (c.NamespaceId = x.StackId AND c.RunnerId = x.RunnerId AND c.OrganizationId = x.OrganizationId));
GO

UPDATE c
SET InheritedByDescendants = 1
FROM dbo.RunnerNamespaceSupplies c
JOIN dbo.RunnerStackSupplies x ON c.NamespaceId = x.StackId AND c.RunnerId = x.RunnerId AND c.OrganizationId = x.OrganizationId;
GO

INSERT INTO dbo.AgentNamespaceSupplies
    (Id, OrganizationId, AgentId, NamespaceId, InheritedByDescendants,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT x.Id, x.OrganizationId, x.AgentId, x.StackId, 1,
       x.CreatedBy, x.CreatedByAgentId, x.CreatedByPrincipalDiscriminator, x.CreatedDateTime,
       x.ModifiedBy, x.ModifiedByAgentId, x.ModifiedByPrincipalDiscriminator, x.ModifiedDateTime
FROM dbo.AgentStackSupplies x
WHERE NOT EXISTS (SELECT 1 FROM dbo.AgentNamespaceSupplies c
                  WHERE c.Id = x.Id OR (c.NamespaceId = x.StackId AND c.AgentId = x.AgentId AND c.OrganizationId = x.OrganizationId));
GO

UPDATE c
SET InheritedByDescendants = 1
FROM dbo.AgentNamespaceSupplies c
JOIN dbo.AgentStackSupplies x ON c.NamespaceId = x.StackId AND c.AgentId = x.AgentId AND c.OrganizationId = x.OrganizationId;
GO

INSERT INTO dbo.IntegrationNamespaceSupplies
    (Id, OrganizationId, IntegrationId, NamespaceId, InheritedByDescendants,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT x.Id, x.OrganizationId, x.IntegrationId, x.StackId, 1,
       x.CreatedBy, x.CreatedByAgentId, x.CreatedByPrincipalDiscriminator, x.CreatedDateTime,
       x.ModifiedBy, x.ModifiedByAgentId, x.ModifiedByPrincipalDiscriminator, x.ModifiedDateTime
FROM dbo.IntegrationStackSupplies x
WHERE NOT EXISTS (SELECT 1 FROM dbo.IntegrationNamespaceSupplies c
                  WHERE c.Id = x.Id OR (c.NamespaceId = x.StackId AND c.IntegrationId = x.IntegrationId AND c.OrganizationId = x.OrganizationId));
GO

UPDATE c
SET InheritedByDescendants = 1
FROM dbo.IntegrationNamespaceSupplies c
JOIN dbo.IntegrationStackSupplies x ON c.NamespaceId = x.StackId AND c.IntegrationId = x.IntegrationId AND c.OrganizationId = x.OrganizationId;
GO

INSERT INTO dbo.NamespaceMissions
    (Id, OrganizationId, AgentId, NamespaceId, MissionType, SidecarName, IsDisabled,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT x.Id, x.OrganizationId, x.AgentId, x.StackId, x.MissionType, x.SidecarName, x.IsDisabled,
       x.CreatedBy, x.CreatedByAgentId, x.CreatedByPrincipalDiscriminator, x.CreatedDateTime,
       x.ModifiedBy, x.ModifiedByAgentId, x.ModifiedByPrincipalDiscriminator, x.ModifiedDateTime
FROM dbo.StackMissions x
WHERE NOT EXISTS (SELECT 1 FROM dbo.NamespaceMissions c
                  WHERE c.Id = x.Id OR (c.NamespaceId = x.StackId AND c.AgentId = x.AgentId
                                        AND c.OrganizationId = x.OrganizationId AND c.MissionType = x.MissionType));
GO

INSERT INTO dbo.NamespaceIntegrationEvents
    (Id, OrganizationId, IntegrationId, NamespaceId, [Trigger], Template, Filter, IsDisabled,
     CreatedBy, CreatedByAgentId, CreatedByPrincipalDiscriminator, CreatedDateTime,
     ModifiedBy, ModifiedByAgentId, ModifiedByPrincipalDiscriminator, ModifiedDateTime)
SELECT x.Id, x.OrganizationId, x.IntegrationId, x.StackId, x.[Trigger], x.Template, x.Filter, x.IsDisabled,
       x.CreatedBy, x.CreatedByAgentId, x.CreatedByPrincipalDiscriminator, x.CreatedDateTime,
       x.ModifiedBy, x.ModifiedByAgentId, x.ModifiedByPrincipalDiscriminator, x.ModifiedDateTime
FROM dbo.StackIntegrationEvents x
WHERE NOT EXISTS (SELECT 1 FROM dbo.NamespaceIntegrationEvents c
                  WHERE c.Id = x.Id OR (c.NamespaceId = x.StackId AND c.IntegrationId = x.IntegrationId
                                        AND c.OrganizationId = x.OrganizationId AND c.[Trigger] = x.[Trigger]));
GO

-- A Secret's value is stored in the vault under its own id, so the row is kept and changes owner.
-- Where the root already has a Secret of that name, the Stack's one takes a suffix: a name is unique on a Namespace.
UPDATE s
SET Discriminator = N'NamespaceSecret', NamespaceId = s.StackId, StackId = NULL,
    Name = CASE WHEN EXISTS (SELECT 1 FROM dbo.Secrets o
                             WHERE o.NamespaceId = s.StackId AND o.Name = s.Name AND o.Id <> s.Id)
                THEN s.Name + N'-stack' ELSE s.Name END
FROM dbo.Secrets s
WHERE s.Discriminator = N'StackSecret';
GO
