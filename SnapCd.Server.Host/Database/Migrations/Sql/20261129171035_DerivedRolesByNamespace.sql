-- SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
-- Copyright (c) 2026 Karl Schriek / Schrieksoft.
-- No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
-- embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
-- system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
-- Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
-- for terms covering either use.

-- Metadata read on a Runner, Agent or Integration follows the Namespaces: a role on the
-- Namespace supplied or on one above it, and on one below it where the supply is inherited.

SET QUOTED_IDENTIFIER ON;
GO

DROP TRIGGER IF EXISTS dbo.trg_StackRoleAssignments_IamMetadataReader;
GO
DROP TRIGGER IF EXISTS dbo.trg_StackRoleAssignments_SupplyMetadataReader;
GO
DROP TRIGGER IF EXISTS dbo.trg_RunnerStackSupplies_SupplyMetadataReader;
GO
DROP TRIGGER IF EXISTS dbo.trg_AgentStackSupplies_SupplyMetadataReader;
GO
DROP TRIGGER IF EXISTS dbo.trg_IntegrationStackSupplies_SupplyMetadataReader;
GO

CREATE OR ALTER PROCEDURE dbo.usp_SyncIdentityAccessMetadataReaders
    @Principals dbo.PrincipalScopeList READONLY
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM @Principals) RETURN;

    DECLARE @Qualifying TABLE (
        PrincipalId uniqueidentifier NOT NULL,
        OrganizationId uniqueidentifier NOT NULL,
        PrincipalDiscriminator nvarchar(50) NOT NULL,
        PRIMARY KEY (PrincipalId, OrganizationId, PrincipalDiscriminator));

    INSERT INTO @Qualifying (PrincipalId, OrganizationId, PrincipalDiscriminator)
    SELECT DISTINCT p.PrincipalId, p.OrganizationId, p.PrincipalDiscriminator
    FROM @Principals p
    WHERE EXISTS (
        -- directly on any scope
        SELECT 1 FROM dbo.OrganizationRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.NamespaceRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.ModuleRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.RunnerRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.AgentRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.StateStoreRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        SELECT 1 FROM dbo.IntegrationRoleAssignments r
        WHERE r.PrincipalId = p.PrincipalId AND r.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager')
        UNION ALL
        -- or through a group. RecursiveGroupMembers walks upward: RootGroupId is
        -- the group joined, GroupId a group that contains it.
        SELECT 1
        FROM dbo.GroupMembers gm
        INNER JOIN dbo.RecursiveGroupMembers rgm
            ON rgm.RootGroupId = gm.GroupId AND rgm.RootOrganizationId = gm.OrganizationId
        INNER JOIN (
            SELECT PrincipalId, OrganizationId, RoleName FROM dbo.OrganizationRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.NamespaceRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.ModuleRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.RunnerRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.AgentRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.StateStoreRoleAssignments
            UNION ALL SELECT PrincipalId, OrganizationId, RoleName FROM dbo.IntegrationRoleAssignments
        ) r ON r.PrincipalId = rgm.GroupId AND r.OrganizationId = rgm.OrganizationId
        WHERE gm.PrincipalId = p.PrincipalId
          AND gm.OrganizationId = p.OrganizationId
          AND r.RoleName IN ('Owner', 'IdentityAccessManager'));

    -- give it to those who qualify and do not hold it
    INSERT INTO dbo.DerivedOrganizationRoleAssignments
        (PrincipalId, OrganizationId, RoleName, PrincipalDiscriminator)
    SELECT q.PrincipalId, q.OrganizationId, 'IdentityAccessMetadataReader', q.PrincipalDiscriminator
    FROM @Qualifying q
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DerivedOrganizationRoleAssignments e
        WHERE e.PrincipalId = q.PrincipalId AND e.OrganizationId = q.OrganizationId
          AND e.PrincipalDiscriminator = q.PrincipalDiscriminator
          AND e.RoleName = 'IdentityAccessMetadataReader');

    -- take it from those who hold it and no longer qualify
    -- only this role: another derivation's rows are not ours to clear
    DELETE e
    FROM dbo.DerivedOrganizationRoleAssignments e
    INNER JOIN @Principals p
        ON p.PrincipalId = e.PrincipalId AND p.OrganizationId = e.OrganizationId
        AND p.PrincipalDiscriminator = e.PrincipalDiscriminator
    WHERE e.RoleName = 'IdentityAccessMetadataReader'
      AND NOT EXISTS (
        SELECT 1 FROM @Qualifying q
        WHERE q.PrincipalId = e.PrincipalId AND q.OrganizationId = e.OrganizationId
          AND q.PrincipalDiscriminator = e.PrincipalDiscriminator);
