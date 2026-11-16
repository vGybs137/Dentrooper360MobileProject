/*
    Dentrooper360 — claim pending provider working hour push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushProviderWorkingHours]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushProviderWorkingHours] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushProviderWorkingHours
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55118, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'provider_working_hours'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Appointments_Setup AS src
                    WHERE CONVERT(NVARCHAR(150), src.ID) = o.CoreId
                      AND src.Provider_ID IS NOT NULL
                      AND src.WorkDayStartTime IS NOT NULL
                      AND src.WorkDayEndTime IS NOT NULL
                      AND src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
                )
          )
        ORDER BY o.OutboxId
    )
    UPDATE o
    SET Status = 1, BatchId = @BatchId, ClaimedAt = SYSUTCDATETIME(), CompletedAt = NULL, ErrorMessage = NULL
    OUTPUT inserted.OutboxId, inserted.Operation, inserted.CoreId
    INTO @Claimed (OutboxId, Operation, CoreId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    COMMIT TRANSACTION;

    SELECT
        c.OutboxId, c.Operation, c.CoreId AS core_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), src.Provider_ID) END AS provider_id,
        CASE src.DayName
            WHEN N'Sun' THEN CAST(0 AS TINYINT)
            WHEN N'Mon' THEN CAST(1 AS TINYINT)
            WHEN N'Tue' THEN CAST(2 AS TINYINT)
            WHEN N'Wed' THEN CAST(3 AS TINYINT)
            WHEN N'Thu' THEN CAST(4 AS TINYINT)
            WHEN N'Fri' THEN CAST(5 AS TINYINT)
            WHEN N'Sat' THEN CAST(6 AS TINYINT)
            ELSE NULL
        END AS day_of_week,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CAST(src.WorkDayStartTime AS TIME(0)) END AS start_hour,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CAST(src.WorkDayEndTime AS TIME(0)) END AS end_hour,
        COALESCE(TODATETIMEOFFSET(src.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Appointments_Setup AS src ON CONVERT(NVARCHAR(150), src.ID) = c.CoreId
    ORDER BY c.OutboxId;
END;
GO
