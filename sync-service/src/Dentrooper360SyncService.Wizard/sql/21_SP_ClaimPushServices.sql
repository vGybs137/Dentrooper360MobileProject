/*
    Dentrooper360 — claim pending service push rows.
    A create or update stays pending until the required parent values exist.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ClaimPushServices]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ClaimPushServices] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ClaimPushServices
    @BatchId UNIQUEIDENTIFIER,
    @Limit   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @BatchId IS NULL OR @BatchId = '00000000-0000-0000-0000-000000000000' OR @Limit IS NULL OR @Limit <= 0
        THROW 55119, 'BatchId and a positive Limit are required.', 1;

    DECLARE @Claimed TABLE (OutboxId BIGINT PRIMARY KEY, Operation TINYINT NOT NULL, CoreId NVARCHAR(150) NOT NULL);

    BEGIN TRANSACTION;

    ;WITH candidates AS
    (
        SELECT TOP (@Limit) o.OutboxId, o.Operation, o.CoreId
        FROM dbo.TB_SyncPushOutbox AS o WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE o.TableName = N'services'
          AND o.Status IN (0, 1)
          AND
          (
                o.Operation = 2
                OR EXISTS
                (
                    SELECT 1
                    FROM dbo.TB_Treatment_Detail AS src
                    INNER JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.Patient_ID
                    WHERE src.Detai_ID = TRY_CONVERT(INT, o.CoreId)
                      AND src.Provider_ID IS NOT NULL
                      AND src.Status IS NOT NULL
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
                )
          )
        ORDER BY o.OutboxId
    )
    UPDATE o
    SET Status = 1, BatchId = @BatchId, ClaimedAt = SYSUTCDATETIME(), CompletedAt = NULL, ErrorMessage = NULL
    OUTPUT inserted.OutboxId, inserted.Operation, inserted.CoreId
    INTO @Claimed (OutboxId, Operation, CoreId)
    FROM dbo.TB_SyncPushOutbox AS o
    INNER JOIN candidates AS c ON c.OutboxId = o.OutboxId;

    COMMIT TRANSACTION;

    ;WITH claimed_services AS
    (
        SELECT
            c.OutboxId,
            c.CoreId,
            CASE
                WHEN c.Operation = 2
                  OR src.Detai_ID IS NULL
                  OR serviceStatus.Code IS NULL
                    THEN CAST(2 AS TINYINT)
                ELSE c.Operation
            END AS Operation,
            src.Provider_ID,
            patient.SourceID AS PatientSourceID,
            src.Status,
            src.Procedure_Code,
            src.Description,
            src.Description_Ar,
            src.Description_Fr,
            src.Datetreatment,
            src.Note,
            src.Fee,
            src.ColorTreatment,
            src.PostToAccDate,
            src.PostToAcc,
            src.Date_Created,
            src.Date_Modified
        FROM @Claimed AS c
        LEFT JOIN dbo.TB_Treatment_Detail AS src ON src.Detai_ID = TRY_CONVERT(INT, c.CoreId)
        LEFT JOIN dbo.TB_Patient AS patient ON patient.Patient_ID = src.Patient_ID
        LEFT JOIN dbo.RT_Status AS serviceStatus
            ON serviceStatus.Code = src.Status
           AND NULLIF(LTRIM(RTRIM(serviceStatus.Name_En)), N'') IS NOT NULL
    )
    SELECT
        claimed_services.OutboxId,
        claimed_services.Operation,
        claimed_services.CoreId AS core_id,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_services.Provider_ID) END AS provider_id,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE NULLIF(LTRIM(RTRIM(claimed_services.PatientSourceID)), N'') END AS patient_id,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE CONVERT(NVARCHAR(64), claimed_services.Status) END AS status_id,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(claimed_services.Procedure_Code)), N''), 50) END AS code,
        CASE
            WHEN claimed_services.Operation = 2 THEN NULL
            ELSE LEFT(COALESCE(NULLIF(LTRIM(RTRIM(claimed_services.Description)), N''), NULLIF(LTRIM(RTRIM(claimed_services.Procedure_Code)), N'')), 255)
        END AS name_en,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(claimed_services.Description_Ar)), N''), 255) END AS name_ar,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(claimed_services.Description_Fr)), N''), 255) END AS name_fr,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(claimed_services.Datetreatment, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS [date],
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE LEFT(NULLIF(LTRIM(RTRIM(claimed_services.Note)), N''), 4000) END AS note,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE CAST(claimed_services.Fee AS DECIMAL(18, 2)) END AS fee,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE claimed_services.ColorTreatment END AS color,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE TODATETIMEOFFSET(claimed_services.PostToAccDate, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) END AS posted_date,
        CASE WHEN claimed_services.Operation = 2 THEN NULL ELSE CONVERT(BIT, ISNULL(claimed_services.PostToAcc, 0)) END AS is_posted,
        COALESCE(TODATETIMEOFFSET(claimed_services.Date_Created, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())), SYSUTCDATETIME()) AS created_at,
        TODATETIMEOFFSET(claimed_services.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS updated_at,
        CASE WHEN claimed_services.Operation = 2 THEN SYSUTCDATETIME() ELSE NULL END AS deleted_at
    FROM claimed_services
    ORDER BY claimed_services.OutboxId;
END;
GO
