/*
    Dentrooper360 — V4 single-row Patient synchronization
    (SourceID edition).

    Requirements:
    - Filtered UNIQUE indexes on TB_Person.SourceID and
      TB_Patient.SourceID (both NVARCHAR(50) NULL).
    - Each clinic has its own Core DB.
    - CustomerId is validated and retained for transaction locking,
      not stored with the GUID in these Core rows.

    Operations:
        0 = CREATE
        1 = UPDATE
        2 = soft DELETE

    One result row per call.

    No separate identity-map table, Mobile_ID column, TVP,
    SP_AllocateCoreId, or Desktop application changes.

    Test on a throwaway Core DB first.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ApplyPatientSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyPatientSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyPatientSync]
    @CustomerId       UNIQUEIDENTIFIER,
    @MobileId         NVARCHAR(64),
    @Operation        TINYINT,
    @PersonMobileId   NVARCHAR(64), -- PULL patients.person_id, NOT numeric Core ID
    @CoreId           NVARCHAR(64) = NULL,
    @CreatedAt        DATETIMEOFFSET(7) = NULL,
    @UpdatedAt        DATETIMEOFFSET(7) = NULL,
    @DeletedAt        DATETIMEOFFSET(7) = NULL,
    @CurrencyId       NVARCHAR(64) = NULL,
    @IsVip            BIT = NULL,
    @FileDate         DATETIMEOFFSET(7) = NULL, -- used for TB_Patient.Date_Created when provided
    @ReferralSource   NVARCHAR(MAX) = NULL,     -- no matching desktop insert column
    @Balance          INT = NULL                -- desktop calculates balance elsewhere
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    -- Suppress push outbox triggers while applying inbound Clinic pull changes.
    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    DECLARE
        @MobilePatientGuid          UNIQUEIDENTIFIER = TRY_CONVERT(UNIQUEIDENTIFIER, @MobileId),
        @MobilePersonGuid           UNIQUEIDENTIFIER = TRY_CONVERT(UNIQUEIDENTIFIER, @PersonMobileId),
        @MobilePatientSourceId      NVARCHAR(36),
        @MobilePersonSourceId       NVARCHAR(36),
        @RequestedCorePatientId     INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@CoreId)), N'')),
        @CorePatientId              INT,
        @CorePersonId               INT,
        @PatientCorePersonId        INT,
        @PersonIsActive             INT,
        @CoreCurrencyId             INT,
        @ResolvedPatientName        NVARCHAR(150),
        @ExistingPatientName        NVARCHAR(150),
        @StoredPatientIdCounter     INT,
        @PatientCounterRecordCount  INT,
        @MaximumExistingPatientId   INT,
        @NextCorePatientId          INT,
        @CoreServerDate             DATETIME = DATEADD(DAY, DATEDIFF(DAY, 0, GETDATE()), 0),
        @CreatedDate                DATETIME,
        @ApplicationLockResult      INT,
        @ApplicationLockResource    NVARCHAR(255),
        @RetryAttempt               INT = 0,
        @SqlErrorNumber             INT,
        @SqlErrorMessage            NVARCHAR(4000),
        @Succeeded                  BIT = 0,
        @ResultCoreId               NVARCHAR(64) = @CoreId,
        @ErrorCode                  NVARCHAR(64),
        @ErrorMessage               NVARCHAR(4000),
        @OtherActivePatientCount    INT;

    /*==============================================================
      1. INPUT VALIDATION AND NORMALIZATION
    ==============================================================*/

    IF @CustomerId IS NULL
       OR @CustomerId = '00000000-0000-0000-0000-000000000000'
       OR @MobilePatientGuid IS NULL
       OR @MobilePersonGuid IS NULL
       OR LEN(LTRIM(RTRIM(@MobileId))) <> 36
       OR LEN(LTRIM(RTRIM(@PersonMobileId))) <> 36
       OR @Operation IS NULL
       OR @Operation NOT IN (0, 1, 2)
    BEGIN
        SET @ErrorCode = N'INVALID_INPUT';
        SET @ErrorMessage = N'CustomerId, Patient MobileId and PersonMobileId must be valid GUIDs; operation 0,1,2 required.';
        GOTO ExitProc;
    END;

    SET @MobilePatientSourceId = CONVERT(NVARCHAR(36), @MobilePatientGuid);
    SET @MobilePersonSourceId = CONVERT(NVARCHAR(36), @MobilePersonGuid);
    SET @ApplicationLockResource =
        N'DT360:Patient:'
        + CONVERT(NVARCHAR(36), @CustomerId)
        + N':'
        + @MobilePatientSourceId;
    SET @CreatedDate = COALESCE(CONVERT(DATETIME, @FileDate), @CoreServerDate);

    IF NULLIF(LTRIM(RTRIM(@CoreId)), N'') IS NOT NULL
       AND (@RequestedCorePatientId IS NULL OR @RequestedCorePatientId <= 0)
    BEGIN
        SET @ErrorCode = N'INVALID_CORE_ID';
        SET @ErrorMessage = N'CoreId must be a positive integer when provided.';
        GOTO ExitProc;
    END;

    IF @CurrencyId IS NOT NULL
        SET @CoreCurrencyId = TRY_CONVERT(INT, @CurrencyId);
    ELSE
        SET @CoreCurrencyId = NULL;

    /*==============================================================
      2. TRANSACTION AND RETRY LOOP
    ==============================================================*/

    WHILE @RetryAttempt < 3
    BEGIN
        SET @RetryAttempt += 1;

        SET @CorePatientId = NULL;
        SET @CorePersonId = NULL;
        SET @PatientCorePersonId = NULL;
        SET @ExistingPatientName = NULL;
        SET @PersonIsActive = NULL;
        SET @ResolvedPatientName = NULL;

        BEGIN TRY
            BEGIN TRANSACTION;

            EXEC @ApplicationLockResult = sys.sp_getapplock
                @Resource = @ApplicationLockResource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @ApplicationLockResult < 0
                THROW 53201, 'Unable to lock Patient sync identity; retry later.', 1;

            /*======================================================
              3. RESOLVE PERSON AND PATIENT
            ==============================================================*/

            SELECT
                @CorePersonId = Person_ID,
                @ResolvedPatientName = Full_Name,
                @PersonIsActive = Active
            FROM dbo.TB_Person WITH (UPDLOCK, HOLDLOCK)
            WHERE SourceID = @MobilePersonSourceId;

            IF @CorePersonId IS NULL
                THROW 53202, 'Related Person has not yet been synchronized.', 1;

            SELECT
                @CorePatientId = Patient_ID,
                @PatientCorePersonId = Person_ID,
                @ExistingPatientName = Full_Name
            FROM dbo.TB_Patient WITH (UPDLOCK, HOLDLOCK)
            WHERE SourceID = @MobilePatientSourceId;

            IF @CorePatientId IS NOT NULL
               AND @RequestedCorePatientId IS NOT NULL
               AND @CorePatientId <> @RequestedCorePatientId
            BEGIN
                THROW 53204, 'Supplied CoreId does not match the mapped Patient.', 1;
            END;

            /*======================================================
              4. CREATE
            ==============================================================*/

            IF @Operation = 0
            BEGIN
                IF @CorePatientId IS NOT NULL
                BEGIN
                    IF @PatientCorePersonId <> @CorePersonId
                        THROW 53205, 'Mapped Patient missing or attached to a different Person.', 1;
                END
                ELSE
                BEGIN
                    IF @RequestedCorePatientId IS NOT NULL
                        THROW 53207, 'Unmapped Patient CREATE must not claim an existing numeric CoreId.', 1;

                    IF ISNULL(@PersonIsActive, 0) <> 1
                        THROW 53208, 'Cannot create an active Patient for an inactive Person.', 1;

                    SELECT
                        @PatientCounterRecordCount = COUNT(*),
                        @StoredPatientIdCounter = MAX(MaxValue)
                    FROM dbo.Tb_MaxValues WITH (UPDLOCK, HOLDLOCK)
                    WHERE TableName = N'TB_Patient'
                      AND YearValue IS NULL;

                    IF @PatientCounterRecordCount <> 1
                       OR @StoredPatientIdCounter IS NULL
                    BEGIN
                        THROW 53209, 'TB_Patient counter must exist exactly once.', 1;
                    END;

                    SELECT
                        @MaximumExistingPatientId = COALESCE(MAX(Patient_ID), 0)
                    FROM dbo.TB_Patient WITH (UPDLOCK, HOLDLOCK);

                    IF @StoredPatientIdCounter >= 2147483647
                       OR @MaximumExistingPatientId >= 2147483647
                    BEGIN
                        THROW 53210, 'Patient ID range exhausted.', 1;
                    END;

                    SET @NextCorePatientId =
                        (CASE
                            WHEN @StoredPatientIdCounter > @MaximumExistingPatientId THEN @StoredPatientIdCounter
                            ELSE @MaximumExistingPatientId
                        END) + 1;

                    INSERT dbo.TB_Patient
                    (
                        Patient_ID,
                        Person_ID,
                        Full_Name,
                        Pateint_Nbr,
                        Active,
                        IsVIP,
                        Patient_Currency,
                        Date_Created,
                        User_Created,
                        LocationId,
                        Do_Not_Call,
                        Do_Not_Mail,
                        Do_Not_E_mail,
                        Do_Not_Bill,
                        SourceID
                    )
                    VALUES
                    (
                        @NextCorePatientId,
                        @CorePersonId,
                        @ResolvedPatientName,
                        CONVERT(NVARCHAR(10), @NextCorePatientId),
                        1,
                        COALESCE(@IsVip, CONVERT(BIT, 0)),
                        @CoreCurrencyId,
                        @CreatedDate,
                        -1,
                        NULL,
                        0,
                        0,
                        0,
                        0,
                        @MobilePatientSourceId
                    );

                    UPDATE dbo.Tb_MaxValues
                    SET MaxValue =
                        CASE
                            WHEN MaxValue < @NextCorePatientId THEN @NextCorePatientId
                            ELSE MaxValue
                        END
                    WHERE TableName = N'TB_Patient'
                      AND YearValue IS NULL;

                    IF @@ROWCOUNT <> 1
                        THROW 53211, 'Unable to advance Patient counter.', 1;

                    SET @CorePatientId = @NextCorePatientId;
                END;
            END

            /*======================================================
              5. UPDATE
            ==============================================================*/

            ELSE IF @Operation = 1
            BEGIN
                IF @CorePatientId IS NULL
                    THROW 53206, 'Patient SourceID not found in Core; retry CREATE first.', 1;

                IF @PatientCorePersonId <> @CorePersonId
                    THROW 53212, 'Mapped Patient does not belong to supplied Person GUID.', 1;

                UPDATE dbo.TB_Patient
                SET
                    IsVIP = COALESCE(@IsVip, IsVIP),
                    Patient_Currency = COALESCE(@CoreCurrencyId, Patient_Currency),
                    Full_Name = @ResolvedPatientName,
                    User_Modified = -1,
                    Date_Modified = @CoreServerDate
                WHERE Patient_ID = @CorePatientId
                  AND Person_ID = @CorePersonId;

                IF @@ROWCOUNT <> 1
                    THROW 53213, 'Patient UPDATE affected no row.', 1;

                -- Name & appointment subject changes are primarily handled by
                -- the Person procedure; this also reconciles a stale Patient name.
                IF ISNULL(@ExistingPatientName, N'') <> ISNULL(@ResolvedPatientName, N'')
                   AND NULLIF(@ExistingPatientName, N'') IS NOT NULL
                   AND NULLIF(@ResolvedPatientName, N'') IS NOT NULL
                   AND EXISTS
                   (
                       SELECT 1
                       FROM dbo.TB_Parameters
                       WHERE ParamCode = N'AppSubject'
                         AND PrivalgeAccess = N'DEFAULT'
                         AND CHARINDEX(N'L', CONVERT(NVARCHAR(100), ParamValue)) > 0
                   )
                BEGIN
                    EXEC dbo.sp_UpdateSubject
                        @ExistingPatientName,
                        @ResolvedPatientName,
                        @CorePatientId;
                END;
            END

            /*======================================================
              6. DELETE
            ==============================================================*/

            ELSE
            BEGIN
                IF @CorePatientId IS NULL
                    THROW 53206, 'Patient SourceID not found in Core; retry CREATE first.', 1;

                IF @PatientCorePersonId <> @CorePersonId
                    THROW 53212, 'Mapped Patient does not belong to supplied Person GUID.', 1;

                -- Desktop patient-list DELETE deactivates BOTH Patient and Person.
                -- Another active Patient on the same Person would leave a
                -- contradictory state.
                SELECT
                    @OtherActivePatientCount = COUNT(*)
                FROM dbo.TB_Patient WITH (UPDLOCK, HOLDLOCK)
                WHERE Person_ID = @CorePersonId
                  AND Patient_ID <> @CorePatientId
                  AND Active = 1;

                IF @OtherActivePatientCount > 0
                    THROW 53214, 'Cannot deactivate shared Person while another Patient is active.', 1;

                EXEC dbo.sp_Deactivate_Patient @CorePatientId;

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Patient
                    WHERE Patient_ID = @CorePatientId
                      AND Person_ID = @CorePersonId
                      AND Active = 0
                )
                OR NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Person
                    WHERE Person_ID = @CorePersonId
                      AND Active = 0
                )
                BEGIN
                    THROW 53215, 'Patient deactivation did not deactivate both Person and Patient.', 1;
                END;
            END;

            COMMIT TRANSACTION;

            SET @Succeeded = 1;
            SET @ResultCoreId = CONVERT(NVARCHAR(64), @CorePatientId);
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
                    WHEN @SqlErrorNumber IN (53201, 1222)
                        THEN N'RETRYABLE_LOCK'
                    WHEN @SqlErrorNumber = 53202
                        THEN N'PERSON_NOT_READY'
                    WHEN @SqlErrorNumber = 1205
                        THEN N'DEADLOCK'
                    WHEN @SqlErrorNumber IN (2601, 2627)
                        THEN N'DUPLICATE_KEY'
                    WHEN @SqlErrorNumber = 53204
                        THEN N'CORE_ID_MISMATCH'
                    WHEN @SqlErrorNumber = 53206
                        THEN N'MAPPING_NOT_FOUND'
                    WHEN @SqlErrorNumber BETWEEN 53203 AND 53215
                        THEN N'VALIDATION_FAILED'
                    ELSE N'APPLY_FAILED'
                END;

            SET @ErrorMessage = LEFT(@SqlErrorMessage, 4000);
            SET @ResultCoreId = COALESCE(CONVERT(NVARCHAR(64), @CorePatientId), @CoreId);
            GOTO ExitProc;
        END CATCH;
    END;

    SET @ErrorCode = N'APPLY_FAILED';
    SET @ErrorMessage = N'Patient sync retry attempts exhausted.';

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