END
GO
GO

-- Runner: reconciles only the entities and principals a change touched. An empty
-- list means every one of that side.
CREATE OR ALTER PROCEDURE dbo.usp_SyncDerivedRunnerMetadataReaders
    @Entities dbo.DerivedEntityList READONLY,
    @Principals dbo.DerivedPrincipalList READONLY
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AnyEntity bit = CASE WHEN EXISTS (SELECT 1 FROM @Entities) THEN 0 ELSE 1 END;
    DECLARE @AnyPrincipal bit = CASE WHEN EXISTS (SELECT 1 FROM @Principals) THEN 0 ELSE 1 END;

    IF @AnyEntity = 1 AND @AnyPrincipal = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Runners) RETURN;

    DECLARE @Qualifying TABLE (
        EntityId uniqueidentifier NOT NULL,
        PrincipalId uniqueidentifier NOT NULL,
        OrganizationId uniqueidentifier NOT NULL,
        PrincipalDiscriminator nvarchar(50) NOT NULL,
        PRIMARY KEY (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator));

    INSERT INTO @Qualifying (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator)
    SELECT DISTINCT EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator
    FROM (
        -- a role on the Namespace supplied or on one above it; the ancestry holds a Namespace as its own ancestor
        SELECT s.RunnerId AS EntityId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.RunnerNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.RunnerId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on a Namespace below the one supplied, where the supply is inherited
        SELECT s.RunnerId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.RunnerNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.AncestorNamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.NamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE s.InheritedByDescendants = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.RunnerId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Module supplied
        SELECT s.RunnerId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.RunnerModuleSupplies s
        INNER JOIN dbo.ModuleRoleAssignments ra
            ON ra.ModuleId = s.ModuleId AND ra.OrganizationId = s.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.RunnerId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Namespace of the Module supplied or on one above it
        SELECT s.RunnerId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.RunnerModuleSupplies s
        INNER JOIN dbo.Modules m ON m.Id = s.ModuleId AND m.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = m.NamespaceId AND a.OrganizationId = m.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.RunnerId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- supplied to every Module, so any Module role reaches it
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Runners e
        INNER JOIN dbo.ModuleRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE e.IsSuppliedToAllModules = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- an organization role reaches every scope, so it reaches anything supplied
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Runners e
        INNER JOIN dbo.OrganizationRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader','StackContributor','StackReader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))
          AND (e.IsSuppliedToAllModules = 1
               OR EXISTS (SELECT 1 FROM dbo.RunnerNamespaceSupplies x WHERE x.RunnerId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.RunnerModuleSupplies x WHERE x.RunnerId = e.Id))
    ) reachable;

    -- only rows in the affected set, so an unrelated principal is left alone
    DELETE d
    FROM dbo.DerivedRunnerRoleAssignments d
    WHERE d.RoleName = 'MetadataReader'
      AND (@AnyEntity = 1 OR d.RunnerId IN (SELECT EntityId FROM @Entities))
      AND (@AnyPrincipal = 1 OR d.PrincipalId IN (SELECT PrincipalId FROM @Principals))
      AND NOT EXISTS (
        SELECT 1 FROM @Qualifying q
        WHERE q.EntityId = d.RunnerId AND q.PrincipalId = d.PrincipalId
          AND q.OrganizationId = d.OrganizationId
          AND q.PrincipalDiscriminator = d.PrincipalDiscriminator);

    INSERT INTO dbo.DerivedRunnerRoleAssignments
        (RunnerId, PrincipalId, OrganizationId, RoleName, PrincipalDiscriminator)
    SELECT q.EntityId, q.PrincipalId, q.OrganizationId, 'MetadataReader', q.PrincipalDiscriminator
    FROM @Qualifying q
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DerivedRunnerRoleAssignments d
        WHERE d.RunnerId = q.EntityId AND d.PrincipalId = q.PrincipalId
          AND d.OrganizationId = q.OrganizationId AND d.RoleName = 'MetadataReader'
          AND d.PrincipalDiscriminator = q.PrincipalDiscriminator);
END
GO

