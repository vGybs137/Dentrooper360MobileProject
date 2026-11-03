SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_GetLicenseData]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_GetLicenseData] AS BEGIN SET NOCOUNT ON; END')
GO

ALTER PROCEDURE [dbo].[SP_GetLicenseData]
AS 
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT
        colum1,
        colum2,
        colum3,
        colum4,
        colum5,
        colum6
    FROM TB_DTData
END;