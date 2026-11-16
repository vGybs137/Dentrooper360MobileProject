SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/*-------------------- TB_Location --------------------*/

IF OBJECT_ID(N'[dbo].[TR_TB_Location_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Location_SyncPushOutbox;
GO

CREATE TRIGGER dbo.TR_TB_Location_SyncPushOutbox
ON dbo.TB_Location
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1
        RETURN;

    DECLARE @Operation TINYINT;
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'locations', 0, CONVERT(NVARCHAR(150), i.Location_ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Location_ID = i.Location_ID);

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 0;
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        SET @Operation = 1;
    ELSE
        SET @Operation = 2;
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'locations', 2, CONVERT(NVARCHAR(150), i.Location_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Location_ID = i.Location_ID
    WHERE ISNULL(d.Active, 1) <> 0
      AND ISNULL(i.Active, 1) = 0;

    IF @Operation IN (0, 1)
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'locations', @Operation, CONVERT(NVARCHAR(150), i.Location_ID), 0
        FROM inserted AS i;
    END
    ELSE
    BEGIN
        INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
        SELECT N'locations', 2, CONVERT(NVARCHAR(150), d.Location_ID), 0
        FROM deleted AS d;
    END
    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'locations', 1, CONVERT(NVARCHAR(150), i.Location_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Location_ID = i.Location_ID
    WHERE NOT (ISNULL(d.Active, 1) <> 0 AND ISNULL(i.Active, 1) = 0);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'locations', 2, CONVERT(NVARCHAR(150), d.Location_ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Location_ID = d.Location_ID);
END;
GO
