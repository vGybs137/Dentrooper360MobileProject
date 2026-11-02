SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID(N'[dbo].[SP_ApplyAppointmentSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyAppointmentSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyAppointmentSync]
    @Rows [dbo].[AppointmentSyncRow] READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ServerDate datetime = DATEADD(DAY, 0, DATEDIFF(DAY, 0, GETDATE()));

    DECLARE @Resolved TABLE
    (
        MobileId nvarchar(64) NOT NULL,
        CoreId nvarchar(64) NULL,
        Operation tinyint NOT NULL,
        ProviderId nvarchar(64) NULL,
        PatientId bigint NULL,
        PatientIdText nvarchar(64) NULL,
        TypeId nvarchar(64) NULL,
        LocationId nvarchar(64) NULL,
        Subject nvarchar(256) NULL,
        Status nvarchar(64) NULL,
        Description nvarchar(max) NULL,
        StartTime datetime NULL,
        EndTime datetime NULL
    );

    DECLARE @Inserted TABLE
    (
        AppointmentId bigint NOT NULL,
        MobileId nvarchar(64) NOT NULL
    );

    DECLARE @Results TABLE
    (
        MobileId nvarchar(64) NOT NULL,
        CoreId nvarchar(64) NULL,
        Operation tinyint NOT NULL,
        Succeeded bit NOT NULL,
        ErrorCode nvarchar(64) NULL,
        ErrorMessage nvarchar(4000) NULL
    );

    INSERT INTO @Resolved
    (
        MobileId,
        CoreId,
        Operation,
        ProviderId,
        PatientId,
        PatientIdText,
        TypeId,
        LocationId,
        Subject,
        Status,
        Description,
        StartTime,
        EndTime
    )
    SELECT
        rows.MobileId,
        NULLIF(rows.CoreId, N''),
        rows.Operation,
        NULLIF(rows.ProviderId, N''),
        COALESCE(byCore.[Patient_ID], byMobile.[Patient_ID]),
        NULLIF(rows.PatientId, N''),
        rows.TypeId,
        rows.LocationId,
        rows.Subject,
        rows.Status,
        rows.Description,
        rows.StartTime,
        rows.EndTime
    FROM @Rows AS rows
    LEFT JOIN [dbo].[TB_Patient] AS byCore
        ON CONVERT(nvarchar(64), byCore.[Patient_ID]) = rows.PatientId
    LEFT JOIN [dbo].[TB_Patient] AS byMobile
        ON byMobile.[Mobile_ID] = rows.PatientId;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO [dbo].[TB_Appointment]
        (
            [Mobile_ID],
            [Patient_ID],
            [Provider],
            [Type],
            [Location],
            [Subject],
            [Status],
            [Description],
            [Start_Time],
            [End_Time],
            [Active],
            [Date_Created]
        )
        OUTPUT
            inserted.[Appointment_ID],
            inserted.[Mobile_ID]
        INTO @Inserted (AppointmentId, MobileId)
        SELECT
            rows.MobileId,
            rows.PatientId,
            rows.ProviderId,
            rows.TypeId,
            rows.LocationId,
            rows.Subject,
            rows.Status,
            rows.Description,
            rows.StartTime,
            rows.EndTime,
            CONVERT(bit, 1),
            @ServerDate
        FROM @Resolved AS rows
        WHERE rows.Operation = 0
            AND (rows.PatientIdText IS NULL OR rows.PatientId IS NOT NULL)
            AND NOT EXISTS
            (
                SELECT 1
                FROM [dbo].[TB_Appointment] AS appointment
                WHERE appointment.[Mobile_ID] = rows.MobileId
            );

        UPDATE appointment
        SET
            [Patient_ID] = CASE
                WHEN rows.PatientIdText IS NULL THEN appointment.[Patient_ID]
                ELSE rows.PatientId
            END,
            [Provider] = COALESCE(rows.ProviderId, appointment.[Provider]),
            [Type] = COALESCE(rows.TypeId, appointment.[Type]),
            [Location] = COALESCE(rows.LocationId, appointment.[Location]),
            [Subject] = COALESCE(rows.Subject, appointment.[Subject]),
            [Status] = COALESCE(rows.Status, appointment.[Status]),
            [Description] = COALESCE(rows.Description, appointment.[Description]),
            [Start_Time] = COALESCE(rows.StartTime, appointment.[Start_Time]),
            [End_Time] = COALESCE(rows.EndTime, appointment.[End_Time]),
            [Active] = CONVERT(bit, 1),
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Appointment] AS appointment
        INNER JOIN @Resolved AS rows
            ON CONVERT(nvarchar(64), appointment.[Appointment_ID]) = rows.CoreId
        WHERE rows.Operation = 1
            AND rows.CoreId IS NOT NULL
            AND (rows.PatientIdText IS NULL OR rows.PatientId IS NOT NULL);

        UPDATE appointment
        SET
            [Active] = 0,
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Appointment] AS appointment
        INNER JOIN @Resolved AS rows
            ON CONVERT(nvarchar(64), appointment.[Appointment_ID]) = rows.CoreId
        WHERE rows.Operation = 2
            AND rows.CoreId IS NOT NULL;

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            inserted.MobileId,
            CONVERT(nvarchar(64), inserted.AppointmentId),
            CONVERT(tinyint, 0),
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Inserted AS inserted;

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            CONVERT(nvarchar(64), match.Appointment_ID),
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Resolved AS rows
        CROSS APPLY
        (
            SELECT TOP (1) appointment.Appointment_ID
            FROM [dbo].[TB_Appointment] AS appointment
            WHERE appointment.[Mobile_ID] = rows.MobileId
            ORDER BY appointment.Appointment_ID
        ) AS match
        WHERE rows.Operation = 0
            AND NOT EXISTS
            (
                SELECT 1
                FROM @Inserted AS inserted
                WHERE inserted.MobileId = rows.MobileId
            );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            N'PATIENT_NOT_FOUND',
            N'Appointment patient was not found.'
        FROM @Resolved AS rows
        WHERE rows.Operation = 0
            AND rows.PatientIdText IS NOT NULL
            AND rows.PatientId IS NULL
            AND NOT EXISTS
            (
                SELECT 1
                FROM @Results AS results
                WHERE results.MobileId = rows.MobileId
                    AND results.Operation = 0
            );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            N'APPLY_FAILED',
            N'Appointment was not created.'
        FROM @Resolved AS rows
        WHERE rows.Operation = 0
            AND NOT EXISTS
            (
                SELECT 1
                FROM @Results AS results
                WHERE results.MobileId = rows.MobileId
                    AND results.Operation = 0
            );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Resolved AS rows
        WHERE rows.Operation = 1
          AND rows.CoreId IS NOT NULL
          AND (rows.PatientIdText IS NULL OR rows.PatientId IS NOT NULL)
          AND EXISTS
          (
              SELECT 1
              FROM [dbo].[TB_Appointment] AS appointment
              WHERE CONVERT(nvarchar(64), appointment.[Appointment_ID]) = rows.CoreId
          );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            CASE
                WHEN rows.PatientIdText IS NOT NULL AND rows.PatientId IS NULL THEN N'PATIENT_NOT_FOUND'
                ELSE N'NOT_FOUND'
            END,
            CASE
                WHEN rows.PatientIdText IS NOT NULL AND rows.PatientId IS NULL THEN N'Appointment patient was not found.'
                ELSE N'Appointment was not found.'
            END
        FROM @Resolved AS rows
        WHERE rows.Operation = 1
          AND NOT EXISTS
          (
              SELECT 1
              FROM @Results AS results
              WHERE results.MobileId = rows.MobileId
                  AND results.Operation = 1
          );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Resolved AS rows
        WHERE rows.Operation = 2;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        DECLARE @ErrorMessage nvarchar(4000) = LEFT(ERROR_MESSAGE(), 4000);

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF @ErrorMessage IS NULL OR @ErrorMessage = N''
            SET @ErrorMessage = N'Appointment sync failed.';

        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0) AS Succeeded,
            CONVERT(nvarchar(64), N'APPLY_FAILED') AS ErrorCode,
            CONVERT(nvarchar(4000), @ErrorMessage) AS ErrorMessage
        FROM @Rows AS rows;

        RETURN;
    END CATCH

    SELECT
        results.MobileId,
        results.CoreId,
        results.Operation,
        results.Succeeded,
        results.ErrorCode,
        results.ErrorMessage
    FROM @Results AS results;
END;
