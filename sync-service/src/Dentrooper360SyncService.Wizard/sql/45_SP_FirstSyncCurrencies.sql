/*
    Dentrooper360 — page currencies from Core for initial tenant load.
    Same hydrate projection as SP_ClaimPushCurrencies (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncCurrencies]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncCurrencies] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncCurrencies
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55213, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55213, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.CUR_ID) AS core_id,
        LEFT(COALESCE(
            NULLIF(LTRIM(RTRIM(src.SYMBOL)), N''),
            NULLIF(LTRIM(RTRIM(src.CUR_SHT_DESC)), N''),
            NULLIF(LTRIM(RTRIM(src.DESCRIPTION)), N'')
        ), 50) AS symbol,
        src.DECIMALS AS decimals,
        COALESCE(TODATETIMEOFFSET(src.CREATION_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.AC_RT_CURRENCIES AS src
    WHERE COALESCE(
            NULLIF(LTRIM(RTRIM(src.SYMBOL)), N''),
            NULLIF(LTRIM(RTRIM(src.CUR_SHT_DESC)), N''),
            NULLIF(LTRIM(RTRIM(src.DESCRIPTION)), N'')
          ) IS NOT NULL
    AND (@AfterId IS NULL OR src.CUR_ID > @AfterId)
    ORDER BY src.CUR_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
