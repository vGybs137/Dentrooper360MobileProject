/*
    Dentrooper360 — page payments from Core for initial tenant load.
    Same readiness and hydrate projection as SP_ClaimPushPayments (non-delete rows).
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPayments]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPayments] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPayments
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55225, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.PAY_ID) AS core_id,
        CONVERT(NVARCHAR(64), src.PAY_TO) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        CONVERT(NVARCHAR(64), src.PAY_TYPE) AS type_id,
        CONVERT(NVARCHAR(64), src.PAY_METHOD) AS method_id,
        CONVERT(NVARCHAR(64), COALESCE(src.PAY_CURRENCY_PAYMENT, src.PAY_CURRENCY_DEFAULT)) AS currency_id,
        src.PAY_AMOUNT AS amount,
        TODATETIMEOFFSET(src.PAY_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS [date],
        LEFT(NULLIF(LTRIM(RTRIM(src.PAY_NOTE)), N''), 4000) AS description,
        CONVERT(BIT, ISNULL(src.Active, 1)) AS is_active,
        COALESCE(TODATETIMEOFFSET(src.PAY_CREATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.PAY_UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.AC_TB_PAYMENTS AS src
    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.PAY_FROM
    WHERE src.PAY_TO IS NOT NULL
      AND src.PAY_TYPE IS NOT NULL
      AND src.PAY_METHOD IS NOT NULL
      AND COALESCE(src.PAY_CURRENCY_PAYMENT, src.PAY_CURRENCY_DEFAULT) IS NOT NULL
      AND src.PAY_AMOUNT IS NOT NULL
      AND src.PAY_DATE IS NOT NULL
      AND NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NOT NULL
    ORDER BY CONVERT(NVARCHAR(150), src.PAY_ID)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
