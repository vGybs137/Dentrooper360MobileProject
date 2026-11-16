/*
    Dentrooper360 — claim pending appointment type push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushAppointmentTypes]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushAppointmentTypes] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushAppointmentTypes
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55114, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'appointment_types'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1 FROM dbo.RT_Appointment_Type AS src
                    WHERE CONVERT(NVARCHAR(150), src.Code) = o.CoreId
                      AND NULLIF(LTRIM(RTRIM(src.Name_En)), N'') IS NOT NULL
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
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.Name_En)), N''), 50) END AS name_en,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.Name_Ar)), N''), 50) END AS name_ar,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.Name_Fr)), N''), 50) END AS name_fr,
        CASE WHEN c.Operation = 2 THEN NULL ELSE src.Color END AS color,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.RT_Appointment_Type AS src ON CONVERT(NVARCHAR(150), src.Code) = c.CoreId
    ORDER BY c.OutboxId;
END;
GO
