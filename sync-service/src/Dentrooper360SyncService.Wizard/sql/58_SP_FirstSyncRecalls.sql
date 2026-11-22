/*
    Dentrooper360 — page recalls from Core for initial tenant load.
    Same readiness and hydrate projection as SP_ClaimPushRecalls (non-delete rows).
    Limited to providers that are also operateurs, matching SP_FirstSyncProviders.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncRecalls]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncRecalls] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncRecalls
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55226, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55226, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.RC_ID) AS core_id,
        CONVERT(NVARCHAR(64), src.RC_Provider) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        NULLIF(LTRIM(RTRIM(appointment.SourceID)), N'') AS appointment_id,
        LEFT(NULLIF(LTRIM(RTRIM(src.RC_Service_Code)), N''), 50) AS service_code,
        LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_En)), N''), 255) AS service_name_en,
        LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_Ar)), N''), 255) AS service_name_ar,
        LEFT(NULLIF(LTRIM(RTRIM(src.RC_ServiceDesc_Fr)), N''), 255) AS service_name_fr,
        COALESCE(src.RC_Interval, src.RC_IntervalInDay) AS interval,
        src.RC_ReminderInterval AS reminder_interval,
        TODATETIMEOFFSET(src.RC_Date, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS [date],
        TODATETIMEOFFSET(src.RC_Due_Date, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS due_date,
        LEFT(NULLIF(LTRIM(RTRIM(src.RC_Note)), N''), 4000) AS note,
        CONVERT(BIT, ISNULL(src.Active, 1)) AS is_active,
        COALESCE(TODATETIMEOFFSET(src.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.TB_Recall AS src
    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.RC_Patient_ID
    LEFT JOIN dbo.TB_Appointments AS appointment ON appointment.AppointmentsID = src.RC_AppointmentID
    WHERE src.RC_Provider IS NOT NULL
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
    AND (@AfterId IS NULL OR src.RC_ID > @AfterId)
    ORDER BY src.RC_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
