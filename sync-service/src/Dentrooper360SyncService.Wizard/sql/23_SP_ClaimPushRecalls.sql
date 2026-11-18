/*
    Dentrooper360 — claim pending recall push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushRecalls]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushRecalls] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushRecalls
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55121, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'recalls'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Recall AS src
                    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.RC_Patient_ID
                    WHERE src.RC_ID = TRY_CONVERT(INT, o.CoreId)
                      AND src.RC_Provider IS NOT NULL
                      AND COALESCE(src.RC_Interval, src.RC_IntervalInDay) IS NOT NULL
                      AND src.RC_ReminderInterval IS NOT NULL
                      AND src.RC_Date IS NOT NULL
                      AND src.RC_Due_Date IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_En)), N'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NOT NULL
                      AND EXISTS
                      (
                          SELECT 1
                          FROM dbo.TB_Provider AS provider
                          INNER JOIN dbo.TB_Person AS person
                              ON person.Person_ID = provider.Person_ID
                          WHERE provider.Provider_ID = src.RC_Provider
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

    SELECT
        c.OutboxId, c.Operation, c.CoreId AS core_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), src.RC_Provider) END AS provider_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') END AS patient_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(appointment.SourceID)), N'') END AS appointment_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.RC_Service_Code)), N''), 50) END AS service_code,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_En)), N''), 255) END AS service_name_en,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_Ar)), N''), 255) END AS service_name_ar,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_Fr)), N''), 255) END AS service_name_fr,
        CASE WHEN c.Operation = 2 THEN NULL ELSE COALESCE(src.RC_Interval, src.RC_IntervalInDay) END AS interval,
        CASE WHEN c.Operation = 2 THEN NULL ELSE src.RC_ReminderInterval END AS reminder_interval,
        CASE WHEN c.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(src.RC_Date, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS [date],
        CASE WHEN c.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(src.RC_Due_Date, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS due_date,
        CASE WHEN c.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(src.RC_Note)), N''), 4000) END AS note,
        CASE WHEN c.Operation = 2 THEN NULL ELSE CONVERT(BIT, ISNULL(src.Active, 1)) END AS is_active,
        COALESCE(TODATETIMEOFFSET(src.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Recall AS src ON src.RC_ID = TRY_CONVERT(INT, c.CoreId)
    LEFT JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.RC_Patient_ID
    LEFT JOIN dbo.TB_Appointments AS appointment ON appointment.AppointmentsID = src.RC_AppointmentID
    ORDER BY c.OutboxId;
END;
GO
