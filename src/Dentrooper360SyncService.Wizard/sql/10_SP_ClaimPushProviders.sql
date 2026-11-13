/*
    Dentrooper360 — claim pending provider push rows (slice 2a stub hydration).
    Recreate this SP against Core DDL to fill username/password/color/role/person_id.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushProviders]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushProviders] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushProviders
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL
       OR @BatchId = '00000000-0000-0000-0000-000000000000'
       OR @Limit IS NULL
       OR @Limit <= 0
    BEGIN
        THROW 55103, 'BatchId and a positive Limit are required.', 1;
    END;

    DECLARE @Claimed TABLE
    (
        OutboxId BIGINT PRIMARY KEY,
        Operation TINYINT NOT NULL,
        CoreId NVARCHAR(150) NOT NULL
    );

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit)
            o.OutboxId,
            o.Operation,
            o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'providers'
          AND o.Status IN (0, 1)
        ORDER BY o.OutboxId
    )
    UPDATE o
    SET
        Status = 1,
        BatchId = @BatchId,
        ClaimedAt = SYSUTCDATETIME(),
        CompletedAt = NULL,
        ErrorMessage = NULL
    OUTPUT
        inserted.OutboxId,
        inserted.Operation,
        inserted.CoreId
    INTO @Claimed (OutboxId, Operation, CoreId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    COMMIT TRANSACTION;

    SELECT
        c.OutboxId,
        c.Operation,
        c.CoreId AS core_id,
        CAST(NULL AS NVARCHAR(64)) AS person_id,
        CAST(NULL AS NVARCHAR(150)) AS username,
        CAST(NULL AS NVARCHAR(150)) AS password,
        CAST(NULL AS INT) AS color,
        CAST(NULL AS NVARCHAR(64)) AS role_id,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    ORDER BY c.OutboxId;
END;
GO
