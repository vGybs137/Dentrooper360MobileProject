/*
    Dentrooper360 — V4 single-row Appointment synchronization
    (SourceID edition).

    Requirements:
    - Filtered UNIQUE indexes on the NVARCHAR(50) SourceID columns
      in TB_Patient and TB_Appointments.
    - Each clinic has its own Core DB.
    - CustomerId is validated and retained for transaction locking,
      not stored with the GUID in these Core rows.

    Operations:
        0 = CREATE
        1 = UPDATE
        2 = soft DELETE

    One result row per call.

    Date/time assumptions:
    - @StartTime and @EndTime are an instant, carried with an offset.
    - Core stores StartDateTime and EndDateTime as the clinic wall clock.
    - The clinic offset is the Core SQL Server offset, the same offset
      core-to-mobile attaches with SYSDATETIMEOFFSET().

    Core references:
    - LocationId is the numeric Core TB_Location.Location_ID as a string,
      already extracted from any customer@id reference by the mobile backend.
    - LocationId is stored into OwnerKey as a decimal varchar.
    - ProviderId is a Core TB_Provider.Provider_ID.

    Limitations:
    - This does NOT implement the interactive desktop conflict warning flow.
    - sp_CancelRecall is invoked by its verified @AppID name on first soft
      DELETE, but its effects still require test verification.

    Test on a throwaway Core DB first.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ApplyAppointmentSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyAppointmentSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyAppointmentSync]
    @CustomerId       UNIQUEIDENTIFIER,
    @MobileId         NVARCHAR(64),
    @Operation        TINYINT,
    @PatientMobileId  NVARCHAR(64),        -- PULL appointments.patient_id (mobile GUID)
    @CoreId           NVARCHAR(64) = NULL, -- Previously ACKed numeric AppointmentsID
    @ProviderId       NVARCHAR(64) = NULL, -- Numeric CORE provider key; never a GUID
    @TypeId           NVARCHAR(64) = NULL, -- Numeric CORE appointment type
    @LocationId       NVARCHAR(64) = NULL, -- Numeric Core Location_ID => TB_Appointments.OwnerKey
    @Subject          NVARCHAR(MAX) = NULL,
    @Status           NVARCHAR(100) = NULL,
    @Description      NVARCHAR(MAX) = NULL,
    @StartTime        DATETIMEOFFSET(7) = NULL,
    @EndTime          DATETIMEOFFSET(7) = NULL,
    @CreatedAt        DATETIMEOFFSET(7) = NULL, -- used for TB_Appointments.Date_Created when provided
    @UpdatedAt        DATETIMEOFFSET(7) = NULL,
    @DeletedAt        DATETIMEOFFSET(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    -- Suppress push outbox triggers while applying inbound Clinic pull changes.
    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    DECLARE
        @MobileAppointmentGuid          UNIQUEIDENTIFIER = TRY_CONVERT(UNIQUEIDENTIFIER, NULLIF(LTRIM(RTRIM(@MobileId)), N'')),
        @MobilePatientGuid              UNIQUEIDENTIFIER = TRY_CONVERT(UNIQUEIDENTIFIER, NULLIF(LTRIM(RTRIM(@PatientMobileId)), N'')),
        @MobileAppointmentSourceId      NVARCHAR(36),
        @MobilePatientSourceId          NVARCHAR(36),
        @RequestedCoreAppointmentId     INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@CoreId)), N'')),
        @CoreProviderId                 INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@ProviderId)), N'')),
        @CoreAppointmentTypeId          INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@TypeId)), N'')),
        @CoreLocationId                 INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@LocationId)), N'')),
        @AppointmentStartDate           DATETIME = TRY_CONVERT(DATETIME, SWITCHOFFSET(@StartTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET()))),
        @AppointmentEndDate             DATETIME = TRY_CONVERT(DATETIME, SWITCHOFFSET(@EndTime, DATEPART(TZOFFSET, SYSDATETIMEOFFSET()))),
        @CoreServerDate                 DATETIME = DATEADD(DAY, DATEDIFF(DAY, 0, GETDATE()), 0),
        @CreatedDate                    DATETIME,
        @CoreAppointmentId              INT,
        @CorePatientId                  INT,
        @AppointmentCorePatientId       INT,
        @ResolvedPatientName            NVARCHAR(150),
        @ExistingAppointmentStatus      VARCHAR(50),
        @ResolvedSubject                NVARCHAR(250),
        @ResolvedStatus                 VARCHAR(50),
        @ApplicationLockResult          INT,
        @ApplicationLockResource        NVARCHAR(255),
        @RetryAttempt                   INT = 0,
        @SqlErrorNumber                 INT,
        @SqlErrorMessage                NVARCHAR(4000),
        @Succeeded                      BIT = 0,
        @ResultCoreId                   NVARCHAR(64) = @CoreId,
        @ErrorCode                      NVARCHAR(64),
        @ErrorMessage                   NVARCHAR(4000);

    /*==============================================================
      1. INPUT VALIDATION AND NORMALIZATION
    ==============================================================*/

    IF @CustomerId IS NULL
       OR @CustomerId = '00000000-0000-0000-0000-000000000000'
       OR @MobileAppointmentGuid IS NULL
       OR @MobilePatientGuid IS NULL
       OR LEN(LTRIM(RTRIM(@MobileId))) <> 36
       OR LEN(LTRIM(RTRIM(@PatientMobileId))) <> 36
       OR @Operation IS NULL
       OR @Operation NOT IN (0, 1, 2)
    BEGIN
        SET @ErrorCode = N'INVALID_INPUT';
        SET @ErrorMessage = N'CustomerId, MobileId, PatientMobileId, and operation (0, 1, or 2) are required.';
        GOTO ExitProc;
    END;

    SET @MobileAppointmentSourceId = CONVERT(NVARCHAR(36), @MobileAppointmentGuid);
    SET @MobilePatientSourceId = CONVERT(NVARCHAR(36), @MobilePatientGuid);
    SET @ApplicationLockResource =
        N'DT360:Appointment:'
        + CONVERT(NVARCHAR(36), @CustomerId)
        + N':'
        + @MobileAppointmentSourceId;
    SET @CreatedDate = COALESCE(CONVERT(DATETIME, @CreatedAt), @CoreServerDate);

    IF NULLIF(LTRIM(RTRIM(@CoreId)), N'') IS NOT NULL
       AND (@RequestedCoreAppointmentId IS NULL OR @RequestedCoreAppointmentId <= 0)

       OR NULLIF(LTRIM(RTRIM(@ProviderId)), N'') IS NOT NULL
       AND (@CoreProviderId IS NULL OR @CoreProviderId <= 0)

       OR NULLIF(LTRIM(RTRIM(@TypeId)), N'') IS NOT NULL
       AND (@CoreAppointmentTypeId IS NULL OR @CoreAppointmentTypeId <= 0)

       OR NULLIF(LTRIM(RTRIM(@LocationId)), N'') IS NOT NULL
       AND (@CoreLocationId IS NULL OR @CoreLocationId <= 0)
    BEGIN
        SET @ErrorCode = N'INVALID_CORE_REFERENCE';
        SET @ErrorMessage = N'CoreId, ProviderId, TypeId, and LocationId must be positive numeric Core IDs when supplied.';
        GOTO ExitProc;
    END;

    IF (@Subject IS NOT NULL AND DATALENGTH(@Subject) > 500)
       OR (@Description IS NOT NULL AND DATALENGTH(@Description) > 300)
       OR (@Status IS NOT NULL AND LEN(@Status) > 50)
    BEGIN
        SET @ErrorCode = N'VALUE_TOO_LONG';
        SET @ErrorMessage = N'Subject max 250 characters; description max 150; status max 50.';
        GOTO ExitProc;
    END;

    IF (@Operation = 0 AND
        (@AppointmentStartDate IS NULL OR @AppointmentEndDate IS NULL OR @AppointmentStartDate >= @AppointmentEndDate))

       OR (@Operation = 1 AND
           @AppointmentStartDate IS NOT NULL
           AND @AppointmentEndDate IS NOT NULL
           AND @AppointmentStartDate >= @AppointmentEndDate)

       OR (@Operation <> 2
           AND @Status IS NOT NULL
           AND LTRIM(RTRIM(@Status)) = N'Deleted')
    BEGIN
        SET @ErrorCode = N'INVALID_APPOINTMENT';
        SET @ErrorMessage = N'CREATE needs StartTime < EndTime; deleted status requires DELETE operation.';
        GOTO ExitProc;
    END;

    /*==============================================================
      2. TRANSACTION AND RETRY LOOP
    ==============================================================*/

    WHILE @RetryAttempt < 3
    BEGIN
        SET @RetryAttempt += 1;

        SET @CoreAppointmentId = NULL;
        SET @CorePatientId = NULL;
        SET @AppointmentCorePatientId = NULL;
        SET @ResolvedPatientName = NULL;
        SET @ExistingAppointmentStatus = NULL;
        SET @ResolvedSubject = NULL;
        SET @ResolvedStatus = NULL;

        BEGIN TRY
            BEGIN TRANSACTION;

            EXEC @ApplicationLockResult = sys.sp_getapplock
                @Resource = @ApplicationLockResource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @ApplicationLockResult < 0
                THROW 54201, 'Unable to lock Appointment identity; retry later.', 1;

            /*======================================================
              3. RESOLVE PATIENT AND APPOINTMENT
            ==============================================================*/

            -- Patient GUID refers to the originating mobile Patient,
            -- not Core Patient_ID.
            SELECT
                @CorePatientId = Patient_ID,
                @ResolvedPatientName = Full_Name
            FROM dbo.TB_Patient WITH (HOLDLOCK)
            WHERE SourceID = @MobilePatientSourceId;

            IF @CorePatientId IS NULL
                THROW 54202, 'Patient is not mapped in Core; retry after Patient synchronization.', 1;

            SELECT
                @CoreAppointmentId = AppointmentsID,
                @AppointmentCorePatientId = Patient_ID,
                @ExistingAppointmentStatus = Status
            FROM dbo.TB_Appointments WITH (UPDLOCK, HOLDLOCK)
            WHERE SourceID = @MobileAppointmentSourceId;

            IF @CoreAppointmentId IS NOT NULL
               AND @RequestedCoreAppointmentId IS NOT NULL
               AND @CoreAppointmentId <> @RequestedCoreAppointmentId
            BEGIN
                THROW 54204, 'Supplied CoreId does not match mapped Appointment.', 1;
            END;

            /*======================================================
              4. CREATE
            ==============================================================*/

            IF @Operation = 0
            BEGIN
                IF @CoreAppointmentId IS NOT NULL
                BEGIN
                    IF @AppointmentCorePatientId <> @CorePatientId
                        THROW 54205, 'Mapped Appointment missing or linked to different Patient.', 1;
                END
                ELSE
                BEGIN
                    IF @RequestedCoreAppointmentId IS NOT NULL
                        THROW 54207, 'Unmapped CREATE cannot claim an existing numeric CoreId.', 1;

                    -- Ordinary mobile appointments must resolve to a real clinic
                    -- and provider; otherwise SQL might save an invisible schedule row.
                    IF @CoreLocationId IS NULL
                        THROW 54213, 'CREATE requires a numeric Core Location_ID (OwnerKey).', 1;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM dbo.TB_Location
                        WHERE Location_ID = @CoreLocationId
                    )
                        THROW 54214, 'Core Location_ID not found in TB_Location.', 1;

                    IF @CoreProviderId IS NULL
                        THROW 54215, 'CREATE requires a numeric Core Provider_ID.', 1;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM dbo.TB_Provider
                        WHERE Provider_ID = @CoreProviderId
                    )
                        THROW 54216, 'Core Provider_ID not found in TB_Provider.', 1;

                    SET @ResolvedSubject = COALESCE(@Subject, @ResolvedPatientName);
                    SET @ResolvedStatus =
                        COALESCE(NULLIF(LTRIM(RTRIM(@Status)), N''), N'New');

                    INSERT dbo.TB_Appointments
                    (
                        StartDateTime,
                        EndDateTime,
                        Subject,
                        AllDayEvent,
                        Provider_ID,
                        Patient_ID,
                        Description,
                        Visible,
                        HasReminder,
                        Date_Created,
                        User_Created,
                        Status,
                        OwnerKey,
                        Appointment_Type,
                        IsLate,
                        SourceID
                    )
                    VALUES
                    (
                        @AppointmentStartDate,
                        @AppointmentEndDate,
                        @ResolvedSubject,
                        0,
                        @CoreProviderId,
                        @CorePatientId,
                        @Description,
                        1,
                        0,
                        @CreatedDate,
                        -1,
                        @ResolvedStatus,
                        CONVERT(VARCHAR(50), @CoreLocationId),
                        @CoreAppointmentTypeId,
                        0,
                        @MobileAppointmentSourceId
                    );

                    SET @CoreAppointmentId = CONVERT(INT, SCOPE_IDENTITY());

                    IF @CoreAppointmentId IS NULL
                        THROW 54208, 'Unable to retrieve the generated AppointmentsID.', 1;
                END;
            END

            /*======================================================
              5. UPDATE
            ==============================================================*/

            ELSE IF @Operation = 1
            BEGIN
                IF @CoreAppointmentId IS NULL
                    THROW 54206, 'Appointment SourceID not found in Core; retry CREATE first.', 1;

                IF @AppointmentCorePatientId <> @CorePatientId
                    THROW 54209, 'Mapped Appointment missing or linked to a different Patient.', 1;

                IF @ExistingAppointmentStatus = 'Deleted'
                    THROW 54210, 'Cannot update an already deleted Appointment.', 1;

                IF @CoreLocationId IS NOT NULL
                   AND NOT EXISTS
                   (
                       SELECT 1
                       FROM dbo.TB_Location
                       WHERE Location_ID = @CoreLocationId
                   )
                    THROW 54214, 'Core Location_ID not found in TB_Location.', 1;

                IF @CoreProviderId IS NOT NULL
                   AND NOT EXISTS
                   (
                       SELECT 1
                       FROM dbo.TB_Provider
                       WHERE Provider_ID = @CoreProviderId
                   )
                    THROW 54216, 'Core Provider_ID not found in TB_Provider.', 1;

                UPDATE dbo.TB_Appointments
                SET
                    StartDateTime = COALESCE(@AppointmentStartDate, StartDateTime),
                    EndDateTime = COALESCE(@AppointmentEndDate, EndDateTime),
                    Subject = COALESCE(@Subject, Subject),
                    Description = COALESCE(@Description, Description),
                    Provider_ID = COALESCE(@CoreProviderId, Provider_ID),
                    OwnerKey = CASE
                        WHEN @CoreLocationId IS NOT NULL
                            THEN CONVERT(VARCHAR(50), @CoreLocationId)
                        ELSE OwnerKey
                    END,
                    Appointment_Type = COALESCE(@CoreAppointmentTypeId, Appointment_Type),
                    Status = COALESCE(NULLIF(CONVERT(VARCHAR(50), @Status), ''), Status),
                    User_Modified = -1,
                    Date_Modified = @CoreServerDate
                WHERE AppointmentsID = @CoreAppointmentId
                  AND Patient_ID = @CorePatientId
                  AND COALESCE(@AppointmentStartDate, StartDateTime) IS NOT NULL
                  AND COALESCE(@AppointmentEndDate, EndDateTime) IS NOT NULL
                  AND COALESCE(@AppointmentStartDate, StartDateTime)
                      < COALESCE(@AppointmentEndDate, EndDateTime);

                IF @@ROWCOUNT <> 1
                    THROW 54211, 'UPDATE would produce invalid appointment time range.', 1;
            END

            /*======================================================
              6. DELETE
            ==============================================================*/

            ELSE
            BEGIN
                IF @CoreAppointmentId IS NULL
                    THROW 54206, 'Appointment SourceID not found in Core; retry CREATE first.', 1;

                IF @AppointmentCorePatientId <> @CorePatientId
                    THROW 54209, 'Mapped Appointment missing or linked to a different Patient.', 1;

                -- Idempotent DELETE: if already Deleted, skip
                -- non-idempotent recall SP.
                IF ISNULL(@ExistingAppointmentStatus, '') <> 'Deleted'
                BEGIN
                    UPDATE dbo.TB_Appointments
                    SET
                        Status = 'Deleted',
                        User_Modified = -1,
                        Date_Modified = @CoreServerDate
                    WHERE AppointmentsID = @CoreAppointmentId
                      AND Patient_ID = @CorePatientId;

                    IF @@ROWCOUNT <> 1
                        THROW 54212, 'DELETE status update affected no row.', 1;
                END;

                -- Service cleanup is safe to repeat even if the status
                -- was already Deleted.
                DELETE FROM dbo.TB_AppointmentServices
                WHERE AppointmentsID = @CoreAppointmentId;

                -- Recall cancellation should run only once,
                -- after the first status transition.
                IF ISNULL(@ExistingAppointmentStatus, '') <> 'Deleted'
                    EXEC dbo.sp_CancelRecall @AppID = @CoreAppointmentId;
            END;

            COMMIT TRANSACTION;

            SET @Succeeded = 1;
            SET @ResultCoreId = CONVERT(NVARCHAR(64), @CoreAppointmentId);
            GOTO ExitProc;
        END TRY
        BEGIN CATCH
            SET @SqlErrorNumber = ERROR_NUMBER();
            SET @SqlErrorMessage = ERROR_MESSAGE();

            IF XACT_STATE() <> 0
                ROLLBACK TRANSACTION;

            IF @Operation = 0
               AND @SqlErrorNumber IN (2601, 2627, 1205)
               AND @RetryAttempt < 3
            BEGIN
                CONTINUE;
            END;

            SET @ErrorCode =
                CASE
                    WHEN @SqlErrorNumber IN (54201, 1222)
                        THEN N'RETRYABLE_LOCK'
                    WHEN @SqlErrorNumber = 54202
                        THEN N'PATIENT_NOT_READY'
                    WHEN @SqlErrorNumber = 1205
                        THEN N'DEADLOCK'
                    WHEN @SqlErrorNumber IN (2601, 2627)
                        THEN N'DUPLICATE_KEY'
                    WHEN @SqlErrorNumber = 54204
                        THEN N'CORE_ID_MISMATCH'
                    WHEN @SqlErrorNumber = 54206
                        THEN N'MAPPING_NOT_FOUND'
                    WHEN @SqlErrorNumber = 54213
                        THEN N'LOCATION_REQUIRED'
                    WHEN @SqlErrorNumber = 54214
                        THEN N'LOCATION_NOT_FOUND'
                    WHEN @SqlErrorNumber = 54215
                        THEN N'PROVIDER_REQUIRED'
                    WHEN @SqlErrorNumber = 54216
                        THEN N'PROVIDER_NOT_FOUND'
                    WHEN @SqlErrorNumber BETWEEN 54203 AND 54212
                        THEN N'VALIDATION_FAILED'
                    ELSE N'APPLY_FAILED'
                END;

            SET @ErrorMessage = LEFT(@SqlErrorMessage, 4000);
            SET @ResultCoreId = COALESCE(CONVERT(NVARCHAR(64), @CoreAppointmentId), @CoreId);
            GOTO ExitProc;
        END CATCH;
    END;

    SET @ErrorCode = N'APPLY_FAILED';
    SET @ErrorMessage = N'Appointment sync retry attempts exhausted.';

ExitProc:
    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    SELECT
        @MobileId AS MobileId,
        @ResultCoreId AS CoreId,
        @Operation AS Operation,
        @Succeeded AS Succeeded,
        @ErrorCode AS ErrorCode,
        @ErrorMessage AS ErrorMessage;
END;
GO