-- Agent: reconciles only the entities and principals a change touched. An empty
-- list means every one of that side.
CREATE OR ALTER PROCEDURE dbo.usp_SyncDerivedAgentMetadataReaders
    @Entities dbo.DerivedEntityList READONLY,
    @Principals dbo.DerivedPrincipalList READONLY
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AnyEntity bit = CASE WHEN EXISTS (SELECT 1 FROM @Entities) THEN 0 ELSE 1 END;
    DECLARE @AnyPrincipal bit = CASE WHEN EXISTS (SELECT 1 FROM @Principals) THEN 0 ELSE 1 END;

    IF @AnyEntity = 1 AND @AnyPrincipal = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Agents) RETURN;

    DECLARE @Qualifying TABLE (
        EntityId uniqueidentifier NOT NULL,
        PrincipalId uniqueidentifier NOT NULL,
        OrganizationId uniqueidentifier NOT NULL,
        PrincipalDiscriminator nvarchar(50) NOT NULL,
        PRIMARY KEY (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator));

    INSERT INTO @Qualifying (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator)
    SELECT DISTINCT EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator
    FROM (
        -- a role on the Namespace supplied or on one above it; the ancestry holds a Namespace as its own ancestor
        SELECT s.AgentId AS EntityId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.AgentNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.AgentId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on a Namespace below the one supplied, where the supply is inherited
        SELECT s.AgentId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.AgentNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.AncestorNamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.NamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE s.InheritedByDescendants = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.AgentId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Module supplied
        SELECT s.AgentId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.AgentModuleSupplies s
        INNER JOIN dbo.ModuleRoleAssignments ra
            ON ra.ModuleId = s.ModuleId AND ra.OrganizationId = s.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.AgentId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Namespace of the Module supplied or on one above it
        SELECT s.AgentId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.AgentModuleSupplies s
        INNER JOIN dbo.Modules m ON m.Id = s.ModuleId AND m.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = m.NamespaceId AND a.OrganizationId = m.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.AgentId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- supplied to every Module, so any Module role reaches it
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Agents e
        INNER JOIN dbo.ModuleRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE e.IsSuppliedToAllModules = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- an organization role reaches every scope, so it reaches anything supplied
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Agents e
        INNER JOIN dbo.OrganizationRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader','StackContributor','StackReader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))
          AND (e.IsSuppliedToAllModules = 1
               OR EXISTS (SELECT 1 FROM dbo.AgentNamespaceSupplies x WHERE x.AgentId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.AgentModuleSupplies x WHERE x.AgentId = e.Id))
    ) reachable;

    -- only rows in the affected set, so an unrelated principal is left alone
    DELETE d
    FROM dbo.DerivedAgentRoleAssignments d
    WHERE d.RoleName = 'MetadataReader'
      AND (@AnyEntity = 1 OR d.AgentId IN (SELECT EntityId FROM @Entities))
      AND (@AnyPrincipal = 1 OR d.PrincipalId IN (SELECT PrincipalId FROM @Principals))
      AND NOT EXISTS (
        SELECT 1 FROM @Qualifying q
        WHERE q.EntityId = d.AgentId AND q.PrincipalId = d.PrincipalId
          AND q.OrganizationId = d.OrganizationId
          AND q.PrincipalDiscriminator = d.PrincipalDiscriminator);

    INSERT INTO dbo.DerivedAgentRoleAssignments
        (AgentId, PrincipalId, OrganizationId, RoleName, PrincipalDiscriminator)
    SELECT q.EntityId, q.PrincipalId, q.OrganizationId, 'MetadataReader', q.PrincipalDiscriminator
    FROM @Qualifying q
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DerivedAgentRoleAssignments d
        WHERE d.AgentId = q.EntityId AND d.PrincipalId = q.PrincipalId
          AND d.OrganizationId = q.OrganizationId AND d.RoleName = 'MetadataReader'
          AND d.PrincipalDiscriminator = q.PrincipalDiscriminator);
END
GO

