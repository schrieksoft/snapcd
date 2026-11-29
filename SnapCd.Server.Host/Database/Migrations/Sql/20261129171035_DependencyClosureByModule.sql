-- SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
-- Copyright (c) 2026 Karl Schriek / Schrieksoft.
-- No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
-- embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
-- system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
-- Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
-- for terms covering either use.

-- The dependency closure holds Module ids only. Names and Namespaces are joined when it is read.

SET QUOTED_IDENTIFIER ON;
GO

DROP TRIGGER IF EXISTS trg_Namespaces_ClosureNames;
GO
DROP TRIGGER IF EXISTS trg_Stacks_ClosureNames;
GO
DROP TRIGGER IF EXISTS trg_Modules_ClosureNames;
GO
DROP PROCEDURE IF EXISTS sp_RefreshClosureDisplayNames;
GO
DROP TABLE IF EXISTS RecursiveDependencyEdges;
GO

CREATE TABLE RecursiveDependencyEdges (
    RootModuleId       UNIQUEIDENTIFIER NOT NULL,
    DefinedModuleId    UNIQUEIDENTIFIER NOT NULL,
    ReferencedModuleId UNIQUEIDENTIFIER NOT NULL,
    Depth              INT NOT NULL,
    OrganizationId     UNIQUEIDENTIFIER NOT NULL,
    Direction          TINYINT NOT NULL
);
GO

CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Root
    ON RecursiveDependencyEdges (Direction, RootModuleId)
    INCLUDE (DefinedModuleId, ReferencedModuleId, Depth, OrganizationId);
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Defined
    ON RecursiveDependencyEdges (Direction, DefinedModuleId)
    INCLUDE (RootModuleId, ReferencedModuleId, Depth, OrganizationId);
GO
CREATE NONCLUSTERED INDEX IX_RecursiveDependencyEdges_Referenced
    ON RecursiveDependencyEdges (Direction, ReferencedModuleId)
    INCLUDE (RootModuleId, DefinedModuleId, Depth, OrganizationId);
GO

