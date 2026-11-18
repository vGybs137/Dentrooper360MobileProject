/*
    Dentrooper360 — page providers from Core for initial tenant load.
    Same joins/readiness and hydrate projection as SP_ClaimPushProviders
    (non-delete rows). password is always NULL; person_id is person.SourceID.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncProviders]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncProviders] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncProviders
    @Offset INT,
    @Limit  INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Offset IS NULL OR @Offset < 0 OR @Limit IS NULL OR @Limit <= 0
        THROW 55220, 'Offset (>= 0) and a positive Limit are required.', 1;

    SELECT
        CONVERT(NVARCHAR(150), provider.Provider_ID) AS core_id,
        NULLIF(LTRIM(RTRIM(person.SourceID)), N'') AS person_id,
        LEFT(NULLIF(LTRIM(RTRIM(account.Loginname)), N''), 15) AS username,
        CAST(NULL AS NVARCHAR(150)) AS password,
        provider.ColorInSchedule AS color,
        NULLIF(LTRIM(RTRIM(account.ROL_ID)), N'') AS role_id,
        SYSUTCDATETIME() AS created_at,
        CAST(NULL AS DATETIMEOFFSET(7)) AS updated_at
    FROM dbo.TB_Provider AS provider
    INNER JOIN dbo.TB_Person AS person
        ON person.Person_ID = provider.Person_ID
    OUTER APPLY
    (
        SELECT TOP (1)
            operateur.Loginname,
            operateur.ROL_ID
        FROM dbo.TB_Operateur AS operateur
        WHERE operateur.IsProvider = provider.Provider_ID
          AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
          AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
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
      )
    ORDER BY CONVERT(NVARCHAR(150), provider.Provider_ID)
    OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
