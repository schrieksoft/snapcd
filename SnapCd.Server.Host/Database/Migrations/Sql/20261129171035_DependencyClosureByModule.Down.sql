-- SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
-- Copyright (c) 2026 Karl Schriek / Schrieksoft.
-- No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
-- embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
-- system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
-- Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
-- for terms covering either use.

SET QUOTED_IDENTIFIER ON;
GO

DROP TABLE IF EXISTS RecursiveDependencyEdges;
GO

CREATE TABLE RecursiveDependencyEdges (
    RootModuleId uniqueidentifier NOT NULL,
    RootOrganizationId uniqueidentifier NOT NULL,
    RootModuleName nvarchar(450) NOT NULL,
    RootNamespaceId uniqueidentifier NOT NULL,
    RootNamespaceName nvarchar(450) NOT NULL,
    RootStackId uniqueidentifier NOT NULL,
    RootStackName nvarchar(450) NOT NULL,
    RootDisplayName nvarchar(MAX) NOT NULL,
    DefinedModuleId uniqueidentifier NOT NULL,
    DefinedOrganizationId uniqueidentifier NOT NULL,
    DefinedModuleName nvarchar(450) NOT NULL,
    DefinedNamespaceId uniqueidentifier NOT NULL,
    DefinedNamespaceName nvarchar(450) NOT NULL,
    DefinedStackId uniqueidentifier NOT NULL,
    DefinedStackName nvarchar(450) NOT NULL,
    DefinedDisplayName nvarchar(MAX) NOT NULL,
    ReferencedModuleId uniqueidentifier NOT NULL,
    ReferencedOrganizationId uniqueidentifier NOT NULL,
    ReferencedModuleName nvarchar(450) NOT NULL,
    ReferencedNamespaceId uniqueidentifier NOT NULL,
    ReferencedNamespaceName nvarchar(450) NOT NULL,
    ReferencedStackId uniqueidentifier NOT NULL,
    ReferencedStackName nvarchar(450) NOT NULL,
    ReferencedDisplayName nvarchar(MAX) NOT NULL,
    Depth int NOT NULL,
    OrganizationId uniqueidentifier NOT NULL,
    Direction tinyint NOT NULL
);
GO

CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Apply_RootModule ON RecursiveDependencyEdges (Direction, RootModuleId) INCLUDE (DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(1));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Destroy_RootModule ON RecursiveDependencyEdges (Direction, RootModuleId) INCLUDE (DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(2));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Apply_DefinedNamespace ON RecursiveDependencyEdges (Direction, DefinedNamespaceId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(1));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Apply_ReferencedNamespace ON RecursiveDependencyEdges (Direction, ReferencedNamespaceId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(1));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Destroy_DefinedNamespace ON RecursiveDependencyEdges (Direction, DefinedNamespaceId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(2));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Destroy_ReferencedNamespace ON RecursiveDependencyEdges (Direction, ReferencedNamespaceId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(2));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Apply_DefinedStack ON RecursiveDependencyEdges (Direction, DefinedStackId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(1));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Apply_ReferencedStack ON RecursiveDependencyEdges (Direction, ReferencedStackId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(1));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Destroy_DefinedStack ON RecursiveDependencyEdges (Direction, DefinedStackId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(2));
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Destroy_ReferencedStack ON RecursiveDependencyEdges (Direction, ReferencedStackId) INCLUDE (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId) WHERE ([Direction]=(2));
GO

CREATE OR ALTER PROCEDURE sp_RecomputeRecursiveDependencyEdges
    @StackId UNIQUEIDENTIFIER = NULL,
    @AffectedRoots dbo.GuidList READONLY
