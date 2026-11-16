SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* AC_RT_PAY_METHOD → payment_methods */
IF OBJECT_ID(N'[dbo].[TR_AC_RT_PAY_METHOD_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_AC_RT_PAY_METHOD_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_AC_RT_PAY_METHOD_SyncPushOutbox
ON dbo.AC_RT_PAY_METHOD
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payment_methods', 0, CONVERT(NVARCHAR(150), i.ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.ID = i.ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payment_methods', 1, CONVERT(NVARCHAR(150), i.ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.ID = i.ID;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'payment_methods', 2, CONVERT(NVARCHAR(150), d.ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.ID = d.ID);
END;
GO
