/*
    Dentrooper360 — page patients from Core for initial tenant load.
    Allocates SourceID (mobile_id) when missing; same hydrate projection as
    SP_ClaimPushPatients (non-delete rows), without outbox columns.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPatients]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPatients] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPatients
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55222, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55222, 'AfterKey must be the previous core_id.', 1;

    DECLARE @Page TABLE (Patient_ID INT NOT NULL PRIMARY KEY);

    BEGIN TRANSACTION;

    INSERT INTO @Page (Patient_ID)
    SELECT p.Patient_ID
    FROM dbo.TB_Patient AS p
    WHERE @AfterId IS NULL OR p.Patient_ID > @AfterId
    ORDER BY p.Patient_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    UPDATE p
    SET SourceID = CONVERT(NVARCHAR(36), NEWID())
    FROM dbo.TB_Patient AS p
    INNER JOIN @Page AS x ON x.Patient_ID = p.Patient_ID
    WHERE NULLIF(LTRIM(RTRIM(p.SourceID)), N'') IS NULL;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    COMMIT TRANSACTION;

    SELECT
        NULLIF(LTRIM(RTRIM(p.SourceID)), N'') AS mobile_id,
        CONVERT(NVARCHAR(150), p.Patient_ID) AS core_id,
        NULLIF(LTRIM(RTRIM(person.SourceID)), N'') AS person_id,
        CONVERT(NVARCHAR(64), p.Patient_Currency) AS currency_id,
        CONVERT(BIT, ISNULL(p.IsVIP, 0)) AS is_vip,
        TODATETIMEOFFSET(p.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS file_date,
        CAST(NULL AS NVARCHAR(250)) AS referral_source,
        CAST(NULL AS DECIMAL(18, 2)) AS balance,
        TODATETIMEOFFSET(p.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS created_at,
        TODATETIMEOFFSET(p.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM @Page AS x
    INNER JOIN dbo.TB_Patient AS p ON p.Patient_ID = x.Patient_ID
    LEFT JOIN dbo.TB_Person AS person ON person.Person_ID = p.Person_ID
    ORDER BY p.Patient_ID;
END;
GO
