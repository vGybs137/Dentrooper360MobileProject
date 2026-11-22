/*
    Dentrooper360 — page providers from Core for initial tenant load.
    Only a TB_Provider that is also a TB_Operateur (IsProvider = Provider_ID)
    with a login, a role, and a desktop password.
    password is TB_Operateur.Password (salted MD5, Base64), not a SHA-256 hex.
    role_id is reception, admit, admin, or provider; any other Core ROL_ID
    is sent as provider. person_id is person.SourceID.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncProviders]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncProviders] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncProviders
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55220, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55220, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), provider.Provider_ID) AS core_id,
        NULLIF(LTRIM(RTRIM(person.SourceID)), N'') AS person_id,
        LEFT(NULLIF(LTRIM(RTRIM(account.Loginname)), N''), 15) AS username,
        NULLIF(LTRIM(RTRIM(account.Password)), N'') AS password,
        provider.ColorInSchedule AS color,
        CASE
            WHEN LOWER(LTRIM(RTRIM(account.ROL_ID))) IN (N'reception', N'admit', N'admin', N'provider')
                THEN LOWER(LTRIM(RTRIM(account.ROL_ID)))
            ELSE N'provider'
        END AS role_id,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at
    FROM dbo.TB_Provider AS provider
    INNER JOIN dbo.TB_Person AS person
        ON person.Person_ID = provider.Person_ID
    OUTER APPLY
    (
        SELECT TOP (1)
            operateur.Loginname,
            operateur.ROL_ID,
            operateur.Password
        FROM dbo.TB_Operateur AS operateur
        WHERE operateur.IsProvider = provider.Provider_ID
          AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
          AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
          AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
        ORDER BY CASE WHEN ISNULL(operateur.Active, 1) = 1 THEN 0 ELSE 1 END, operateur.CodeOperateur
    ) AS account
    WHERE NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TB_Operateur AS operateur
          WHERE operateur.IsProvider = provider.Provider_ID
            AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
            AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
            AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
      )
    AND (@AfterId IS NULL OR provider.Provider_ID > @AfterId)
    ORDER BY provider.Provider_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
