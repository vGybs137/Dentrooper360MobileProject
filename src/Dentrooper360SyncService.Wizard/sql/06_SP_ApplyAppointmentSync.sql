CREATE OR ALTER PROCEDURE dbo.SP_ApplyAppointmentSync
    @CustomerId nvarchar(64),
    @Rows dbo.AppointmentSyncRow READONLY
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        MobileId,
        CASE
            WHEN Operation = 0 AND (CoreId IS NULL OR CoreId = N'') THEN MobileId
            ELSE CoreId
        END AS CoreId,
        Operation,
        CONVERT(bit, 1) AS Succeeded,
        CONVERT(nvarchar(64), NULL) AS ErrorCode,
        CONVERT(nvarchar(4000), NULL) AS ErrorMessage
    FROM @Rows;
END;
