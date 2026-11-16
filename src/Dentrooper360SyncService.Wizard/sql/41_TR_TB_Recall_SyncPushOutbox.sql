SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* TB_Recall → recalls. Active 1→0 is a delete. */
IF OBJECT_ID(N'[dbo].[TR_TB_Recall_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_TB_Recall_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_TB_Recall_SyncPushOutbox
ON dbo.TB_Recall
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'recalls', 0, CONVERT(NVARCHAR(150), i.RC_ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.RC_ID = i.RC_ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'recalls', 2, CONVERT(NVARCHAR(150), i.RC_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.RC_ID = i.RC_ID
    WHERE ISNULL(d.Active, 1) <> 0
      AND ISNULL(i.Active, 1) = 0;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'recalls', 1, CONVERT(NVARCHAR(150), i.RC_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.RC_ID = i.RC_ID
    WHERE NOT (ISNULL(d.Active, 1) <> 0 AND ISNULL(i.Active, 1) = 0);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'recalls', 2, CONVERT(NVARCHAR(150), d.RC_ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.RC_ID = d.RC_ID);
END;
GO
