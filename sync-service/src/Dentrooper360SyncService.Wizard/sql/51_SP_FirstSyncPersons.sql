/*
    Dentrooper360 — page persons from Core for initial tenant load.
    Allocates SourceID (mobile_id) when missing; same hydrate projection as
    SP_ClaimPushPersons (non-delete rows), without outbox columns.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPersons]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPersons] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPersons
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55219, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55219, 'AfterKey must be the previous core_id.', 1;

    DECLARE @Page TABLE (Person_ID INT NOT NULL PRIMARY KEY);

    BEGIN TRANSACTION;

    INSERT INTO @Page (Person_ID)
    SELECT p.Person_ID
    FROM dbo.TB_Person AS p
    WHERE @AfterId IS NULL OR p.Person_ID > @AfterId
    ORDER BY p.Person_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    UPDATE p
    SET SourceID = CONVERT(NVARCHAR(36), NEWID())
    FROM dbo.TB_Person AS p
    INNER JOIN @Page AS x ON x.Person_ID = p.Person_ID
    WHERE NULLIF(LTRIM(RTRIM(p.SourceID)), N'') IS NULL;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    COMMIT TRANSACTION;

    SELECT
        NULLIF(LTRIM(RTRIM(p.SourceID)), N'') AS mobile_id,
        CONVERT(NVARCHAR(150), p.Person_ID) AS core_id,
        CONVERT(NVARCHAR(64), p.Gender) AS gender_id,
        CONVERT(NVARCHAR(64), p.BloodType) AS blood_type_id,
        CONVERT(NVARCHAR(64), p.Title) AS title_id,
        p.First_Name AS first_name,
        p.Father_Name AS father_name,
        p.Last_Name AS last_name,
        CONVERT(DATE, p.Birth_Date) AS birth_date,
        p.Street AS address,
        CONVERT(NVARCHAR(50), p.Zip) AS country_code,
        p.Mobile AS phone_number,
        p.E_mail AS email_address,
        CONVERT(BIT, ISNULL(p.Active, 1)) AS is_active,
        CASE
            WHEN p.Photo IS NULL THEN CAST(NULL AS NVARCHAR(MAX))
            ELSE
            (
                SELECT CAST(N'' AS XML).value(
                    'xs:base64Binary(sql:column("photo.Bin"))',
                    'NVARCHAR(MAX)')
                FROM (SELECT p.Photo AS Bin) AS photo
            )
        END AS profile_photo,
        TODATETIMEOFFSET(p.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS created_at,
        TODATETIMEOFFSET(p.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM @Page AS x
    INNER JOIN dbo.TB_Person AS p ON p.Person_ID = x.Person_ID
    ORDER BY p.Person_ID;
END;
GO