-- Integration: reconciles only the entities and principals a change touched. An empty
-- list means every one of that side.
CREATE OR ALTER PROCEDURE dbo.usp_SyncDerivedIntegrationMetadataReaders
    @Entities dbo.DerivedEntityList READONLY,
    @Principals dbo.DerivedPrincipalList READONLY
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AnyEntity bit = CASE WHEN EXISTS (SELECT 1 FROM @Entities) THEN 0 ELSE 1 END;
    DECLARE @AnyPrincipal bit = CASE WHEN EXISTS (SELECT 1 FROM @Principals) THEN 0 ELSE 1 END;

    IF @AnyEntity = 1 AND @AnyPrincipal = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Integrations) RETURN;

    DECLARE @Qualifying TABLE (
        EntityId uniqueidentifier NOT NULL,
        PrincipalId uniqueidentifier NOT NULL,
        OrganizationId uniqueidentifier NOT NULL,
        PrincipalDiscriminator nvarchar(50) NOT NULL,
        PRIMARY KEY (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator));

    INSERT INTO @Qualifying (EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator)
    SELECT DISTINCT EntityId, PrincipalId, OrganizationId, PrincipalDiscriminator
    FROM (
        -- a role on the Namespace supplied or on one above it; the ancestry holds a Namespace as its own ancestor
        SELECT s.IntegrationId AS EntityId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.IntegrationNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.IntegrationId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on a Namespace below the one supplied, where the supply is inherited
        SELECT s.IntegrationId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.IntegrationNamespaceSupplies s
        INNER JOIN dbo.NamespaceAncestors a
            ON a.AncestorNamespaceId = s.NamespaceId AND a.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.NamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE s.InheritedByDescendants = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.IntegrationId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Module supplied
        SELECT s.IntegrationId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.IntegrationModuleSupplies s
        INNER JOIN dbo.ModuleRoleAssignments ra
            ON ra.ModuleId = s.ModuleId AND ra.OrganizationId = s.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.IntegrationId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- a role on the Namespace of the Module supplied or on one above it
        SELECT s.IntegrationId, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.IntegrationModuleSupplies s
        INNER JOIN dbo.Modules m ON m.Id = s.ModuleId AND m.OrganizationId = s.OrganizationId
        INNER JOIN dbo.NamespaceAncestors a
            ON a.NamespaceId = m.NamespaceId AND a.OrganizationId = m.OrganizationId
        INNER JOIN dbo.NamespaceRoleAssignments ra
            ON ra.NamespaceId = a.AncestorNamespaceId AND ra.OrganizationId = a.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR s.IntegrationId IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- supplied to every Module, so any Module role reaches it
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Integrations e
        INNER JOIN dbo.ModuleRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE e.IsSuppliedToAllModules = 1
          AND ra.RoleName IN ('Owner','Contributor','Reader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))

        UNION

        -- an organization role reaches every scope, so it reaches anything supplied
        SELECT e.Id, ra.PrincipalId, ra.OrganizationId, ra.PrincipalDiscriminator
        FROM dbo.Integrations e
        INNER JOIN dbo.OrganizationRoleAssignments ra ON ra.OrganizationId = e.OrganizationId
        WHERE ra.RoleName IN ('Owner','Contributor','Reader','StackContributor','StackReader')
          AND (@AnyEntity = 1 OR e.Id IN (SELECT EntityId FROM @Entities))
          AND (@AnyPrincipal = 1 OR ra.PrincipalId IN (SELECT PrincipalId FROM @Principals))
          AND (e.IsSuppliedToAllModules = 1
               OR EXISTS (SELECT 1 FROM dbo.IntegrationNamespaceSupplies x WHERE x.IntegrationId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.IntegrationModuleSupplies x WHERE x.IntegrationId = e.Id))
    ) reachable;

    -- only rows in the affected set, so an unrelated principal is left alone
    DELETE d
    FROM dbo.DerivedIntegrationRoleAssignments d
    WHERE d.RoleName = 'MetadataReader'
      AND (@AnyEntity = 1 OR d.IntegrationId IN (SELECT EntityId FROM @Entities))
      AND (@AnyPrincipal = 1 OR d.PrincipalId IN (SELECT PrincipalId FROM @Principals))
      AND NOT EXISTS (
        SELECT 1 FROM @Qualifying q
        WHERE q.EntityId = d.IntegrationId AND q.PrincipalId = d.PrincipalId
          AND q.OrganizationId = d.OrganizationId
          AND q.PrincipalDiscriminator = d.PrincipalDiscriminator);

    INSERT INTO dbo.DerivedIntegrationRoleAssignments
        (IntegrationId, PrincipalId, OrganizationId, RoleName, PrincipalDiscriminator)
    SELECT q.EntityId, q.PrincipalId, q.OrganizationId, 'MetadataReader', q.PrincipalDiscriminator
    FROM @Qualifying q
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DerivedIntegrationRoleAssignments d
        WHERE d.IntegrationId = q.EntityId AND d.PrincipalId = q.PrincipalId
          AND d.OrganizationId = q.OrganizationId AND d.RoleName = 'MetadataReader'
          AND d.PrincipalDiscriminator = q.PrincipalDiscriminator);
