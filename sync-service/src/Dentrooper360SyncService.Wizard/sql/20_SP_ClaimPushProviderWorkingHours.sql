/*
    Dentrooper360 — claim pending provider working hour push rows.
    A create or update stays pending until the provider setup row exists.
    Each claimed provider and weekday is sent once. The mobile core_id is
    provider plus day (1-Sun). The payload is the Activated, IsWorkDay row
    with the highest ID, or a delete when no such row remains.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushProviderWorkingHours]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushProviderWorkingHours] AS BEGIN SET NOCOUNT ON; END');
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_TB_SyncPushOutbox_Table_Status_Id'
      AND object_id = OBJECT_ID(N'dbo.TB_SyncPushOutbox')
)
    CREATE INDEX IX_TB_SyncPushOutbox_Table_Status_Id
        ON dbo.TB_SyncPushOutbox (TableName, Status, OutboxId)
        INCLUDE (Operation, CoreId);
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_TB_Appointments_Setup_Provider_Day'
      AND object_id = OBJECT_ID(N'dbo.TB_Appointments_Setup')
)
    CREATE INDEX IX_TB_Appointments_Setup_Provider_Day
        ON dbo.TB_Appointments_Setup (Provider_ID, DayName)
        INCLUDE (WorkDayStartTime, WorkDayEndTime, Activated, IsWorkDay);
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
                    WHERE src.ID = TRY_CONVERT(INT, o.CoreId)
                      AND src.Provider_ID IS NOT NULL
                      AND src.WorkDayStartTime IS NOT NULL
                      AND src.WorkDayEndTime IS NOT NULL
                      AND src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
                      AND EXISTS
                      (
                          SELECT 1
                          FROM dbo.TB_Provider AS provider
                          INNER JOIN dbo.TB_Person AS person
                              ON person.Person_ID = provider.Person_ID
                          WHERE provider.Provider_ID = src.Provider_ID
                            AND NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
                            AND EXISTS
                            (
                                SELECT 1
                                FROM dbo.TB_Operateur AS operateur
                                WHERE operateur.IsProvider = provider.Provider_ID
                                  AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
                            )
                      )
                )
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Appointments_Setup AS src
                    WHERE CHARINDEX(N'-', o.CoreId) > 1
                      AND src.Provider_ID = TRY_CONVERT(INT, LEFT(o.CoreId, CHARINDEX(N'-', o.CoreId) - 1))
                      AND src.DayName = SUBSTRING(o.CoreId, CHARINDEX(N'-', o.CoreId) + 1, 10)
                      AND src.WorkDayStartTime IS NOT NULL
                      AND src.WorkDayEndTime IS NOT NULL
                      AND src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
                      AND EXISTS
                      (
                          SELECT 1
                          FROM dbo.TB_Provider AS provider
                          INNER JOIN dbo.TB_Person AS person
                              ON person.Person_ID = provider.Person_ID
                          WHERE provider.Provider_ID = src.Provider_ID
                            AND NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
                            AND EXISTS
                            (
                                SELECT 1
                                FROM dbo.TB_Operateur AS operateur
                                WHERE operateur.IsProvider = provider.Provider_ID
                                  AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
                            )
                      )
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

    ;WITH resolved AS
    (
        SELECT
            c.OutboxId,
            CASE
                WHEN src.Provider_ID IS NOT NULL
                 AND src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
                    THEN CONVERT(NVARCHAR(20), src.Provider_ID) + N'-' + src.DayName
                WHEN CHARINDEX(N'-', c.CoreId) > 0
                    THEN c.CoreId
                ELSE NULL
            END AS stable_id,
            CASE
                WHEN src.Provider_ID IS NOT NULL THEN src.Provider_ID
                WHEN CHARINDEX(N'-', c.CoreId) > 0
                    THEN TRY_CONVERT(INT, LEFT(c.CoreId, CHARINDEX(N'-', c.CoreId) - 1))
                ELSE NULL
            END AS Provider_ID,
            CASE
                WHEN src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat') THEN src.DayName
                WHEN CHARINDEX(N'-', c.CoreId) > 0
                    THEN SUBSTRING(c.CoreId, CHARINDEX(N'-', c.CoreId) + 1, 10)
                ELSE NULL
            END AS DayName
        FROM @Claimed AS c
        LEFT JOIN dbo.TB_Appointments_Setup AS src
            ON src.ID = TRY_CONVERT(INT, c.CoreId)
    ),
    days AS
    (
        SELECT
            MIN(resolved.OutboxId) AS OutboxId,
            resolved.stable_id,
            resolved.Provider_ID,
            resolved.DayName
        FROM resolved
        WHERE resolved.stable_id IS NOT NULL
          AND resolved.Provider_ID IS NOT NULL
          AND resolved.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
        GROUP BY resolved.stable_id, resolved.Provider_ID, resolved.DayName
    ),
    eligible AS
    (
        SELECT
            src.ID,
            src.Provider_ID,
            src.DayName,
            src.WorkDayStartTime,
            src.WorkDayEndTime,
            src.Date_Created,
            src.Date_Modified
        FROM dbo.TB_Appointments_Setup AS src
        INNER JOIN days
            ON days.Provider_ID = src.Provider_ID
           AND days.DayName = src.DayName
        WHERE ISNULL(src.Activated, 0) = 1
          AND ISNULL(src.IsWorkDay, 0) = 1
          AND src.WorkDayStartTime IS NOT NULL
          AND src.WorkDayEndTime IS NOT NULL
          AND EXISTS
          (
              SELECT 1
              FROM dbo.TB_Provider AS provider
              INNER JOIN dbo.TB_Person AS person
                  ON person.Person_ID = provider.Person_ID
              WHERE provider.Provider_ID = src.Provider_ID
                AND NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
                AND EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Operateur AS operateur
                    WHERE operateur.IsProvider = provider.Provider_ID
                      AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
                )
          )
    ),
    winners AS
    (
        SELECT
            ranked.ID,
            ranked.Provider_ID,
            ranked.DayName,
            ranked.WorkDayStartTime,
            ranked.WorkDayEndTime,
            ranked.Date_Created,
            ranked.Date_Modified
        FROM
        (
            SELECT
                eligible.ID,
                eligible.Provider_ID,
                eligible.DayName,
                eligible.WorkDayStartTime,
                eligible.WorkDayEndTime,
                eligible.Date_Created,
                eligible.Date_Modified,
                ROW_NUMBER() OVER (
                    PARTITION BY eligible.Provider_ID, eligible.DayName
                    ORDER BY eligible.ID DESC
                ) AS rn
            FROM eligible
        ) AS ranked
        WHERE ranked.rn = 1
    )
    SELECT
        days.OutboxId,
        CASE WHEN winners.ID IS NULL THEN CAST(2 AS TINYINT) ELSE CAST(1 AS TINYINT) END AS Operation,
        days.stable_id AS core_id,
        CASE WHEN winners.ID IS NULL THEN NULL ELSE CONVERT(NVARCHAR(64), winners.Provider_ID) END AS provider_id,
        CASE days.DayName
            WHEN N'Sun' THEN CAST(0 AS TINYINT)
            WHEN N'Mon' THEN CAST(1 AS TINYINT)
            WHEN N'Tue' THEN CAST(2 AS TINYINT)
            WHEN N'Wed' THEN CAST(3 AS TINYINT)
            WHEN N'Thu' THEN CAST(4 AS TINYINT)
            WHEN N'Fri' THEN CAST(5 AS TINYINT)
            WHEN N'Sat' THEN CAST(6 AS TINYINT)
            ELSE NULL
        END AS day_of_week,
        CASE WHEN winners.ID IS NULL THEN NULL ELSE CAST(winners.WorkDayStartTime AS TIME(0)) END AS start_hour,
        CASE WHEN winners.ID IS NULL THEN NULL ELSE CAST(winners.WorkDayEndTime AS TIME(0)) END AS end_hour,
        COALESCE(TODATETIMEOFFSET(winners.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(winners.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN winners.ID IS NULL THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM days
    LEFT JOIN winners
        ON winners.Provider_ID = days.Provider_ID
       AND winners.DayName = days.DayName
    ORDER BY days.OutboxId;
END;
GO
