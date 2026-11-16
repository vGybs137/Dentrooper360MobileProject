SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

/* AC_RT_CURRENCIES → currencies. ENABLED 1→0 is a delete. */
IF OBJECT_ID(N'[dbo].[TR_AC_RT_CURRENCIES_SyncPushOutbox]', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_AC_RT_CURRENCIES_SyncPushOutbox;
GO
CREATE TRIGGER dbo.TR_AC_RT_CURRENCIES_SyncPushOutbox
ON dbo.AC_RT_CURRENCIES
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF CONVERT(BIT, SESSION_CONTEXT(N'sync.suppress_outbox')) = 1 RETURN;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'currencies', 0, CONVERT(NVARCHAR(150), i.CUR_ID), 0
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM deleted AS d WHERE d.CUR_ID = i.CUR_ID);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'currencies', 2, CONVERT(NVARCHAR(150), i.CUR_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.CUR_ID = i.CUR_ID
    WHERE ISNULL(d.ENABLED, 1) <> 0
      AND ISNULL(i.ENABLED, 1) = 0;

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'currencies', 1, CONVERT(NVARCHAR(150), i.CUR_ID), 0
    FROM inserted AS i
    INNER JOIN deleted AS d ON d.CUR_ID = i.CUR_ID
    WHERE NOT (ISNULL(d.ENABLED, 1) <> 0 AND ISNULL(i.ENABLED, 1) = 0);

    INSERT dbo.TB_SyncPushOutbox (TableName, Operation, CoreId, Status)
    SELECT N'currencies', 2, CONVERT(NVARCHAR(150), d.CUR_ID), 0
    FROM deleted AS d
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.CUR_ID = d.CUR_ID);
END;
GO