AS
BEGIN
    SET NOCOUNT ON;

    -- An empty @AffectedRoots means "every root in scope"; callers that know which roots a change
    -- can reach pass them so the rebuild touches those instead of the whole stack.
    DECLARE @scoped BIT = CASE WHEN EXISTS (SELECT 1 FROM @AffectedRoots) THEN 1 ELSE 0 END;

    -- A rebuild rewrites the closure for the whole stack, so two of them for one stack deadlock
    -- against each other and against the edge writes that triggered them. Serialize per stack.
    IF @StackId IS NOT NULL AND @@TRANCOUNT > 0
    BEGIN
        DECLARE @lockRes NVARCHAR(255) = 'RecursiveClosure:' + CAST(@StackId AS CHAR(36));
        DECLARE @rc INT;
        EXEC @rc = sp_getapplock @Resource = @lockRes, @LockMode = 'Exclusive',
                                 @LockOwner = 'Transaction', @LockTimeout = 30000;
        IF @rc < 0 THROW 51000, 'Timed out acquiring dependency closure lock.', 1;
    END

    CREATE TABLE #ModuleMap (ModuleId UNIQUEIDENTIFIER PRIMARY KEY, Seq INT NOT NULL);
    INSERT INTO #ModuleMap (ModuleId, Seq)
    SELECT m.Id, ROW_NUMBER() OVER (ORDER BY m.Id)
    FROM Modules m
    INNER JOIN Namespaces ns ON ns.Id = m.NamespaceId
    WHERE @StackId IS NULL OR ns.StackId = @StackId;

    -- Roots whose closure rows are rebuilt below. Traversal still needs every module in the
    -- stack in #ModuleMap, because a path from an affected root may pass through any of them.
    CREATE TABLE #Roots (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);
    IF @scoped = 1
        INSERT INTO #Roots (ModuleId)
        SELECT r.Id FROM @AffectedRoots r WHERE EXISTS (SELECT 1 FROM #ModuleMap mm WHERE mm.ModuleId = r.Id);
    ELSE
        INSERT INTO #Roots (ModuleId) SELECT ModuleId FROM #ModuleMap;

    IF @StackId IS NULL AND @scoped = 0
        TRUNCATE TABLE RecursiveDependencyEdges;
    ELSE
        DELETE rde
        FROM RecursiveDependencyEdges rde
        WHERE rde.RootModuleId IN (SELECT ModuleId FROM #Roots);

    -- Apply direction: root = DefinedModuleId, walk Defined->Referenced
    WITH ApplyClosure AS (
        SELECT
            de.DefinedModuleId AS RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            1 AS Depth,
            CAST('|' + CAST(dm.Seq AS VARCHAR(10)) + '|' + CAST(rm.Seq AS VARCHAR(10)) + '|' AS VARCHAR(MAX)) AS VisitedPath
        FROM DependencyEdges de
        INNER JOIN #ModuleMap dm ON dm.ModuleId = de.DefinedModuleId
        INNER JOIN #ModuleMap rm ON rm.ModuleId = de.ReferencedModuleId
        WHERE EXISTS (SELECT 1 FROM #Roots rt WHERE rt.ModuleId = de.DefinedModuleId)

        UNION ALL

        SELECT
            ac.RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            ac.Depth + 1,
            CAST(ac.VisitedPath + CAST(rm.Seq AS VARCHAR(10)) + '|' AS VARCHAR(MAX))
        FROM ApplyClosure ac
        INNER JOIN DependencyEdges de ON ac.ReferencedModuleId = de.DefinedModuleId
        INNER JOIN #ModuleMap rm ON rm.ModuleId = de.ReferencedModuleId
        WHERE CHARINDEX('|' + CAST(rm.Seq AS VARCHAR(10)) + '|', ac.VisitedPath) = 0
    )
    INSERT INTO RecursiveDependencyEdges (
        RootModuleId, RootOrganizationId, RootModuleName, RootNamespaceId, RootNamespaceName, RootStackId, RootStackName, RootDisplayName,
        DefinedModuleId, DefinedOrganizationId, DefinedModuleName, DefinedNamespaceId, DefinedNamespaceName, DefinedStackId, DefinedStackName, DefinedDisplayName,
        ReferencedModuleId, ReferencedOrganizationId, ReferencedModuleName, ReferencedNamespaceId, ReferencedNamespaceName, ReferencedStackId, ReferencedStackName, ReferencedDisplayName,
        Depth, OrganizationId, Direction)
    SELECT
        ac.RootModuleId, m_root.OrganizationId, m_root.Name, m_root.NamespaceId, ns_root.Name, ns_root.StackId, st_root.Name,
        CONCAT(st_root.Name, '/', ns_root.Name, '/', m_root.Name),
        ac.DefinedModuleId, m_def.OrganizationId, m_def.Name, m_def.NamespaceId, ns_def.Name, ns_def.StackId, st_def.Name,
        CONCAT(st_def.Name, '/', ns_def.Name, '/', m_def.Name),
        ac.ReferencedModuleId, m_ref.OrganizationId, m_ref.Name, m_ref.NamespaceId, ns_ref.Name, ns_ref.StackId, st_ref.Name,
        CONCAT(st_ref.Name, '/', ns_ref.Name, '/', m_ref.Name),
        ac.Depth, ac.OrganizationId, 1
    FROM ApplyClosure ac
    INNER JOIN Modules m_root ON m_root.Id = ac.RootModuleId
    INNER JOIN Namespaces ns_root ON ns_root.Id = m_root.NamespaceId
    INNER JOIN Stacks st_root ON st_root.Id = ns_root.StackId
    INNER JOIN Modules m_def ON m_def.Id = ac.DefinedModuleId
    INNER JOIN Namespaces ns_def ON ns_def.Id = m_def.NamespaceId
    INNER JOIN Stacks st_def ON st_def.Id = ns_def.StackId
    INNER JOIN Modules m_ref ON m_ref.Id = ac.ReferencedModuleId
    INNER JOIN Namespaces ns_ref ON ns_ref.Id = m_ref.NamespaceId
    INNER JOIN Stacks st_ref ON st_ref.Id = ns_ref.StackId
    OPTION (MAXRECURSION 0);

    -- Destroy direction: root = ReferencedModuleId, walk Referenced->Defined
    WITH DestroyClosure AS (
        SELECT
            de.ReferencedModuleId AS RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            1 AS Depth,
            CAST('|' + CAST(rm.Seq AS VARCHAR(10)) + '|' + CAST(dm.Seq AS VARCHAR(10)) + '|' AS VARCHAR(MAX)) AS VisitedPath
        FROM DependencyEdges de
        INNER JOIN #ModuleMap dm ON dm.ModuleId = de.DefinedModuleId
        INNER JOIN #ModuleMap rm ON rm.ModuleId = de.ReferencedModuleId
        WHERE EXISTS (SELECT 1 FROM #Roots rt WHERE rt.ModuleId = de.ReferencedModuleId)

        UNION ALL

        SELECT
            dc.RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            dc.Depth + 1,
            CAST(dc.VisitedPath + CAST(dm.Seq AS VARCHAR(10)) + '|' AS VARCHAR(MAX))
        FROM DestroyClosure dc
        INNER JOIN DependencyEdges de ON dc.DefinedModuleId = de.ReferencedModuleId
        INNER JOIN #ModuleMap dm ON dm.ModuleId = de.DefinedModuleId
        WHERE CHARINDEX('|' + CAST(dm.Seq AS VARCHAR(10)) + '|', dc.VisitedPath) = 0
    )
    INSERT INTO RecursiveDependencyEdges (
        RootModuleId, RootOrganizationId, RootModuleName, RootNamespaceId, RootNamespaceName, RootStackId, RootStackName, RootDisplayName,
        DefinedModuleId, DefinedOrganizationId, DefinedModuleName, DefinedNamespaceId, DefinedNamespaceName, DefinedStackId, DefinedStackName, DefinedDisplayName,
        ReferencedModuleId, ReferencedOrganizationId, ReferencedModuleName, ReferencedNamespaceId, ReferencedNamespaceName, ReferencedStackId, ReferencedStackName, ReferencedDisplayName,
        Depth, OrganizationId, Direction)
    SELECT
        dc.RootModuleId, m_root.OrganizationId, m_root.Name, m_root.NamespaceId, ns_root.Name, ns_root.StackId, st_root.Name,
        CONCAT(st_root.Name, '/', ns_root.Name, '/', m_root.Name),
        dc.DefinedModuleId, m_def.OrganizationId, m_def.Name, m_def.NamespaceId, ns_def.Name, ns_def.StackId, st_def.Name,
        CONCAT(st_def.Name, '/', ns_def.Name, '/', m_def.Name),
        dc.ReferencedModuleId, m_ref.OrganizationId, m_ref.Name, m_ref.NamespaceId, ns_ref.Name, ns_ref.StackId, st_ref.Name,
        CONCAT(st_ref.Name, '/', ns_ref.Name, '/', m_ref.Name),
        dc.Depth, dc.OrganizationId, 2
    FROM DestroyClosure dc
    INNER JOIN Modules m_root ON m_root.Id = dc.RootModuleId
    INNER JOIN Namespaces ns_root ON ns_root.Id = m_root.NamespaceId
    INNER JOIN Stacks st_root ON st_root.Id = ns_root.StackId
    INNER JOIN Modules m_def ON m_def.Id = dc.DefinedModuleId
    INNER JOIN Namespaces ns_def ON ns_def.Id = m_def.NamespaceId
    INNER JOIN Stacks st_def ON st_def.Id = ns_def.StackId
    INNER JOIN Modules m_ref ON m_ref.Id = dc.ReferencedModuleId
    INNER JOIN Namespaces ns_ref ON ns_ref.Id = m_ref.NamespaceId
    INNER JOIN Stacks st_ref ON st_ref.Id = ns_ref.StackId
    OPTION (MAXRECURSION 0);

    DROP TABLE #ModuleMap;
    DROP TABLE #Roots;
END;
GO

CREATE OR ALTER TRIGGER trg_DependencyEdges_RecursiveClosure
ON DependencyEdges
AFTER INSERT, DELETE, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @stackIds TABLE (StackId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY);
    INSERT INTO @stackIds (StackId)
    SELECT DISTINCT ns.StackId
    FROM (
        SELECT DefinedModuleId FROM inserted
        UNION
        SELECT DefinedModuleId FROM deleted
    ) affected
    INNER JOIN Modules m ON m.Id = affected.DefinedModuleId
    INNER JOIN Namespaces ns ON ns.Id = m.NamespaceId;

    -- Roots whose closure a changed edge can invalidate: apply-direction roots reach the defined
    -- module, destroy-direction roots are reachable from the referenced one, and both endpoints are
    -- roots of their own. Read before the rebuild deletes anything, since it uses the old closure.
    DECLARE @affectedRoots dbo.GuidList;
    INSERT INTO @affectedRoots (Id)
    SELECT DISTINCT Id FROM (
        SELECT DefinedModuleId AS Id FROM inserted
        UNION SELECT DefinedModuleId FROM deleted
        UNION SELECT ReferencedModuleId FROM inserted
        UNION SELECT ReferencedModuleId FROM deleted
        UNION
        SELECT r.RootModuleId FROM RecursiveDependencyEdges r
        WHERE r.Direction = 1
          AND r.ReferencedModuleId IN (SELECT DefinedModuleId FROM inserted
                                       UNION SELECT DefinedModuleId FROM deleted)
        UNION
        SELECT r.RootModuleId FROM RecursiveDependencyEdges r
        WHERE r.Direction = 2
          AND r.DefinedModuleId IN (SELECT ReferencedModuleId FROM inserted
                                    UNION SELECT ReferencedModuleId FROM deleted)
    ) x
    WHERE Id IS NOT NULL;

    DECLARE @stackId UNIQUEIDENTIFIER;
    DECLARE stack_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT StackId FROM @stackIds;

    OPEN stack_cursor;
    FETCH NEXT FROM stack_cursor INTO @stackId;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC sp_RecomputeRecursiveDependencyEdges @StackId = @stackId, @AffectedRoots = @affectedRoots;
        FETCH NEXT FROM stack_cursor INTO @stackId;
    END;
    CLOSE stack_cursor;
    DEALLOCATE stack_cursor;
END;
GO

CREATE OR ALTER PROCEDURE sp_RefreshClosureDisplayNames
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE r SET r.RootDisplayName = CONCAT(r.RootStackName, '/', r.RootNamespaceName, '/', r.RootModuleName)
    FROM RecursiveDependencyEdges r
    WHERE r.RootDisplayName <> CONCAT(r.RootStackName, '/', r.RootNamespaceName, '/', r.RootModuleName);

    UPDATE r SET r.DefinedDisplayName = CONCAT(r.DefinedStackName, '/', r.DefinedNamespaceName, '/', r.DefinedModuleName)
    FROM RecursiveDependencyEdges r
    WHERE r.DefinedDisplayName <> CONCAT(r.DefinedStackName, '/', r.DefinedNamespaceName, '/', r.DefinedModuleName);

    UPDATE r SET r.ReferencedDisplayName = CONCAT(r.ReferencedStackName, '/', r.ReferencedNamespaceName, '/', r.ReferencedModuleName)
    FROM RecursiveDependencyEdges r
    WHERE r.ReferencedDisplayName <> CONCAT(r.ReferencedStackName, '/', r.ReferencedNamespaceName, '/', r.ReferencedModuleName);
END;
GO

CREATE OR ALTER TRIGGER trg_Namespaces_ClosureNames
ON Namespaces
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Name)
        RETURN;

    DECLARE @stacks TABLE (StackId UNIQUEIDENTIFIER);
    INSERT INTO @stacks (StackId) SELECT DISTINCT StackId FROM inserted;

    -- Lock owner is the transaction, so this is meaningless outside one.
    IF @@TRANCOUNT > 0
    BEGIN
        DECLARE @lockRes NVARCHAR(255);
        DECLARE @rc INT;
        DECLARE stack_lock_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT DISTINCT CAST(StackId AS CHAR(36)) FROM @stacks WHERE StackId IS NOT NULL;
        DECLARE @stackKey CHAR(36);
        OPEN stack_lock_cursor;
        FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @lockRes = 'RecursiveClosure:' + @stackKey;
            EXEC @rc = sp_getapplock @Resource = @lockRes, @LockMode = 'Exclusive',
                                     @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @rc < 0 THROW 51000, 'Timed out acquiring dependency closure lock.', 1;
            FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        END;
        CLOSE stack_lock_cursor;
        DEALLOCATE stack_lock_cursor;
    END

    UPDATE r SET r.RootNamespaceName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.RootNamespaceId
    WHERE r.RootNamespaceName <> i.Name;

    UPDATE r SET r.DefinedNamespaceName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.DefinedNamespaceId
    WHERE r.DefinedNamespaceName <> i.Name;

    UPDATE r SET r.ReferencedNamespaceName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.ReferencedNamespaceId
    WHERE r.ReferencedNamespaceName <> i.Name;

    EXEC sp_RefreshClosureDisplayNames;
END;
GO

CREATE OR ALTER TRIGGER trg_Stacks_ClosureNames
ON Stacks
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Name)
        RETURN;

    DECLARE @stacks TABLE (StackId UNIQUEIDENTIFIER);
    INSERT INTO @stacks (StackId) SELECT DISTINCT Id FROM inserted;

    -- Lock owner is the transaction, so this is meaningless outside one.
    IF @@TRANCOUNT > 0
    BEGIN
        DECLARE @lockRes NVARCHAR(255);
        DECLARE @rc INT;
        DECLARE stack_lock_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT DISTINCT CAST(StackId AS CHAR(36)) FROM @stacks WHERE StackId IS NOT NULL;
        DECLARE @stackKey CHAR(36);
        OPEN stack_lock_cursor;
        FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @lockRes = 'RecursiveClosure:' + @stackKey;
            EXEC @rc = sp_getapplock @Resource = @lockRes, @LockMode = 'Exclusive',
                                     @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @rc < 0 THROW 51000, 'Timed out acquiring dependency closure lock.', 1;
            FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        END;
        CLOSE stack_lock_cursor;
        DEALLOCATE stack_lock_cursor;
    END

    UPDATE r SET r.RootStackName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.RootStackId
    WHERE r.RootStackName <> i.Name;

    UPDATE r SET r.DefinedStackName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.DefinedStackId
    WHERE r.DefinedStackName <> i.Name;

    UPDATE r SET r.ReferencedStackName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.ReferencedStackId
    WHERE r.ReferencedStackName <> i.Name;

    EXEC sp_RefreshClosureDisplayNames;
END;
GO

-- Modules already has trg_Modules_ModuleState for INSERT and DELETE. This is a second
-- trigger on the same table for UPDATE only; the two cover disjoint events.
CREATE OR ALTER TRIGGER trg_Modules_ClosureNames
ON Modules
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(Name)
        RETURN;

    DECLARE @stacks TABLE (StackId UNIQUEIDENTIFIER);
    INSERT INTO @stacks (StackId)
    SELECT DISTINCT ns.StackId FROM inserted i
    INNER JOIN Namespaces ns ON ns.Id = i.NamespaceId;

    -- Lock owner is the transaction, so this is meaningless outside one.
    IF @@TRANCOUNT > 0
    BEGIN
        DECLARE @lockRes NVARCHAR(255);
        DECLARE @rc INT;
        DECLARE stack_lock_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT DISTINCT CAST(StackId AS CHAR(36)) FROM @stacks WHERE StackId IS NOT NULL;
        DECLARE @stackKey CHAR(36);
        OPEN stack_lock_cursor;
        FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @lockRes = 'RecursiveClosure:' + @stackKey;
            EXEC @rc = sp_getapplock @Resource = @lockRes, @LockMode = 'Exclusive',
                                     @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @rc < 0 THROW 51000, 'Timed out acquiring dependency closure lock.', 1;
            FETCH NEXT FROM stack_lock_cursor INTO @stackKey;
        END;
        CLOSE stack_lock_cursor;
        DEALLOCATE stack_lock_cursor;
    END

    UPDATE r SET r.RootModuleName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.RootModuleId
    WHERE r.RootModuleName <> i.Name;

    UPDATE r SET r.DefinedModuleName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.DefinedModuleId
    WHERE r.DefinedModuleName <> i.Name;

    UPDATE r SET r.ReferencedModuleName = i.Name
    FROM RecursiveDependencyEdges r
    INNER JOIN inserted i ON i.Id = r.ReferencedModuleId
    WHERE r.ReferencedModuleName <> i.Name;

    EXEC sp_RefreshClosureDisplayNames;
END;
GO


DECLARE @none dbo.GuidList;
EXEC sp_RecomputeRecursiveDependencyEdges @StackId = NULL, @AffectedRoots = @none;
GO
