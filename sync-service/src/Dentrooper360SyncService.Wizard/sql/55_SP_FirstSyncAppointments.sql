/*
    Dentrooper360 — page appointments from Core for initial tenant load.
    Allocates SourceID (mobile_id) when missing; same hydrate projection as
    SP_ClaimPushAppointments (non-delete rows), without outbox columns.
    Limited to providers that are also operateurs, matching SP_FirstSyncProviders.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncAppointments]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncAppointments] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncAppointments
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55223, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55223, 'AfterKey must be the previous core_id.', 1;

    DECLARE @Page TABLE (AppointmentsID INT NOT NULL PRIMARY KEY);

    BEGIN TRANSACTION;

    INSERT INTO @Page (AppointmentsID)
    SELECT a.AppointmentsID
    FROM dbo.TB_Appointments AS a
    WHERE a.Provider_ID IS NOT NULL
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TB_Provider AS provider
          INNER JOIN dbo.TB_Person AS person
              ON person.Person_ID = provider.Person_ID
          WHERE provider.Provider_ID = a.Provider_ID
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
      AND (@AfterId IS NULL OR a.AppointmentsID > @AfterId)
    ORDER BY a.AppointmentsID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    UPDATE a
    SET SourceID = CONVERT(NVARCHAR(36), NEWID())
    FROM dbo.TB_Appointments AS a
    INNER JOIN @Page AS x ON x.AppointmentsID = a.AppointmentsID
    WHERE NULLIF(LTRIM(RTRIM(a.SourceID)), N'') IS NULL;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    COMMIT TRANSACTION;

    SELECT
        NULLIF(LTRIM(RTRIM(a.SourceID)), N'') AS mobile_id,
        CONVERT(NVARCHAR(150), a.AppointmentsID) AS core_id,
        CONVERT(NVARCHAR(64), a.Provider_ID) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        CONVERT(NVARCHAR(64), a.Appointment_Type) AS type_id,
        NULLIF(LTRIM(RTRIM(a.OwnerKey)), N'') AS location_id,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(a.Subject)), N''), N'Appointment'), 250) AS subject,
        LEFT(CONVERT(NVARCHAR(50), a.Status), 50) AS status,
        LEFT(NULLIF(LTRIM(RTRIM(a.Description)), N''), 150) AS description,
        TODATETIMEOFFSET(a.StartDateTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS start_time,
        TODATETIMEOFFSET(a.EndDateTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS end_time,
        TODATETIMEOFFSET(a.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS created_at,
        TODATETIMEOFFSET(a.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM @Page AS x
    INNER JOIN dbo.TB_Appointments AS a ON a.AppointmentsID = x.AppointmentsID
    LEFT JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = a.Patient_ID
    ORDER BY a.AppointmentsID;
END;
GO
