/*
    Dentrooper360 — claim pending appointment push rows and hydrate API payloads.
    Allocates SourceID (mobile_id) when missing. patient_id is the Patient SourceID GUID.
    provider_id / type_id / location_id are Core numeric ids as strings.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushAppointments]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushAppointments] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushAppointments
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL
       OR @BatchId = '00000000-0000-0000-0000-000000000000'
       OR @Limit IS NULL
       OR @Limit <= 0
    BEGIN
        THROW 55105, 'BatchId and a positive Limit are required.', 1;
    END;

    DECLARE @Claimed TABLE
    (
        OutboxId BIGINT PRIMARY KEY,
        Operation TINYINT NOT NULL,
        CoreId NVARCHAR(150) NOT NULL,
        MobileId NVARCHAR(64) NULL
    );

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit)
            o.OutboxId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'appointments'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Appointments AS appointment
                    INNER JOIN dbo.TB_Provider AS provider
                        ON provider.Provider_ID = appointment.Provider_ID
                    INNER JOIN dbo.TB_Person AS person
                        ON person.Person_ID = provider.Person_ID
                    WHERE appointment.AppointmentsID = TRY_CONVERT(INT, o.CoreId)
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
        ORDER BY o.OutboxId
    )
    UPDATE o
    SET
        Status = 1,
        BatchId = @BatchId,
        ClaimedAt = SYSUTCDATETIME(),
        CompletedAt = NULL,
        ErrorMessage = NULL
    OUTPUT
        inserted.OutboxId,
        inserted.Operation,
        inserted.CoreId,
        inserted.MobileId
    INTO @Claimed (OutboxId, Operation, CoreId, MobileId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    UPDATE a
    SET SourceID = CONVERT(NVARCHAR(36), NEWID())
    FROM dbo.TB_Appointments AS a
    INNER JOIN @Claimed AS c
        ON a.AppointmentsID = TRY_CONVERT(INT, c.CoreId)
    WHERE c.Operation IN (0, 1)
      AND NULLIF(LTRIM(RTRIM(a.SourceID)), N'') IS NULL;

    UPDATE c
    SET MobileId = NULLIF(LTRIM(RTRIM(a.SourceID)), N'')
    FROM @Claimed AS c
    INNER JOIN dbo.TB_Appointments AS a
        ON a.AppointmentsID = TRY_CONVERT(INT, c.CoreId);

    UPDATE o
    SET MobileId = c.MobileId
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN @Claimed AS c ON c.OutboxId = o.OutboxId
    WHERE c.MobileId IS NOT NULL;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    COMMIT TRANSACTION;

    SELECT
        c.OutboxId,
        c.Operation,
        c.MobileId AS mobile_id,
        c.CoreId AS core_id,
        CONVERT(NVARCHAR(64), a.Provider_ID) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        CONVERT(NVARCHAR(64), a.Appointment_Type) AS type_id,
        NULLIF(LTRIM(RTRIM(a.OwnerKey)), N'') AS location_id,
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE LEFT(COALESCE(NULLIF(LTRIM(RTRIM(a.Subject)), N''), N'Appointment'), 250)
        END AS subject,
        LEFT(CONVERT(NVARCHAR(50), a.Status), 50) AS status,
        LEFT(NULLIF(LTRIM(RTRIM(a.Description)), N''), 150) AS description,
        TODATETIMEOFFSET(a.StartDateTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS start_time,
        TODATETIMEOFFSET(a.EndDateTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS end_time,
        TODATETIMEOFFSET(a.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS created_at,
        TODATETIMEOFFSET(a.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE
            WHEN c.Operation = 2 THEN SYSUTCDATETIME()
            ELSE NULL
        END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Appointments AS a
        ON a.AppointmentsID = TRY_CONVERT(INT, c.CoreId)
    LEFT JOIN dbo.TB_Patient AS patient
        ON patient.Patient_ID = a.Patient_ID
    ORDER BY c.OutboxId;
END;
GO
