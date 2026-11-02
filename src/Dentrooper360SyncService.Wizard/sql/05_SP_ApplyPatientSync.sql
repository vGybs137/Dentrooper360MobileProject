SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID(N'[dbo].[SP_ApplyPatientSync]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ApplyPatientSync] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_ApplyPatientSync]
    @Rows [dbo].[PatientSyncRow] READONLY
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
        PersonId bigint NULL,
        PersonIdText nvarchar(64) NULL,
        CurrencyId nvarchar(64) NULL,
        IsVip bit NULL,
        FileDate date NULL,
        ReferralSource nvarchar(256) NULL,
        Balance int NULL
    );

    DECLARE @Inserted TABLE
    (
        PatientId bigint NOT NULL,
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
        PersonId,
        PersonIdText,
        CurrencyId,
        IsVip,
        FileDate,
        ReferralSource,
        Balance
    )
    SELECT
        rows.MobileId,
        NULLIF(rows.CoreId, N''),
        rows.Operation,
        COALESCE(byCore.[Person_ID], byMobile.[Person_ID]),
        NULLIF(rows.PersonId, N''),
        rows.CurrencyId,
        rows.IsVip,
        rows.FileDate,
        rows.ReferralSource,
        rows.Balance
    FROM @Rows AS rows
    LEFT JOIN [dbo].[TB_Person] AS byCore
        ON CONVERT(nvarchar(64), byCore.[Person_ID]) = rows.PersonId
    LEFT JOIN [dbo].[TB_Person] AS byMobile
        ON byMobile.[Mobile_ID] = rows.PersonId;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO [dbo].[TB_Patient]
        (
            [Mobile_ID],
            [Person_ID],
            [Currency],
            [VIP],
            [File_Date],
            [Referral],
            [Balance],
            [Active],
            [Date_Created]
        )
        OUTPUT
            inserted.[Patient_ID],
            inserted.[Mobile_ID]
        INTO @Inserted (PatientId, MobileId)
        SELECT
            rows.MobileId,
            rows.PersonId,
            rows.CurrencyId,
            COALESCE(rows.IsVip, CONVERT(bit, 0)),
            rows.FileDate,
            rows.ReferralSource,
            COALESCE(rows.Balance, 0),
            CONVERT(bit, 1),
            @ServerDate
        FROM @Resolved AS rows
        WHERE rows.Operation = 0
            AND rows.PersonId IS NOT NULL
            AND NOT EXISTS
            (
                SELECT 1
                FROM [dbo].[TB_Patient] AS patient
                WHERE patient.[Mobile_ID] = rows.MobileId
            );

        UPDATE patient
        SET
            [Person_ID] = COALESCE(rows.PersonId, patient.[Person_ID]),
            [Currency] = COALESCE(rows.CurrencyId, patient.[Currency]),
            [VIP] = COALESCE(rows.IsVip, patient.[VIP]),
            [File_Date] = COALESCE(rows.FileDate, patient.[File_Date]),
            [Referral] = COALESCE(rows.ReferralSource, patient.[Referral]),
            [Balance] = COALESCE(rows.Balance, patient.[Balance]),
            [Active] = CONVERT(bit, 1),
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Patient] AS patient
        INNER JOIN @Resolved AS rows
            ON CONVERT(nvarchar(64), patient.[Patient_ID]) = rows.CoreId
        WHERE rows.Operation = 1
            AND rows.CoreId IS NOT NULL
            AND (rows.PersonIdText IS NULL OR rows.PersonId IS NOT NULL);

        UPDATE patient
        SET
            [Active] = 0,
            [Date_Modified] = @ServerDate
        FROM [dbo].[TB_Patient] AS patient
        INNER JOIN @Resolved AS rows
            ON CONVERT(nvarchar(64), patient.[Patient_ID]) = rows.CoreId
        WHERE rows.Operation = 2
            AND rows.CoreId IS NOT NULL;

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            inserted.MobileId,
            CONVERT(nvarchar(64), inserted.PatientId),
            CONVERT(tinyint, 0),
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Inserted AS inserted;

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            CONVERT(nvarchar(64), match.Patient_ID),
            rows.Operation,
            CONVERT(bit, 1),
            NULL,
            NULL
        FROM @Resolved AS rows
        CROSS APPLY
        (
            SELECT TOP (1) patient.Patient_ID
            FROM [dbo].[TB_Patient] AS patient
            WHERE patient.[Mobile_ID] = rows.MobileId
            ORDER BY patient.Patient_ID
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
            CASE
                WHEN rows.PersonIdText IS NULL THEN N'APPLY_FAILED'
                ELSE N'PERSON_NOT_FOUND'
            END,
            CASE
                WHEN rows.PersonIdText IS NULL THEN N'Patient is missing person_id.'
                ELSE N'Patient person was not found.'
            END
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
          AND (rows.PersonIdText IS NULL OR rows.PersonId IS NOT NULL)
          AND EXISTS
          (
              SELECT 1
              FROM [dbo].[TB_Patient] AS patient
              WHERE CONVERT(nvarchar(64), patient.[Patient_ID]) = rows.CoreId
          );

        INSERT INTO @Results (MobileId, CoreId, Operation, Succeeded, ErrorCode, ErrorMessage)
        SELECT
            rows.MobileId,
            rows.CoreId,
            rows.Operation,
            CONVERT(bit, 0),
            CASE
                WHEN rows.PersonIdText IS NOT NULL AND rows.PersonId IS NULL THEN N'PERSON_NOT_FOUND'
                ELSE N'NOT_FOUND'
            END,
            CASE
                WHEN rows.PersonIdText IS NOT NULL AND rows.PersonId IS NULL THEN N'Patient person was not found.'
                ELSE N'Patient was not found.'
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
            SET @ErrorMessage = N'Patient sync failed.';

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
