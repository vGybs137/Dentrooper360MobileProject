/*
    Dentrooper360 — claim pending person push rows and hydrate API payloads.
    Allocates SourceID (mobile_id) when missing on CREATE/UPDATE rows.
    profile_photo_specified is always 1. A null profile_photo is an explicit clear.
    First sync omits that flag so a missing photo does not clear a stored one.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushPersons]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushPersons] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushPersons
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL
       OR @BatchId = '00000000-0000-0000-0000-000000000000'
       OR @Limit IS NULL
       OR @Limit <= 0
    BEGIN
        THROW 55102, 'BatchId and a positive Limit are required.', 1;
    END;

    DECLARE @Claimed TABLE
    (
        OutboxId BIGINT PRIMARY KEY,
        Operation TINYINT NOT NULL,
        CoreId NVARCHAR(150) NOT NULL,
        MobileId NVARCHAR(64) NULL
    );

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit)
            o.OutboxId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'persons'
          AND o.Status IN (0, 1)
        ORDER BY o.OutboxId
    )
    UPDATE o
    SET
        Status = 1,
        BatchId = @BatchId,
        ClaimedAt = SYSUTCDATETIME(),
        CompletedAt = NULL,
        ErrorMessage = NULL
    OUTPUT
        inserted.OutboxId,
        inserted.Operation,
        inserted.CoreId,
        inserted.MobileId
    INTO @Claimed (OutboxId, Operation, CoreId, MobileId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    -- Allocate mobile GUIDs for Core-originated persons missing SourceID.
    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = 1;

    UPDATE p
    SET SourceID = CONVERT(NVARCHAR(36), NEWID())
    FROM dbo.TB_Person AS p
    INNER JOIN @Claimed AS c
        ON c.CoreId = CONVERT(NVARCHAR(150), p.Person_ID)
    WHERE c.Operation IN (0, 1)
      AND NULLIF(LTRIM(RTRIM(p.SourceID)), N'') IS NULL;

    UPDATE c
    SET MobileId = NULLIF(LTRIM(RTRIM(p.SourceID)), N'')
    FROM @Claimed AS c
    INNER JOIN dbo.TB_Person AS p
        ON c.CoreId = CONVERT(NVARCHAR(150), p.Person_ID);

    UPDATE o
    SET MobileId = c.MobileId
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN @Claimed AS c ON c.OutboxId = o.OutboxId
    WHERE c.MobileId IS NOT NULL;

    EXEC sys.sp_set_session_context @key = N'sync.suppress_outbox', @value = NULL;

    COMMIT TRANSACTION;

    SELECT
        c.OutboxId,
        c.Operation,
        c.MobileId AS mobile_id,
        c.CoreId AS core_id,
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
        CAST(1 AS bit) AS profile_photo_specified,
        TODATETIMEOFFSET(p.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS created_at,
        TODATETIMEOFFSET(p.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE
            WHEN c.Operation = 2 THEN SYSUTCDATETIME()
            ELSE NULL
        END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Person AS p
        ON c.CoreId = CONVERT(NVARCHAR(150), p.Person_ID)
    ORDER BY c.OutboxId;
END;
GO
