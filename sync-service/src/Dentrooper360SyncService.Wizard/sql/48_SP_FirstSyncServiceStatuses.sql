/*
    Dentrooper360 — page service statuses from Core for initial tenant load.
    Same hydrate projection as SP_ClaimPushServiceStatuses (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncServiceStatuses]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncServiceStatuses] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncServiceStatuses
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55216, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.Code) AS core_id,
        LEFT(NULLIF(LTRIM(RTRIM(src.Name_En)), N''), 50) AS name_en,
        LEFT(NULLIF(LTRIM(RTRIM(src.Name_Ar)), N''), 50) AS name_ar,
        LEFT(NULLIF(LTRIM(RTRIM(src.Name_Fr)), N''), 50) AS name_fr,
        src.Color AS color,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at
    FROM dbo.RT_Status AS src
    WHERE NULLIF(LTRIM(RTRIM(src.Name_En)), N'') IS NOT NULL
    ORDER BY CONVERT(NVARCHAR(150), src.Code)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
