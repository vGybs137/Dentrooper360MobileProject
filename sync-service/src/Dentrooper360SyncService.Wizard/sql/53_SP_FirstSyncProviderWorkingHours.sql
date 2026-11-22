/*
    Dentrooper360 — page provider working hours from Core for initial tenant load.
    One active work day per provider and weekday: Activated = 1, IsWorkDay = 1,
    highest TB_Appointments_Setup.ID. core_id is provider plus day (1-Sun) so
    every Core row for that day updates the same mobile row.
    Limited to providers that are also operateurs, matching SP_FirstSyncProviders.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncProviderWorkingHours]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncProviderWorkingHours] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncProviderWorkingHours
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55221, 'A positive Limit is required.', 1;

    DECLARE @Hyphen INT = NULLIF(CHARINDEX(N'-', @AfterKey), 0);
    DECLARE @AfterProviderId INT = CASE
        WHEN @Hyphen IS NULL THEN NULL
        ELSE TRY_CONVERT(INT, LEFT(@AfterKey, @Hyphen - 1))
    END;
    DECLARE @AfterDayName NVARCHAR(3) = CASE
        WHEN @Hyphen IS NULL THEN NULL
        ELSE SUBSTRING(@AfterKey, @Hyphen + 1, 3)
    END;
    IF @AfterKey IS NOT NULL
       AND (@AfterProviderId IS NULL
            OR @AfterDayName NOT IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat'))
        THROW 55221, 'AfterKey must be the previous core_id.', 1;

    ;WITH eligible AS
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
        WHERE src.Provider_ID IS NOT NULL
          AND ISNULL(src.Activated, 0) = 1
          AND ISNULL(src.IsWorkDay, 0) = 1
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
        CONVERT(NVARCHAR(20), winners.Provider_ID) + N'-' + winners.DayName AS core_id,
        CONVERT(NVARCHAR(64), winners.Provider_ID) AS provider_id,
        CASE winners.DayName
            WHEN N'Sun' THEN CAST(0 AS TINYINT)
            WHEN N'Mon' THEN CAST(1 AS TINYINT)
            WHEN N'Tue' THEN CAST(2 AS TINYINT)
            WHEN N'Wed' THEN CAST(3 AS TINYINT)
            WHEN N'Thu' THEN CAST(4 AS TINYINT)
            WHEN N'Fri' THEN CAST(5 AS TINYINT)
            WHEN N'Sat' THEN CAST(6 AS TINYINT)
            ELSE NULL
        END AS day_of_week,
        CAST(winners.WorkDayStartTime AS TIME(0)) AS start_hour,
        CAST(winners.WorkDayEndTime AS TIME(0)) AS end_hour,
        COALESCE(TODATETIMEOFFSET(winners.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(winners.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM winners
    WHERE @AfterKey IS NULL
       OR winners.Provider_ID > @AfterProviderId
       OR (winners.Provider_ID = @AfterProviderId AND winners.DayName > @AfterDayName)
    ORDER BY winners.Provider_ID, winners.DayName
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
