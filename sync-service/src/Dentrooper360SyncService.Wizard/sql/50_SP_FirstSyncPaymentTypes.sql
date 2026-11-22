/*
    Dentrooper360 — page payment types from Core for initial tenant load.
    Same hydrate projection as SP_ClaimPushPaymentTypes (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPaymentTypes]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPaymentTypes] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPaymentTypes
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55218, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55218, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.ID) AS core_id,
        LEFT(NULLIF(LTRIM(RTRIM(src.PAY_TYPE_DESC_En)), N''), 50) AS name_en,
        LEFT(NULLIF(LTRIM(RTRIM(src.PAY_TYPE_DESC_Ar)), N''), 50) AS name_ar,
        LEFT(NULLIF(LTRIM(RTRIM(src.PAY_TYPE_DESC_Fr)), N''), 50) AS name_fr,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at
    FROM dbo.AC_TB_PAYMENT_TYPE AS src
    WHERE NULLIF(LTRIM(RTRIM(src.PAY_TYPE_DESC_En)), N'') IS NOT NULL
    AND (@AfterId IS NULL OR src.ID > @AfterId)
    ORDER BY src.ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
