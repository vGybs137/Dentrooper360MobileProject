/*
    Dentrooper360 — claim pending provider push rows.
    person_id is the linked person's SourceID.
    username, password, and role_id come from the operator whose IsProvider equals Provider_ID.
    password is TB_Operateur.Password stored unchanged: a desktop salted-MD5 hash,
    a salted Core hash, or an unsalted SHA-256 hex digest.
    role_id is reception, admit, admin, or provider; any other Core ROL_ID
    is sent as provider. A create or update waits until that operateur also
    has a login, a role, and a password.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushProviders]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushProviders] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushProviders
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
        THROW 55103, 'BatchId and a positive Limit are required.', 1;
    END;

    DECLARE @Claimed TABLE
    (
        OutboxId BIGINT PRIMARY KEY,
        Operation TINYINT NOT NULL,
        CoreId NVARCHAR(150) NOT NULL
    );

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit)
            o.OutboxId,
            o.Operation,
            o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'providers'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Provider AS provider
                    INNER JOIN dbo.TB_Person AS person
                        ON person.Person_ID = provider.Person_ID
                    WHERE CONVERT(NVARCHAR(150), provider.Provider_ID) = o.CoreId
                      AND NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
                      AND EXISTS
                      (
                          SELECT 1
                          FROM dbo.TB_Operateur AS operateur
                          WHERE operateur.IsProvider = provider.Provider_ID
                            AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
                            AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
                            AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
                      )
                )
          )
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
        inserted.CoreId
    INTO @Claimed (OutboxId, Operation, CoreId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    COMMIT TRANSACTION;

    SELECT
        c.OutboxId,
        c.Operation,
        c.CoreId AS core_id,
        CASE WHEN c.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(person.SourceID)), N'') END AS person_id,
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE LEFT(NULLIF(LTRIM(RTRIM(account.Loginname)), N''), 15)
        END AS username,
        CASE
            WHEN c.Operation = 2 THEN NULL
            ELSE NULLIF(LTRIM(RTRIM(account.Password)), N'')
        END AS password,
        CASE WHEN c.Operation = 2 THEN NULL ELSE provider.ColorInSchedule END AS color,
        CASE
            WHEN c.Operation = 2 THEN NULL
            WHEN LOWER(LTRIM(RTRIM(account.ROL_ID))) IN (N'reception', N'admit', N'admin', N'provider')
                THEN LOWER(LTRIM(RTRIM(account.ROL_ID)))
            ELSE N'provider'
        END AS role_id,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at,
        CASE WHEN c.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM @Claimed AS c
    LEFT JOIN dbo.TB_Provider AS provider
        ON CONVERT(NVARCHAR(150), provider.Provider_ID) = c.CoreId
    LEFT JOIN dbo.TB_Person AS person
        ON person.Person_ID = provider.Person_ID
    OUTER APPLY
    (
        SELECT TOP (1)
            operateur.Loginname,
            operateur.Password,
            operateur.ROL_ID
        FROM dbo.TB_Operateur AS operateur
        WHERE operateur.IsProvider = provider.Provider_ID
          AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
          AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
          AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
        ORDER BY CASE WHEN ISNULL(operateur.Active, 1) = 1 THEN 0 ELSE 1 END, operateur.CodeOperateur
    ) AS account
    ORDER BY c.OutboxId;
END;
GO
