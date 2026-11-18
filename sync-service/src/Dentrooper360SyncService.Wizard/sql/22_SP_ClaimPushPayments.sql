/*
    Dentrooper360 — claim pending payment push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushPayments]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushPayments] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushPayments
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55120, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'payments'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.AC_TB_PAYMENTS AS src
                    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.PAY_FROM
                    WHERE src.PAY_ID = TRY_CONVERT(INT, o.CoreId)
                      AND src.PAY_TO IS NOT NULL
                      AND src.PAY_TYPE IS NOT NULL
                      AND src.PAY_METHOD IS NOT NULL
                      AND COALESCE(NULLIF(src.PAY_CURRENCY_PAYMENT, 0), NULLIF(src.PAY_CURRENCY_DEFAULT, 0)) IS NOT NULL
                      AND src.PAY_AMOUNT IS NOT NULL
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

    UPDATE o
    SET ErrorMessage = reason.Message
    FROM dbo.TB_SyncPushOutbox AS o
    CROSS APPLY
    (
        SELECT
            CASE
                WHEN src.PAY_ID IS NULL THEN N'Payment row was not found.'
                WHEN src.PAY_TO IS NULL THEN N'Provider is missing.'
                WHEN patient.Patient_ID IS NULL THEN N'Patient is missing.'
                WHEN NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NULL THEN N'Patient has no mobile id yet.'
                WHEN NOT EXISTS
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
                ) THEN N'Provider is not an operateur with a login.'
                WHEN src.PAY_TYPE IS NULL THEN N'Payment type is missing.'
                WHEN src.PAY_METHOD IS NULL THEN N'Payment method is missing.'
                WHEN COALESCE(NULLIF(src.PAY_CURRENCY_PAYMENT, 0), NULLIF(src.PAY_CURRENCY_DEFAULT, 0)) IS NULL THEN N'Currency is missing.'
                WHEN src.PAY_AMOUNT IS NULL THEN N'Amount is missing.'
                WHEN src.PAY_DATE IS NULL THEN N'Date is missing.'
                ELSE N'Waiting behind older outbox rows.'
            END AS Message
        FROM (SELECT 1 AS keep_row) AS anchor
        LEFT JOIN dbo.AC_TB_PAYMENTS AS src
            ON src.PAY_ID = TRY_CONVERT(INT, o.CoreId)
        LEFT JOIN dbo.TB_Patient AS patient
            ON patient.Patient_ID = src.PAY_FROM
    ) AS reason
    WHERE o.TableName = N'payments'
      AND o.Status = 0
      AND o.Operation <> 2
      AND NOT EXISTS (SELECT 1 FROM @Claimed AS claimed WHERE claimed.OutboxId = o.OutboxId)
      AND ISNULL(o.ErrorMessage, N'') <> reason.Message;

    ;WITH claimed_payments AS
    (
        SELECT
            c.OutboxId,
            c.CoreId,
            CASE
                WHEN c.Operation = 2
                  OR src.PAY_ID IS NULL
                  OR src.PAY_AMOUNT < 0
                  OR COALESCE(NULLIF(src.PAY_CURRENCY_PAYMENT, 0), NULLIF(src.PAY_CURRENCY_DEFAULT, 0)) IS NULL
                    THEN CAST(2 AS TINYINT)
                ELSE c.Operation
            END AS Operation,
            src.PAY_TO,
            patient.SourceID AS PatientSourceID,
            src.PAY_TYPE,
            src.PAY_METHOD,
            COALESCE(NULLIF(src.PAY_CURRENCY_PAYMENT, 0), NULLIF(src.PAY_CURRENCY_DEFAULT, 0)) AS currency_id,
            src.PAY_AMOUNT,
            src.PAY_DATE,
            src.PAY_NOTE,
            src.Active,
            src.PAY_CREATED_DATE,
            src.PAY_UPDATED_DATE
        FROM @Claimed AS c
        LEFT JOIN dbo.AC_TB_PAYMENTS AS src ON src.PAY_ID = TRY_CONVERT(INT, c.CoreId)
        LEFT JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.PAY_FROM
    )
    SELECT
        claimed_payments.OutboxId,
        claimed_payments.Operation,
        claimed_payments.CoreId AS core_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_payments.PAY_TO) END AS provider_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(claimed_payments.PatientSourceID)), N'') END AS patient_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_payments.PAY_TYPE) END AS type_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_payments.PAY_METHOD) END AS method_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_payments.currency_id) END AS currency_id,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE claimed_payments.PAY_AMOUNT END AS amount,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(claimed_payments.PAY_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS [date],
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(claimed_payments.PAY_NOTE)), N''), 4000) END AS description,
        CASE WHEN claimed_payments.Operation = 2 THEN NULL ELSE CONVERT(BIT, ISNULL(claimed_payments.Active, 1)) END AS is_active,
        COALESCE(TODATETIMEOFFSET(claimed_payments.PAY_CREATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(claimed_payments.PAY_UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN claimed_payments.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM claimed_payments
    ORDER BY claimed_payments.OutboxId;
END;
GO
