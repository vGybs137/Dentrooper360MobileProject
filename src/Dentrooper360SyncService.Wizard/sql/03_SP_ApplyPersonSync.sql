/*
    Dentrooper360 — V4 single-row Person synchronization
    (SourceID edition).

    Requirements:
    - dbo.TB_Person.SourceID must be NVARCHAR(50) NULL.
    - A filtered UNIQUE index must exist on SourceID:
          WHERE SourceID IS NOT NULL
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

IF OBJECT_ID(N'[dbo].[SP_ApplyPersonSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyPersonSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyPersonSync]
    @CustomerId      UNIQUEIDENTIFIER,
    @MobileId        NVARCHAR(64),
    @Operation       TINYINT,
    @CoreId          NVARCHAR(64) = NULL,
    @CreatedAt       DATETIMEOFFSET(7) = NULL,
    @UpdatedAt       DATETIMEOFFSET(7) = NULL,
    @DeletedAt       DATETIMEOFFSET(7) = NULL,
    @GenderId        NVARCHAR(64) = NULL,
    @BloodTypeId     NVARCHAR(64) = NULL,
    @TitleId         NVARCHAR(64) = NULL,
    @FirstName       NVARCHAR(75) = NULL,
    @FatherName      NVARCHAR(75) = NULL,
    @LastName        NVARCHAR(75) = NULL,
    @BirthDate       DATE = NULL,
    @Address         NVARCHAR(250) = NULL,
    @CountryCode     NVARCHAR(50) = NULL,
    @PhoneNumber     NVARCHAR(50) = NULL,
    @EmailAddress    NVARCHAR(150) = NULL,
    @IsActive        BIT = NULL,
    @ProfilePhoto    NVARCHAR(MAX) = NULL, -- Base64 from PULL
    @UseIraqFullName BIT = 0               -- MUST come from actual clinic license
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    -- Suppress push outbox triggers while applying inbound Clinic pull changes.
    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    DECLARE
        @MobilePersonGuid            UNIQUEIDENTIFIER = TRY_CONVERT(UNIQUEIDENTIFIER, @MobileId),
        @MobilePersonSourceId        NVARCHAR(36),
        @RequestedCorePersonId       INT = TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@CoreId)), N'')),
        @CorePersonId                INT,
        @NextCorePersonId            INT,
        @StoredPersonIdCounter       INT,
        @PersonCounterRecordCount    INT,
        @MaximumExistingPersonId     INT,
        @CoreGenderId                INT,
        @CoreBloodTypeId             INT,
        @CoreTitleId                 INT,
        @NormalizedCountryCode       VARCHAR(50),
        @DecodedProfilePhoto         VARBINARY(MAX),
        @CoreServerDate              DATETIME = DATEADD(DAY, DATEDIFF(DAY, 0, GETDATE()), 0),
        @CreatedDate                 DATETIME,
        @ResolvedFirstName           NVARCHAR(75),
        @ResolvedLastName            NVARCHAR(75),
        @ResolvedFatherName          NVARCHAR(75),
        @ResolvedMotherName          NVARCHAR(75),
        @ResolvedNickName            NVARCHAR(75),
        @ResolvedFullName            NVARCHAR(150),
        @ExistingFullName            NVARCHAR(150),
        @FullNameFormat              NVARCHAR(100),
        @AppointmentSubjectFormat    NVARCHAR(100),
        @NameFormatIndex             INT,
        @NameFormatPiece             NVARCHAR(150),
        @NameFormatLetter            NCHAR(1),
        @ShouldRecalculateFullName   BIT,
        @ApplicationLockResult       INT,
        @ApplicationLockResource     NVARCHAR(255),
        @RetryAttempt                INT = 0,
        @SqlErrorNumber              INT,
        @SqlErrorMessage             NVARCHAR(4000),
        @Succeeded                   BIT = 0,
        @ResultCoreId                NVARCHAR(64) = @CoreId,
        @ErrorCode                   NVARCHAR(64),
        @ErrorMessage                NVARCHAR(4000),
        @LinkedPatientId             INT,
        @LinkedPatientOldFullName    NVARCHAR(150),
        @Base64DecodeXml             XML = CONVERT(XML, N'');

    DECLARE @AffectedPatients TABLE
    (
        PatientId INT PRIMARY KEY,
        OldFullName NVARCHAR(150)
    );

    /*==============================================================
      1. INPUT VALIDATION AND NORMALIZATION
    ==============================================================*/

    IF @CustomerId IS NULL
       OR @CustomerId = '00000000-0000-0000-0000-000000000000'
       OR @MobilePersonGuid IS NULL
       OR LEN(LTRIM(RTRIM(@MobileId))) <> 36
       OR @Operation IS NULL
       OR @Operation NOT IN (0, 1, 2)
    BEGIN
        SET @ErrorCode = N'INVALID_INPUT';
        SET @ErrorMessage = N'Valid CustomerId/MobileId GUIDs and Operation (0,1,2) are required.';
        GOTO ExitProc;
    END;

    SET @MobilePersonSourceId = CONVERT(NVARCHAR(36), @MobilePersonGuid);
    SET @ApplicationLockResource =
        N'DT360:Person:'
        + CONVERT(NVARCHAR(36), @CustomerId)
        + N':'
        + @MobilePersonSourceId;
    SET @CreatedDate = COALESCE(CONVERT(DATETIME, @CreatedAt), @CoreServerDate);

    IF NULLIF(LTRIM(RTRIM(@CoreId)), N'') IS NOT NULL
       AND (@RequestedCorePersonId IS NULL OR @RequestedCorePersonId <= 0)
    BEGIN
        SET @ErrorCode = N'INVALID_CORE_ID';
        SET @ErrorMessage = N'CoreId must be a positive Core integer when provided.';
        GOTO ExitProc;
    END;

    -- Missing CoreId on UPDATE/DELETE is safe when SourceID identifies the Core row.

    IF (
        @GenderId IS NOT NULL
        AND TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@GenderId)), N'')) IS NULL
    )
    OR (
        @BloodTypeId IS NOT NULL
        AND TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@BloodTypeId)), N'')) IS NULL
    )
    OR (
        @TitleId IS NOT NULL
        AND TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(@TitleId)), N'')) IS NULL
    )
    BEGIN
        SET @ErrorCode = N'INVALID_LOOKUP_ID';
        SET @ErrorMessage = N'GenderId, BloodTypeId and TitleId must be numeric if supplied.';
        GOTO ExitProc;
    END;

    SET @CoreGenderId = TRY_CONVERT(INT, @GenderId);
    SET @CoreBloodTypeId = TRY_CONVERT(INT, @BloodTypeId);
    SET @CoreTitleId = TRY_CONVERT(INT, @TitleId);

    SET @NormalizedCountryCode = CONVERT(
        VARCHAR(50),
        NULLIF(LTRIM(RTRIM(@CountryCode)), N'')
    );

    IF LEFT(COALESCE(@NormalizedCountryCode, ''), 1) = '+'
        SET @NormalizedCountryCode = SUBSTRING(@NormalizedCountryCode, 2, 50);

    IF @Operation = 0
       AND @NormalizedCountryCode IS NULL
    BEGIN
        SELECT TOP (1)
            @NormalizedCountryCode = CONVERT(VARCHAR(50), ParamValue)
        FROM dbo.TB_Parameters
        WHERE ParamCode = N'CountryCode'
          AND PrivalgeAccess = N'DEFAULT';

        SET @NormalizedCountryCode = COALESCE(NULLIF(@NormalizedCountryCode, ''), '0');
    END;

    BEGIN TRY
        IF NULLIF(@ProfilePhoto, N'') IS NOT NULL
        BEGIN
            SET @DecodedProfilePhoto = @Base64DecodeXml.value(
                'xs:base64Binary(sql:variable("@ProfilePhoto"))',
                'VARBINARY(MAX)'
            );
        END;
    END TRY
    BEGIN CATCH
        SET @ErrorCode = N'INVALID_PHOTO';
        SET @ErrorMessage = N'ProfilePhoto is not valid Base64.';
        GOTO ExitProc;
    END CATCH;

    -- Read the default name format used by the desktop; the Iraq flag is license-driven.
    SELECT TOP (1)
        @FullNameFormat = CONVERT(NVARCHAR(100), ParamValue)
    FROM dbo.TB_Parameters
    WHERE ParamCode = N'FullName'
      AND PrivalgeAccess = N'DEFAULT';

    /*==============================================================
      2. TRANSACTION AND RETRY LOOP
    ==============================================================*/

    WHILE @RetryAttempt < 3
    BEGIN
        SET @RetryAttempt += 1;

        SET @CorePersonId = NULL;
        SET @ResolvedFirstName = NULL;
        SET @ResolvedLastName = NULL;
        SET @ResolvedFatherName = NULL;
        SET @ResolvedMotherName = NULL;
        SET @ResolvedNickName = NULL;
        SET @ResolvedFullName = NULL;
        SET @ExistingFullName = NULL;
        SET @ShouldRecalculateFullName = 0;
        SET @AppointmentSubjectFormat = NULL;

        DELETE FROM @AffectedPatients;

        BEGIN TRY
            BEGIN TRANSACTION;

            EXEC @ApplicationLockResult = sys.sp_getapplock
                @Resource = @ApplicationLockResource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @ApplicationLockResult < 0
                THROW 53101, 'Unable to lock Person sync identity; retry later.', 1;

            /*======================================================
              3. RESOLVE PERSON
            ==============================================================*/

            SELECT
                @CorePersonId = Person_ID,
                @ResolvedFirstName = First_Name,
                @ResolvedLastName = Last_Name,
                @ResolvedFatherName = Father_Name,
                @ResolvedMotherName = Mother_Name,
                @ResolvedNickName = Nick_Name,
                @ExistingFullName = Full_Name
            FROM dbo.TB_Person WITH (UPDLOCK, HOLDLOCK)
            WHERE SourceID = @MobilePersonSourceId;

            IF @CorePersonId IS NOT NULL
               AND @RequestedCorePersonId IS NOT NULL
               AND @RequestedCorePersonId <> @CorePersonId
            BEGIN
                THROW 53102, 'Supplied CoreId does not match the mapped Person.', 1;
            END;

            /*======================================================
              4. CREATE
            ==============================================================*/

            IF @Operation = 0
            BEGIN
                -- Existing SourceID mapping: idempotent CREATE (unique index).
                IF @CorePersonId IS NULL
                BEGIN
                    IF @RequestedCorePersonId IS NOT NULL
                        THROW 53105, 'Unmapped CREATE must not claim a numeric CoreId.', 1;

                    IF NULLIF(LTRIM(RTRIM(@FirstName)), N'') IS NULL
                       OR NULLIF(LTRIM(RTRIM(@LastName)), N'') IS NULL
                       OR NULLIF(LTRIM(RTRIM(@PhoneNumber)), N'') IS NULL
                       OR LTRIM(RTRIM(@PhoneNumber)) LIKE N'%[^0-9]%'
                    BEGIN
                        THROW 53106, 'CREATE requires first and last names and a numeric mobile number.', 1;
                    END;

                    SET @ResolvedFirstName = @FirstName;
                    SET @ResolvedLastName = @LastName;
                    SET @ResolvedFatherName = @FatherName;
                    SET @ResolvedMotherName = NULL;
                    SET @ResolvedNickName = NULL;
                    SET @ShouldRecalculateFullName = 1;
                    SET @ExistingFullName = NULL;
                END;
            END

            /*======================================================
              5. UPDATE — prepare name components
            ==============================================================*/

            ELSE IF @Operation = 1
            BEGIN
                IF @CorePersonId IS NULL
                    THROW 53104, 'Person SourceID is not found in Core; retry CREATE first.', 1;

                SET @ShouldRecalculateFullName =
                    CASE
                        WHEN @FirstName IS NOT NULL
                          OR @LastName IS NOT NULL
                          OR @FatherName IS NOT NULL
                        THEN 1
                        ELSE 0
                    END;

                SET @ResolvedFirstName = COALESCE(@FirstName, @ResolvedFirstName);
                SET @ResolvedLastName = COALESCE(@LastName, @ResolvedLastName);
                SET @ResolvedFatherName = COALESCE(@FatherName, @ResolvedFatherName);
            END

            /*======================================================
              6. DELETE
            ==============================================================*/

            ELSE
            BEGIN
                IF @CorePersonId IS NULL
                    THROW 53104, 'Person SourceID is not found in Core; retry CREATE first.', 1;
            END;

            /*======================================================
              7. FULL-NAME CALCULATION
            ==============================================================*/

            IF @ShouldRecalculateFullName = 1
               AND @Operation IN (0, 1)
            BEGIN
                IF @UseIraqFullName = 0
                   AND NULLIF(@FullNameFormat, N'') IS NULL
                BEGIN
                    THROW 53108, 'FullName DEFAULT parameter missing; refusing to save blank Full_Name.', 1;
                END;

                SET @ResolvedFullName = N'';

                IF @UseIraqFullName = 1
                BEGIN
                    SET @ResolvedFullName =
                        LTRIM(RTRIM(COALESCE(@ResolvedFirstName, N''))) + N' '
                        + LTRIM(RTRIM(COALESCE(@ResolvedFatherName, N''))) + N' '
                        + LTRIM(RTRIM(COALESCE(@ResolvedMotherName, N''))) + N' '
                        + LTRIM(RTRIM(COALESCE(@ResolvedLastName, N'')));
                END
                ELSE
                BEGIN
                    SET @NameFormatIndex = 1;

                    WHILE @NameFormatIndex <= LEN(@FullNameFormat)
                    BEGIN
                        SET @NameFormatLetter = SUBSTRING(@FullNameFormat, @NameFormatIndex, 1);

                        SET @NameFormatPiece =
                            CASE @NameFormatLetter
                                WHEN N'F' THEN @ResolvedFirstName
                                WHEN N'L' THEN @ResolvedLastName
                                WHEN N'A' THEN @ResolvedFatherName
                                WHEN N'M' THEN @ResolvedMotherName
                                WHEN N'N' THEN @ResolvedNickName
                                WHEN N'T' THEN N''
                                ELSE N''
                            END;

                        SET @NameFormatPiece = LTRIM(RTRIM(COALESCE(@NameFormatPiece, N'')));

                        IF @NameFormatPiece <> N''
                        BEGIN
                            SET @ResolvedFullName +=
                                CASE
                                    WHEN @ResolvedFullName = N'' THEN N''
                                    ELSE N' '
                                END + @NameFormatPiece;
                        END;

                        SET @NameFormatIndex += 1;
                    END;
                END;
            END;

            /*======================================================
              8. CREATE — allocate ID and insert
            ==============================================================*/

            IF @Operation = 0
               AND @CorePersonId IS NULL
            BEGIN
                SELECT
                    @PersonCounterRecordCount = COUNT(*),
                    @StoredPersonIdCounter = MAX(MaxValue)
                FROM dbo.Tb_MaxValues WITH (UPDLOCK, HOLDLOCK)
                WHERE TableName = N'TB_Person'
                  AND YearValue IS NULL;

                IF @PersonCounterRecordCount <> 1
                   OR @StoredPersonIdCounter IS NULL
                BEGIN
                    THROW 53109, 'TB_Person counter must exist exactly once.', 1;
                END;

                SELECT
                    @MaximumExistingPersonId = COALESCE(MAX(Person_ID), 0)
                FROM dbo.TB_Person WITH (UPDLOCK, HOLDLOCK);

                IF @StoredPersonIdCounter >= 2147483647
                   OR @MaximumExistingPersonId >= 2147483647
                BEGIN
                    THROW 53110, 'Person ID range exhausted.', 1;
                END;

                SET @NextCorePersonId =
                    (
                        CASE
                            WHEN @StoredPersonIdCounter > @MaximumExistingPersonId THEN @StoredPersonIdCounter
                            ELSE @MaximumExistingPersonId
                        END
                    ) + 1;

                INSERT dbo.TB_Person
                (
                    Person_ID,
                    First_Name,
                    Father_Name,
                    Last_Name,
                    Full_Name,
                    Gender,
                    Marital_Status,
                    BloodType,
                    Title,
                    Birth_Date,
                    Street,
                    Zip,
                    Mobile,
                    E_mail,
                    Photo,
                    Active,
                    Do_Not_Call,
                    Do_Not_Mail,
                    Do_Not_E_mail,
                    Date_Created,
                    User_Created,
                    SourceID
                )
                VALUES
                (
                    @NextCorePersonId,
                    @ResolvedFirstName,
                    @ResolvedFatherName,
                    @ResolvedLastName,
                    @ResolvedFullName,
                    COALESCE(@CoreGenderId, 3),
                    4,
                    COALESCE(@CoreBloodTypeId, 1),
                    COALESCE(@CoreTitleId, 4),
                    COALESCE(CONVERT(DATETIME, @BirthDate), DATEADD(YEAR, -20, @CoreServerDate)),
                    @Address,
                    @NormalizedCountryCode,
                    @PhoneNumber,
                    @EmailAddress,
                    @DecodedProfilePhoto,
                    COALESCE(@IsActive, CONVERT(BIT, 1)),
                    0,
                    0,
                    0,
                    @CreatedDate,
                    -1,
                    @MobilePersonSourceId
                );

                UPDATE dbo.Tb_MaxValues
                SET MaxValue =
                    CASE
                        WHEN MaxValue < @NextCorePersonId THEN @NextCorePersonId
                        ELSE MaxValue
                    END
                WHERE TableName = N'TB_Person'
                  AND YearValue IS NULL;

                IF @@ROWCOUNT <> 1
                    THROW 53111, 'Unable to advance Person counter.', 1;

                SET @CorePersonId = @NextCorePersonId;
            END

            /*======================================================
              9. UPDATE — persist Person and linked Patients
            ==============================================================*/

            ELSE IF @Operation = 1
            BEGIN
                UPDATE dbo.TB_Person
                SET
                    First_Name = COALESCE(@FirstName, First_Name),
                    Father_Name = COALESCE(@FatherName, Father_Name),
                    Last_Name = COALESCE(@LastName, Last_Name),
                    Full_Name = CASE
                                    WHEN @ShouldRecalculateFullName = 1 THEN @ResolvedFullName
                                    ELSE Full_Name
                                END,
                    Gender = COALESCE(@CoreGenderId, Gender),
                    BloodType = COALESCE(@CoreBloodTypeId, BloodType),
                    Title = COALESCE(@CoreTitleId, Title),
                    Birth_Date = COALESCE(CONVERT(DATETIME, @BirthDate), Birth_Date),
                    Street = COALESCE(@Address, Street),
                    Zip = COALESCE(@NormalizedCountryCode, Zip),
                    Mobile = COALESCE(@PhoneNumber, Mobile),
                    E_mail = COALESCE(@EmailAddress, E_mail),
                    Photo = COALESCE(@DecodedProfilePhoto, Photo),
                    Active = COALESCE(@IsActive, Active),
                    User_Modified = -1,
                    Date_Modified = @CoreServerDate
                WHERE Person_ID = @CorePersonId;

                IF @@ROWCOUNT <> 1
                    THROW 53112, 'Person UPDATE affected no row.', 1;

                -- A Person-only mobile UPDATE must also update linked Patients and subjects.
                IF @ShouldRecalculateFullName = 1
                   AND ISNULL(@ExistingFullName, N'') <> ISNULL(@ResolvedFullName, N'')
                BEGIN
                    INSERT @AffectedPatients
                    (
                        PatientId,
                        OldFullName
                    )
                    SELECT
                        Patient_ID,
                        Full_Name
                    FROM dbo.TB_Patient WITH (UPDLOCK, HOLDLOCK)
                    WHERE Person_ID = @CorePersonId;

                    UPDATE dbo.TB_Patient
                    SET
                        Full_Name = @ResolvedFullName,
                        User_Modified = -1,
                        Date_Modified = @CoreServerDate
                    WHERE Person_ID = @CorePersonId;

                    SELECT TOP (1)
                        @AppointmentSubjectFormat = CONVERT(NVARCHAR(100), ParamValue)
                    FROM dbo.TB_Parameters
                    WHERE ParamCode = N'AppSubject'
                      AND PrivalgeAccess = N'DEFAULT';

                    IF CHARINDEX(N'L', COALESCE(@AppointmentSubjectFormat, N'')) > 0
                       AND NULLIF(@ResolvedFullName, N'') IS NOT NULL
                    BEGIN
                        WHILE EXISTS (SELECT 1 FROM @AffectedPatients)
                        BEGIN
                            SELECT TOP (1)
                                @LinkedPatientId = PatientId,
                                @LinkedPatientOldFullName = OldFullName
                            FROM @AffectedPatients
                            ORDER BY PatientId;

                            IF NULLIF(@LinkedPatientOldFullName, N'') IS NOT NULL
                               AND @LinkedPatientOldFullName <> @ResolvedFullName
                            BEGIN
                                EXEC dbo.sp_UpdateSubject
                                    @LinkedPatientOldFullName,
                                    @ResolvedFullName,
                                    @LinkedPatientId;
                            END;

                            DELETE FROM @AffectedPatients
                            WHERE PatientId = @LinkedPatientId;
                        END;
                    END;
                END;
            END

            /*======================================================
              10. DELETE — soft deactivate Person and linked Patients
            ==============================================================*/

            ELSE IF @Operation = 2
            BEGIN
                -- Desktop patient-form Delete clears BOTH Active flags.
                -- All patients of this Person are soft deactivated so no active
                -- Patient has an inactive Person.
                UPDATE dbo.TB_Patient
                SET
                    Active = 0,
                    User_Modified = -1,
                    Date_Modified = @CoreServerDate
                WHERE Person_ID = @CorePersonId
                  AND (Active IS NULL OR Active <> 0);

                UPDATE dbo.TB_Person
                SET
                    Active = 0,
                    User_Modified = -1,
                    Date_Modified = @CoreServerDate
                WHERE Person_ID = @CorePersonId;

                IF @@ROWCOUNT <> 1
                    THROW 53113, 'Person DELETE affected no row.', 1;
            END;

            COMMIT TRANSACTION;

            SET @Succeeded = 1;
            SET @ResultCoreId = CONVERT(NVARCHAR(64), @CorePersonId);
            GOTO ExitProc;
        END TRY
        BEGIN CATCH
            SET @SqlErrorNumber = ERROR_NUMBER();
            SET @SqlErrorMessage = ERROR_MESSAGE();

            IF XACT_STATE() <> 0
                ROLLBACK TRANSACTION;

            -- Concurrent sync CREATE is serialized on the GUID.
            -- SQL uniqueness is the final guard; retry transient PK collisions
            -- from legacy Desktop.
            IF @Operation = 0
               AND @SqlErrorNumber IN (2601, 2627, 1205)
               AND @RetryAttempt < 3
            BEGIN
                CONTINUE;
            END;

            SET @ErrorCode =
                CASE
                    WHEN @SqlErrorNumber IN (53101, 1222)
                        THEN N'RETRYABLE_LOCK'
                    WHEN @SqlErrorNumber = 1205
                        THEN N'DEADLOCK'
                    WHEN @SqlErrorNumber IN (2601, 2627)
                        THEN N'DUPLICATE_KEY'
                    WHEN @SqlErrorNumber = 53104
                        THEN N'MAPPING_NOT_FOUND'
                    WHEN @SqlErrorNumber = 53102
                        THEN N'CORE_ID_MISMATCH'
                    WHEN @SqlErrorNumber BETWEEN 53103 AND 53113
                        THEN N'VALIDATION_FAILED'
                    ELSE N'APPLY_FAILED'
                END;

            SET @ErrorMessage = LEFT(@SqlErrorMessage, 4000);
            SET @ResultCoreId = COALESCE(CONVERT(NVARCHAR(64), @CorePersonId), @CoreId);
            GOTO ExitProc;
        END CATCH;
    END;

    SET @ErrorCode = N'APPLY_FAILED';
    SET @ErrorMessage = N'Person sync retry attempts exhausted.';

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
