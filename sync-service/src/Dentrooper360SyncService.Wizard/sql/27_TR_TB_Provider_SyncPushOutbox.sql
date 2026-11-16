SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/*-------------------- TB_Provider --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Provider_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Provider_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Provider_SyncPushOutbox
ON dbo.TB_Provider
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    DECLARE @Operation TINYINT;

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 0;
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 1;
    ELSE
        SET @Operation = 2;

    IF @Operation IN (0, 1)
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'providers', @Operation, CONVERT(NVARCHAR(150), i.Provider_ID), 0
        FROM inserted AS i;
    END
    ELSE
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'providers', 2, CONVERT(NVARCHAR(150), d.Provider_ID), 0
        FROM deleted AS d;
    END
END;
GO