-- Rewrites the apply closure of @ApplyRoots and the destroy closure of @DestroyRoots.
-- @All = 1 rewrites every Module's. The caller holds the locks.
CREATE OR ALTER PROCEDURE sp_RecomputeRecursiveDependencyEdges
    @ApplyRoots dbo.GuidList READONLY,
    @DestroyRoots dbo.GuidList READONLY,
    @All BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #ApplyRoots (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);
    CREATE TABLE #DestroyRoots (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);

    IF @All = 1
    BEGIN
        TRUNCATE TABLE RecursiveDependencyEdges;
        INSERT INTO #ApplyRoots (ModuleId) SELECT DISTINCT DefinedModuleId FROM DependencyEdges;
        INSERT INTO #DestroyRoots (ModuleId) SELECT DISTINCT ReferencedModuleId FROM DependencyEdges;
    END
    ELSE
    BEGIN
        INSERT INTO #ApplyRoots (ModuleId) SELECT DISTINCT Id FROM @ApplyRoots;
        INSERT INTO #DestroyRoots (ModuleId) SELECT DISTINCT Id FROM @DestroyRoots;

        DELETE rde FROM RecursiveDependencyEdges rde
        WHERE rde.Direction = 1 AND rde.RootModuleId IN (SELECT ModuleId FROM #ApplyRoots);

        DELETE rde FROM RecursiveDependencyEdges rde
        WHERE rde.Direction = 2 AND rde.RootModuleId IN (SELECT ModuleId FROM #DestroyRoots);
    END;

    -- Apply direction: root = DefinedModuleId, walk Defined->Referenced. The path stops a cycle.
    WITH ApplyClosure AS (
        SELECT
            de.DefinedModuleId AS RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            1 AS Depth,
            CAST('|' + CAST(de.DefinedModuleId AS CHAR(36)) + '|' + CAST(de.ReferencedModuleId AS CHAR(36)) + '|' AS VARCHAR(MAX)) AS VisitedPath
        FROM DependencyEdges de
        WHERE EXISTS (SELECT 1 FROM #ApplyRoots rt WHERE rt.ModuleId = de.DefinedModuleId)

        UNION ALL

        SELECT
            ac.RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            ac.Depth + 1,
            CAST(ac.VisitedPath + CAST(de.ReferencedModuleId AS CHAR(36)) + '|' AS VARCHAR(MAX))
        FROM ApplyClosure ac
        INNER JOIN DependencyEdges de ON ac.ReferencedModuleId = de.DefinedModuleId
        WHERE CHARINDEX('|' + CAST(de.ReferencedModuleId AS CHAR(36)) + '|', ac.VisitedPath) = 0
    )
    INSERT INTO RecursiveDependencyEdges (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId, Direction)
    SELECT ac.RootModuleId, ac.DefinedModuleId, ac.ReferencedModuleId, ac.Depth, ac.OrganizationId, 1
    FROM ApplyClosure ac
    OPTION (MAXRECURSION 0);

    -- Destroy direction: root = ReferencedModuleId, walk Referenced->Defined.
    WITH DestroyClosure AS (
        SELECT
            de.ReferencedModuleId AS RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            1 AS Depth,
            CAST('|' + CAST(de.ReferencedModuleId AS CHAR(36)) + '|' + CAST(de.DefinedModuleId AS CHAR(36)) + '|' AS VARCHAR(MAX)) AS VisitedPath
        FROM DependencyEdges de
        WHERE EXISTS (SELECT 1 FROM #DestroyRoots rt WHERE rt.ModuleId = de.ReferencedModuleId)

        UNION ALL

        SELECT
            dc.RootModuleId,
            de.DefinedModuleId,
            de.ReferencedModuleId,
            de.OrganizationId,
            dc.Depth + 1,
            CAST(dc.VisitedPath + CAST(de.DefinedModuleId AS CHAR(36)) + '|' AS VARCHAR(MAX))
        FROM DestroyClosure dc
        INNER JOIN DependencyEdges de ON dc.DefinedModuleId = de.ReferencedModuleId
        WHERE CHARINDEX('|' + CAST(de.DefinedModuleId AS CHAR(36)) + '|', dc.VisitedPath) = 0
    )
    INSERT INTO RecursiveDependencyEdges (RootModuleId, DefinedModuleId, ReferencedModuleId, Depth, OrganizationId, Direction)
    SELECT dc.RootModuleId, dc.DefinedModuleId, dc.ReferencedModuleId, dc.Depth, dc.OrganizationId, 2
    FROM DestroyClosure dc
    OPTION (MAXRECURSION 0);

    DROP TABLE #ApplyRoots;
    DROP TABLE #DestroyRoots;
END;
GO

-- A changed edge Defined->Referenced rewrites the apply closure of Defined and of every Module
-- that reaches it, and the destroy closure of Referenced and of every Module it reaches.
-- Each of those Modules is locked before its closure is read, so two changes that rewrite a
-- common Module run one after the other. A lock taken by an earlier statement of the same
-- transaction is counted, so releasing here leaves it held.
CREATE OR ALTER TRIGGER trg_DependencyEdges_RecursiveClosure
ON DependencyEdges
AFTER INSERT, DELETE, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Up (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);
    CREATE TABLE #Down (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);
    CREATE TABLE #Locked (ModuleId UNIQUEIDENTIFIER PRIMARY KEY);

    SELECT DISTINCT DefinedModuleId, ReferencedModuleId
    INTO #Changed
    FROM (SELECT DefinedModuleId, ReferencedModuleId FROM inserted
          UNION
          SELECT DefinedModuleId, ReferencedModuleId FROM deleted) c;

    IF NOT EXISTS (SELECT 1 FROM #Changed)
        RETURN;

    DECLARE @moduleId UNIQUEIDENTIFIER;
    DECLARE @lockRes NVARCHAR(255);
    DECLARE @rc INT;

    WHILE 1 = 1
    BEGIN
        TRUNCATE TABLE #Up;
        TRUNCATE TABLE #Down;

        INSERT INTO #Up (ModuleId) SELECT DISTINCT DefinedModuleId FROM #Changed;
        WHILE @@ROWCOUNT > 0
            INSERT INTO #Up (ModuleId)
            SELECT DISTINCT de.DefinedModuleId
            FROM DependencyEdges de
            INNER JOIN #Up u ON u.ModuleId = de.ReferencedModuleId
            WHERE NOT EXISTS (SELECT 1 FROM #Up x WHERE x.ModuleId = de.DefinedModuleId);

        INSERT INTO #Down (ModuleId) SELECT DISTINCT ReferencedModuleId FROM #Changed;
        WHILE @@ROWCOUNT > 0
            INSERT INTO #Down (ModuleId)
            SELECT DISTINCT de.ReferencedModuleId
            FROM DependencyEdges de
            INNER JOIN #Down d ON d.ModuleId = de.DefinedModuleId
            WHERE NOT EXISTS (SELECT 1 FROM #Down x WHERE x.ModuleId = de.ReferencedModuleId);

        -- The set read while every lock was held is the set to rewrite.
        IF NOT EXISTS (SELECT 1 FROM (SELECT ModuleId FROM #Up UNION SELECT ModuleId FROM #Down) a
                       WHERE NOT EXISTS (SELECT 1 FROM #Locked l WHERE l.ModuleId = a.ModuleId))
            BREAK;

        -- Locks are only ever taken from none, in Module id order, so two sessions cannot deadlock on them.
        DECLARE release_cursor CURSOR LOCAL STATIC FORWARD_ONLY FOR
            SELECT ModuleId FROM #Locked;
        OPEN release_cursor;
        FETCH NEXT FROM release_cursor INTO @moduleId;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @lockRes = 'DependencyClosure:' + CAST(@moduleId AS CHAR(36));
            EXEC sp_releaseapplock @Resource = @lockRes, @LockOwner = 'Transaction';
            FETCH NEXT FROM release_cursor INTO @moduleId;
        END;
        CLOSE release_cursor;
        DEALLOCATE release_cursor;
        TRUNCATE TABLE #Locked;

        DECLARE lock_cursor CURSOR LOCAL STATIC FORWARD_ONLY FOR
            SELECT ModuleId FROM #Up UNION SELECT ModuleId FROM #Down ORDER BY ModuleId;
        OPEN lock_cursor;
        FETCH NEXT FROM lock_cursor INTO @moduleId;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @lockRes = 'DependencyClosure:' + CAST(@moduleId AS CHAR(36));
            EXEC @rc = sp_getapplock @Resource = @lockRes, @LockMode = 'Exclusive',
                                     @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @rc < 0 THROW 51000, 'Could not acquire the dependency closure lock.', 1;
            INSERT INTO #Locked (ModuleId) VALUES (@moduleId);
            FETCH NEXT FROM lock_cursor INTO @moduleId;
        END;
        CLOSE lock_cursor;
        DEALLOCATE lock_cursor;
    END;

    DECLARE @applyRoots dbo.GuidList;
    DECLARE @destroyRoots dbo.GuidList;
    INSERT INTO @applyRoots (Id) SELECT ModuleId FROM #Up;
    INSERT INTO @destroyRoots (Id) SELECT ModuleId FROM #Down;

    EXEC sp_RecomputeRecursiveDependencyEdges @ApplyRoots = @applyRoots, @DestroyRoots = @destroyRoots;
END;
GO

DECLARE @none dbo.GuidList;
EXEC sp_RecomputeRecursiveDependencyEdges @ApplyRoots = @none, @DestroyRoots = @none, @All = 1;
GO
