CREATE OR ALTER PROCEDURE SP_ApplySyncChange
    @CustomerId nvarchar(64),
    @Table nvarchar(64),
    @Operation nvarchar(16),
    @Payload nvarchar(max),
    @MobileId nvarchar(64),
    @CoreId nvarchar(64) OUTPUT,
    @Succeeded bit OUTPUT,
    @ErrorCode nvarchar(64) OUTPUT,
    @ErrorMessage nvarchar(4000) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @Succeeded = 1;
    SET @ErrorCode = NULL;
    SET @ErrorMessage = NULL;

    IF @Operation = N'created' AND (@CoreId IS NULL OR @CoreId = N'')
    BEGIN
        SET @CoreId = @MobileId;
    END
END;