END
GO

-- A Namespace that moves changes which Namespaces are above and below it.
CREATE OR ALTER TRIGGER dbo.trg_NamespaceAncestors_SupplyMetadataReader
ON dbo.NamespaceAncestors
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Namespaces TABLE (NamespaceId uniqueidentifier NOT NULL PRIMARY KEY);
    INSERT INTO @Namespaces (NamespaceId)
    SELECT NamespaceId FROM inserted
    UNION SELECT NamespaceId FROM deleted
    UNION SELECT AncestorNamespaceId FROM inserted
    UNION SELECT AncestorNamespaceId FROM deleted;

    IF NOT EXISTS (SELECT 1 FROM @Namespaces) RETURN;

    DECLARE @Entities dbo.DerivedEntityList;
    DECLARE @Principals dbo.DerivedPrincipalList;

    DELETE FROM @Entities;
    INSERT INTO @Entities (EntityId)
    SELECT s.RunnerId FROM dbo.RunnerNamespaceSupplies s WHERE s.NamespaceId IN (SELECT NamespaceId FROM @Namespaces)
    UNION
    SELECT s.RunnerId FROM dbo.RunnerModuleSupplies s
    INNER JOIN dbo.Modules m ON m.Id = s.ModuleId
    WHERE m.NamespaceId IN (SELECT NamespaceId FROM @Namespaces);

    IF EXISTS (SELECT 1 FROM @Entities)
        EXEC dbo.usp_SyncDerivedRunnerMetadataReaders @Entities = @Entities, @Principals = @Principals;

    DELETE FROM @Entities;
    INSERT INTO @Entities (EntityId)
    SELECT s.AgentId FROM dbo.AgentNamespaceSupplies s WHERE s.NamespaceId IN (SELECT NamespaceId FROM @Namespaces)
    UNION
    SELECT s.AgentId FROM dbo.AgentModuleSupplies s
    INNER JOIN dbo.Modules m ON m.Id = s.ModuleId
    WHERE m.NamespaceId IN (SELECT NamespaceId FROM @Namespaces);

    IF EXISTS (SELECT 1 FROM @Entities)
        EXEC dbo.usp_SyncDerivedAgentMetadataReaders @Entities = @Entities, @Principals = @Principals;

    DELETE FROM @Entities;
    INSERT INTO @Entities (EntityId)
    SELECT s.IntegrationId FROM dbo.IntegrationNamespaceSupplies s WHERE s.NamespaceId IN (SELECT NamespaceId FROM @Namespaces)
    UNION
    SELECT s.IntegrationId FROM dbo.IntegrationModuleSupplies s
    INNER JOIN dbo.Modules m ON m.Id = s.ModuleId
    WHERE m.NamespaceId IN (SELECT NamespaceId FROM @Namespaces);

    IF EXISTS (SELECT 1 FROM @Entities)
        EXEC dbo.usp_SyncDerivedIntegrationMetadataReaders @Entities = @Entities, @Principals = @Principals;
END
GO

DECLARE @Existing dbo.PrincipalScopeList;

INSERT INTO @Existing (PrincipalId, OrganizationId, PrincipalDiscriminator)
SELECT DISTINCT PrincipalId, OrganizationId, PrincipalDiscriminator
FROM (
    SELECT UserId AS PrincipalId, OrganizationId, 'User' AS PrincipalDiscriminator FROM dbo.OrganizationUsers
    UNION ALL
    SELECT Id, OrganizationId, 'ServicePrincipal' FROM dbo.ServicePrincipals
    UNION ALL
    SELECT Id, OrganizationId, 'Group' FROM dbo.Groups
) all_principals;

EXEC dbo.usp_SyncIdentityAccessMetadataReaders @Principals = @Existing;
GO

DECLARE @AllEntities dbo.DerivedEntityList;
DECLARE @AllPrincipals dbo.DerivedPrincipalList;
EXEC dbo.usp_SyncDerivedRunnerMetadataReaders @Entities = @AllEntities, @Principals = @AllPrincipals;
EXEC dbo.usp_SyncDerivedAgentMetadataReaders @Entities = @AllEntities, @Principals = @AllPrincipals;
EXEC dbo.usp_SyncDerivedIntegrationMetadataReaders @Entities = @AllEntities, @Principals = @AllPrincipals;
GO
