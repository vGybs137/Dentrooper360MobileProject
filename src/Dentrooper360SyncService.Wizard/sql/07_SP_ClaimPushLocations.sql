/*
    Dentrooper360 — claim pending location push rows.
    name_en / name_ar / name_fr come from TB_Location.
    The Clinic API allows 50 characters for each name.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushLocations]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushLocations] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushLocations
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
        THROW 55101, 'BatchId and a positive Limit are required.', 1;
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
        WHERE o.TableName = N'locations'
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
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE LEFT(NULLIF(LTRIM(RTRIM(location.Name_En)), N''), 50)
        END AS name_en,
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE LEFT(NULLIF(LTRIM(RTRIM(location.Name_Ar)), N''), 50)
        END AS name_ar,
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE LEFT(NULLIF(LTRIM(RTRIM(location.Name_Fr)), N''), 50)
        END AS name_fr,
        COALESCE(
            TODATETIMEOFFSET(location.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())),
            SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(location.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Location AS location
        ON CONVERT(NVARCHAR(150), location.Location_ID) = c.CoreId
    ORDER BY c.OutboxId;
END;
GO
