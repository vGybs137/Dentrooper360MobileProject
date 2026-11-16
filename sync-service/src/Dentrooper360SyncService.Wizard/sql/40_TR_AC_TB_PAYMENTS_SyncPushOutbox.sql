SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* AC_TB_PAYMENTS → payments. Active 1→0 is a delete. PAY_FROM is the patient. PAY_TO is the provider. */
IF OBJECT_ID(N'[dbo].[TR_AC_TB_PAYMENTS_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_AC_TB_PAYMENTS_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_AC_TB_PAYMENTS_SyncPushOutbox
ON dbo.AC_TB_PAYMENTS
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payments', 0, CONVERT(NVARCHAR(150), i.PAY_ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.PAY_ID = i.PAY_ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payments', 2, CONVERT(NVARCHAR(150), i.PAY_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.PAY_ID = i.PAY_ID
    WHERE ISNULL(d.Active, 1) <> 0
      AND ISNULL(i.Active, 1) = 0;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payments', 1, CONVERT(NVARCHAR(150), i.PAY_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.PAY_ID = i.PAY_ID
    WHERE NOT (ISNULL(d.Active, 1) <> 0 AND ISNULL(i.Active, 1) = 0);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payments', 2, CONVERT(NVARCHAR(150), d.PAY_ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.PAY_ID = d.PAY_ID);
END;
GO
