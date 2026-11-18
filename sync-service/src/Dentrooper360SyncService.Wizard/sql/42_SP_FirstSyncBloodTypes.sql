/*
    Dentrooper360 — page blood types from Core for initial tenant load.
    Same hydrate projection as SP_ClaimPushBloodTypes (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncBloodTypes]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncBloodTypes] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncBloodTypes
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55210, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.Code) AS core_id,
        LEFT(NULLIF(LTRIM(RTRIM(src.BloodType_desc)), N''), 6) AS name,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at
    FROM dbo.RT_Blood_Type AS src
    WHERE NULLIF(LTRIM(RTRIM(src.BloodType_desc)), N'') IS NOT NULL
    ORDER BY CONVERT(NVARCHAR(150), src.Code)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
