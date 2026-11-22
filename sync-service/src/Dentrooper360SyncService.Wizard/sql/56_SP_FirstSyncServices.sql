/*
    Dentrooper360 — page services from Core for initial tenant load.
    Same readiness and hydrate projection as SP_ClaimPushServices (non-delete rows).
    Limited to providers that are also operateurs, matching SP_FirstSyncProviders.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncServices]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncServices] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncServices
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55224, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55224, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), src.Detai_ID) AS core_id,
        CONVERT(NVARCHAR(64), src.Provider_ID) AS provider_id,
        NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') AS patient_id,
        CONVERT(NVARCHAR(64), src.Status) AS status_id,
        LEFT(NULLIF(LTRIM(RTRIM(src.Procedure_Code)), N''), 50) AS code,
        LEFT(COALESCE(NULLIF(LTRIM(RTRIM(src.Description)), N''), NULLIF(LTRIM(RTRIM(src.Procedure_Code)), N'')), 255) AS name_en,
        LEFT(NULLIF(LTRIM(RTRIM(src.Description_Ar)), N''), 255) AS name_ar,
        LEFT(NULLIF(LTRIM(RTRIM(src.Description_Fr)), N''), 255) AS name_fr,
        TODATETIMEOFFSET(src.Datetreatment, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS [date],
        LEFT(NULLIF(LTRIM(RTRIM(src.Note)), N''), 4000) AS note,
        CAST(src.Fee AS DECIMAL(18, 2)) AS fee,
        src.ColorTreatment AS color,
        TODATETIMEOFFSET(src.PostToAccDate, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS posted_date,
        CONVERT(BIT, ISNULL(src.PostToAcc, 0)) AS is_posted,
        COALESCE(TODATETIMEOFFSET(src.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(src.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at
    FROM dbo.TB_Treatment_Detail AS src
    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.Patient_ID
    WHERE src.Provider_ID IS NOT NULL
      AND src.Status IS NOT NULL
      AND EXISTS
      (
          SELECT 1
          FROM dbo.RT_Status AS serviceStatus
          WHERE serviceStatus.Code = src.Status
            AND NULLIF(LTRIM(RTRIM(serviceStatus.Name_En)), N'') IS NOT NULL
      )
      AND src.Fee IS NOT NULL
      AND src.Datetreatment IS NOT NULL
      AND NULLIF(LTRIM(RTRIM(patient.SourceID)), N'') IS NOT NULL
      AND COALESCE(NULLIF(LTRIM(RTRIM(src.Description)), N''), NULLIF(LTRIM(RTRIM(src.Procedure_Code)), N'')) IS NOT NULL
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TB_Provider AS provider
          INNER JOIN dbo.TB_Person AS person
              ON person.Person_ID = provider.Person_ID
          WHERE provider.Provider_ID = src.Provider_ID
            AND NULLIF(LTRIM(RTRIM(person.SourceID)), N'') IS NOT NULL
            AND EXISTS
            (
                SELECT 1
                FROM dbo.TB_Operateur AS operateur
                WHERE operateur.IsProvider = provider.Provider_ID
                  AND NULLIF(LTRIM(RTRIM(operateur.Loginname)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(operateur.ROL_ID)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(operateur.Password)), N'') IS NOT NULL
            )
      )
    AND (@AfterId IS NULL OR src.Detai_ID > @AfterId)
    ORDER BY src.Detai_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
