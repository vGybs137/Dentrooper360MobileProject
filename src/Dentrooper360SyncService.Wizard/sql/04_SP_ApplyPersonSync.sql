SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID(N'[dbo].[SP_ApplyPersonSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyPersonSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyPersonSync]
    @Rows [dbo].[PersonSyncRow] READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ServerDate datetime = DATEADD(DAY, 0, DATEDIFF(DAY, 0, GETDATE()));

    DECLARE @Inserted TABLE
    (
        PersonId bigint NOT NULL,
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

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO [dbo].[TB_Person]
        (
            [Mobile_ID],
            [First_Name],
            [Father_Name],
            [Last_Name],
            [Gender],
            [Title],
            [BloodType],
            [Birth_Date],
            [Zip],
            [Mobile],
            [E_mail],
            [Street],
            [Photo],
            [Active],
            [Date_Created]
        )
        OUTPUT
            inserted.[Person_ID],
            inserted.[Mobile_ID]
        INTO @Inserted (PersonId, MobileId)
        SELECT
            rows.MobileId,
            rows.FirstName,
            rows.FatherName,
            rows.LastName,
            rows.GenderId,
            rows.TitleId,
            rows.BloodTypeId,
            rows.BirthDate,
            rows.CountryCode,
            rows.PhoneNumber,
            rows.EmailAddress,
            rows.Address,
            rows.ProfilePhoto,
            COALESCE(rows.IsActive, CONVERT(bit, 1)),
            @ServerDate
        FROM @Rows AS rows
        WHERE rows.Operation = 0
            AND NOT EXISTS
            (
                SELECT 1
                FROM [dbo].[TB_Person] AS person
                WHERE person.[Mobile_ID] = rows.MobileId
            );

        UPDATE person
        SET
            [First_Name] = COALESCE(rows.FirstName, person.[First_Name]),
            [Father_Name] = COALESCE(rows.FatherName, person.[Father_Name]),
            [Last_Name] = COALESCE(rows.LastName, person.[Last_Name]),
            [Gender] = COALESCE(rows.GenderId, person.[Gender]),
            [Title] = COALESCE(rows.TitleId, person.[Title]),
            [BloodType] = COALESCE(rows.BloodTypeId, person.[BloodType]),
            [Birth_Date] = COALESCE(rows.BirthDate, person.[Birth_Date]),
            [Zip] = COALESCE(rows.CountryCode, person.[Zip]),
            [Mobile] = COALESCE(rows.PhoneNumber, person.[Mobile]),
            [E_mail] = COALESCE(rows.EmailAddress, person.[E_mail]),
            [Street] = COALESCE(rows.Address, person.[Street]),
            [Photo] = COALESCE(rows.ProfilePhoto, person.[Photo]),
            [Active] = COALESCE(rows.IsActive, person.[Active]),
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Person] AS person
        INNER JOIN @Rows AS rows
            ON CONVERT(nvarchar(64), person.[Person_ID]) = rows.CoreId
        WHERE rows.Operation = 1
            AND rows.CoreId IS NOT NULL;

        UPDATE person
        SET
            [Active] = 0,
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Person] AS person
        INNER JOIN @Rows AS rows
            ON CONVERT(nvarchar(64), person.[Person_ID]) = rows.CoreId
        WHERE rows.Operation = 2
            AND rows.CoreId IS NOT NULL;

        -- Insert results for created records
        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            inserted.MobileId,
            CONVERT(nvarchar(64), inserted.PersonId),
            CONVERT(tinyint, 0),
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Inserted AS inserted;

        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            rows.MobileId,
            CONVERT(nvarchar(64), match.Person_ID),
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Rows AS rows
        CROSS APPLY
        (
            SELECT TOP (1) person.Person_ID
            FROM [dbo].[TB_Person] AS person
            WHERE person.[Mobile_ID] = rows.MobileId
            ORDER BY person.Person_ID
        ) AS match
        WHERE rows.Operation = 0
            AND NOT EXISTS
            (
                SELECT 1
                FROM @Inserted AS inserted
                WHERE inserted.MobileId = rows.MobileId
            );

        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            N'APPLY_FAILED',
            N'Person was not created.'
        FROM @Rows AS rows
        WHERE rows.Operation = 0
            AND NOT EXISTS
            (
                SELECT 1
                FROM @Results AS results
                WHERE results.MobileId = rows.MobileId
                    AND results.Operation = 0
            );

        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Rows AS rows
        WHERE rows.Operation = 1
          AND rows.CoreId IS NOT NULL
          AND EXISTS
          (
              SELECT 1
              FROM [dbo].[TB_Person] AS person
              WHERE CONVERT(nvarchar(64), person.[Person_ID]) = rows.CoreId
          );

        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            N'NOT_FOUND',
            N'Person was not found.'
        FROM @Rows AS rows
        WHERE rows.Operation = 1
          AND
          (
              rows.CoreId IS NULL
              OR NOT EXISTS
              (
                  SELECT 1
                  FROM [dbo].[TB_Person] AS person
                  WHERE CONVERT(nvarchar(64), person.[Person_ID]) = rows.CoreId
              )
          );

        INSERT INTO @Results
        (
            MobileId,
            CoreId,
            Operation,
            Succeeded,
            ErrorCode,
            ErrorMessage
        )
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Rows AS rows
        WHERE rows.Operation = 2;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        DECLARE @ErrorMessage nvarchar(4000) = LEFT(ERROR_MESSAGE(), 4000);

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF @ErrorMessage IS NULL OR @ErrorMessage = N''
            SET @ErrorMessage = N'Person sync failed.';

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
