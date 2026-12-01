/*
    Dentrooper360 — read specific historical photos for retry.
    The runtime login may execute this procedure. It does not read TB_Person directly.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_ReadPersonPhotosByIds]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_ReadPersonPhotosByIds] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_ReadPersonPhotosByIds
    @PersonIds NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @PersonIds IS NULL OR LEN(@PersonIds) = 0
        RETURN;

    SELECT
        CONVERT(NVARCHAR(150), p.Person_ID) AS core_id,
        p.Photo AS photo
    FROM dbo.TB_Person AS p
    INNER JOIN (
        SELECT DISTINCT TRY_CONVERT(INT, LTRIM(RTRIM(value))) AS PersonId
        FROM STRING_SPLIT(@PersonIds, N',')
    ) AS ids ON ids.PersonId = p.Person_ID
    WHERE ids.PersonId IS NOT NULL
      AND p.Photo IS NOT NULL;
END;
GO
