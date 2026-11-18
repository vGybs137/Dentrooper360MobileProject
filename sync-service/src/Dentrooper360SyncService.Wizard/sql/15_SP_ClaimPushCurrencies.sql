/*
    Dentrooper360 — claim pending currency push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushCurrencies]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushCurrencies] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushCurrencies
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55113, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'currencies'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1 FROM dbo.AC_RT_CURRENCIES AS src
                    WHERE CONVERT(NVARCHAR(150), src.CUR_ID) = o.CoreId
                      AND COALESCE(
                            NULLIF(LTRIM(RTRIM(src.SYMBOL)), N''),
                            NULLIF(LTRIM(RTRIM(src.CUR_SHT_DESC)), N''),
                            NULLIF(LTRIM(RTRIM(src.DESCRIPTION)), N'')
                          ) IS NOT NULL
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
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(COALESCE(
            NULLIF(LTRIM(RTRIM(src.SYMBOL)), N''),
            NULLIF(LTRIM(RTRIM(src.CUR_SHT_DESC)), N''),
            NULLIF(LTRIM(RTRIM(src.DESCRIPTION)), N'')
        ), 50) END AS symbol,
        CASE WHEN c.Operation = 2 THEN NULL ELSE src.DECIMALS END AS decimals,
        COALESCE(TODATETIMEOFFSET(src.CREATION_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.UPDATED_DATE, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.AC_RT_CURRENCIES AS src ON CONVERT(NVARCHAR(150), src.CUR_ID) = c.CoreId
    ORDER BY c.OutboxId;
END;
GO
