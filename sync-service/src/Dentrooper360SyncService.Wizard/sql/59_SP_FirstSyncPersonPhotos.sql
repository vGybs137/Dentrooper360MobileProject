/*
    Dentrooper360 — page historical profile photos from Core.
    Returns Photo as VARBINARY(MAX). The worker Base64-encodes it.
    Persons with no photo are not returned. Pagination is Person_ID keyset.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_FirstSyncPersonPhotos]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_FirstSyncPersonPhotos] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_FirstSyncPersonPhotos
    @AfterKey NVARCHAR(150) = NULL,
    @Limit    INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    IF @Limit IS NULL OR @Limit <= 0
        THROW 55229, 'A positive Limit is required.', 1;

    DECLARE @AfterId INT = TRY_CONVERT(INT, @AfterKey);
    IF @AfterKey IS NOT NULL AND @AfterId IS NULL
        THROW 55229, 'AfterKey must be the previous core_id.', 1;

    SELECT
        CONVERT(NVARCHAR(150), p.Person_ID) AS core_id,
        p.Photo AS photo,
        TODATETIMEOFFSET(p.Date_Modified, DATEPART(TZOFFSET, SYSDATETIMEOFFSET())) AS source_updated_at
    FROM dbo.TB_Person AS p
    WHERE p.Photo IS NOT NULL
      AND (@AfterId IS NULL OR p.Person_ID > @AfterId)
    ORDER BY p.Person_ID
    OFFSET 0 ROWS FETCH NEXT @Limit ROWS ONLY;
END;
GO
