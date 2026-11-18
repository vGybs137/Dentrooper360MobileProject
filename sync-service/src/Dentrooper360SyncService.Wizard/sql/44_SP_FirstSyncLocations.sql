/*
    Dentrooper360 — page locations from Core for initial tenant load.
    Same hydrate projection as SP_ClaimPushLocations (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncLocations]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncLocations] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncLocations
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55212, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), location.Location_ID) AS core_id,
        LEFT(NULLIF(LTRIM(RTRIM(location.Name_En)), N''), 50) AS name_en,
        LEFT(NULLIF(LTRIM(RTRIM(location.Name_Ar)), N''), 50) AS name_ar,
        LEFT(NULLIF(LTRIM(RTRIM(location.Name_Fr)), N''), 50) AS name_fr,
        COALESCE(
            TODATETIMEOFFSET(location.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())),
            SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(location.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.TB_Location AS location
    ORDER BY CONVERT(NVARCHAR(150), location.Location_ID)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
