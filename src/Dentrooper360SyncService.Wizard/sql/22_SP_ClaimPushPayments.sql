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
                    WHERE CONVERT(NVARCHAR(150), src.PAY_ID) = o.CoreId
                      AND src.PAY_TO IS NOT NULL
                      AND src.PAY_TYPE IS NOT NULL
                      AND src.PAY_METHOD IS NOT NULL
                      AND COALESCE(src.PAY_CURRENCY_PAYMENT, src.PAY_CURRENCY_DEFAULT) IS NOT NULL
                      AND src.PAY_AMOUNT IS NOT NULL
                      AND src.PAY_DATE IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NOT NULL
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

    SELECT
        c.OutboxId, c.Operation, c.CoreId AS core_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), src.PAY_TO) END AS provider_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') END AS patient_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), src.PAY_TYPE) END AS type_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), src.PAY_METHOD) END AS method_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), COALESCE(src.PAY_CURRENCY_PAYMENT, src.PAY_CURRENCY_DEFAULT)) END AS currency_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE src.PAY_AMOUNT END AS amount,
        CASE WHEN c.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(src.PAY_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS [date],
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.PAY_NOTE)), N''), 4000) END AS description,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(BIT, ISNULL(src.Active, 1)) END AS is_active,
        COALESCE(TODATETIMEOFFSET(src.PAY_CREATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.PAY_UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.AC_TB_PAYMENTS AS src ON CONVERT(NVARCHAR(150), src.PAY_ID) = c.CoreId
    LEFT JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.PAY_FROM
    ORDER BY c.OutboxId;
END;
GO
