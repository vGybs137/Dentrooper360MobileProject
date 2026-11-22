/*
    Dentrooper360 — page payments from Core for initial tenant load.
    Same readiness and hydrate projection as SP_ClaimPushPayments (non-delete rows).
    Limited to providers that are also operateurs, matching SP_FirstSyncProviders.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPayments]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPayments] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPayments
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55225, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55225, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.PAY_ID) AS core_id,
        CONVERT(NVARCHAR(64), src.PAY_TO) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        CONVERT(NVARCHAR(64), src.PAY_TYPE) AS type_id,
        CONVERT(NVARCHAR(64), src.PAY_METHOD) AS method_id,
        CONVERT(NVARCHAR(64), currency.CUR_ID) AS currency_id,
        src.PAY_AMOUNT AS amount,
        TODATETIMEOFFSET(src.PAY_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS [date],
        LEFT(NULLIF(LTRIM(RTRIM(src.PAY_NOTE)), N''), 4000) AS description,
        CONVERT(BIT, ISNULL(src.Active, 1)) AS is_active,
        COALESCE(TODATETIMEOFFSET(src.PAY_CREATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.PAY_UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.AC_TB_PAYMENTS AS src
    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.PAY_FROM
    OUTER APPLY
    (
        SELECT TOP (1) cur.CUR_ID
        FROM (VALUES
            (NULLIF(src.PAY_CURRENCY_PAYMENT, 0), 1),
            (NULLIF(src.PAY_CURRENCY_DEFAULT, 0), 2)
        ) AS choice (CUR_ID, priority)
        INNER JOIN dbo.AC_RT_CURRENCIES AS cur ON cur.CUR_ID = choice.CUR_ID
        WHERE COALESCE(
                NULLIF(LTRIM(RTRIM(cur.SYMBOL)), N''),
                NULLIF(LTRIM(RTRIM(cur.CUR_SHT_DESC)), N''),
                NULLIF(LTRIM(RTRIM(cur.DESCRIPTION)), N'')
              ) IS NOT NULL
        ORDER BY choice.priority
    ) AS currency
    WHERE src.PAY_TO IS NOT NULL
      AND src.PAY_TYPE IS NOT NULL
      AND src.PAY_METHOD IS NOT NULL
      AND currency.CUR_ID IS NOT NULL
      AND src.PAY_AMOUNT >= 0
      AND src.PAY_DATE IS NOT NULL
      AND NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NOT NULL
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TB_Provider AS provider
          INNER JOIN dbo.TB_Person AS person
              ON person.Person_ID = provider.Person_ID
          WHERE provider.Provider_ID = src.PAY_TO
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
      AND EXISTS
      (
          SELECT 1
          FROM dbo.AC_TB_PAYMENT_TYPE AS payment_type
          WHERE payment_type.ID = src.PAY_TYPE
            AND NULLIF(LTRIM(RTRIM(payment_type.PAY_TYPE_DESC_En)), N'') IS NOT NULL
      )
      AND EXISTS
      (
          SELECT 1
          FROM dbo.AC_RT_PAY_METHOD AS payment_method
          WHERE payment_method.ID = src.PAY_METHOD
            AND NULLIF(LTRIM(RTRIM(payment_method.PAY_METHOD_En)), N'') IS NOT NULL
      )
    AND (@AfterId IS NULL OR src.PAY_ID > @AfterId)
    ORDER BY src.PAY_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
