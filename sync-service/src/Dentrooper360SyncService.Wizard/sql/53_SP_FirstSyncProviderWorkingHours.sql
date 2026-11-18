/*
    Dentrooper360 — page provider working hours from Core for initial tenant load.
    Same readiness and hydrate projection as SP_ClaimPushProviderWorkingHours
    (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncProviderWorkingHours]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncProviderWorkingHours] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncProviderWorkingHours
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55221, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.ID) AS core_id,
        CONVERT(NVARCHAR(64), src.Provider_ID) AS provider_id,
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
        CAST(src.WorkDayStartTime AS TIME(0)) AS start_hour,
        CAST(src.WorkDayEndTime AS TIME(0)) AS end_hour,
        COALESCE(TODATETIMEOFFSET(src.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.TB_Appointments_Setup AS src
    WHERE src.Provider_ID IS NOT NULL
      AND src.WorkDayStartTime IS NOT NULL
      AND src.WorkDayEndTime IS NOT NULL
      AND src.DayName IN (N'Sun', N'Mon', N'Tue', N'Wed', N'Thu', N'Fri', N'Sat')
    ORDER BY CONVERT(NVARCHAR(150), src.ID)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
