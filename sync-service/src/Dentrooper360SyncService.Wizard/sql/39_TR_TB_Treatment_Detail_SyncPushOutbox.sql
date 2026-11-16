SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* TB_Treatment_Detail → services */
IF OBJECT_ID(N'[dbo].[TR_TB_Treatment_Detail_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Treatment_Detail_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_TB_Treatment_Detail_SyncPushOutbox
ON dbo.TB_Treatment_Detail
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'services', 0, CONVERT(NVARCHAR(150), i.Detai_ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.Detai_ID = i.Detai_ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'services', 1, CONVERT(NVARCHAR(150), i.Detai_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.Detai_ID = i.Detai_ID;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'services', 2, CONVERT(NVARCHAR(150), d.Detai_ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Detai_ID = d.Detai_ID);
END;
GO
