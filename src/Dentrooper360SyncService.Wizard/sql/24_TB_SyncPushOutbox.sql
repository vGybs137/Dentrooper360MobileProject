/*
    Dentrooper360 — Core → Clinic push outbox (schema v4, slice 2a).

    Status:
        0 = Pending
        1 = Processing
        2 = Completed

    Operation:
        0 = CREATE
        1 = UPDATE
        2 = DELETE
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[TB_SyncPushOutbox]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TB_SyncPushOutbox
    (
        OutboxId     BIGINT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_TB_SyncPushOutbox PRIMARY KEY,
        TableName    NVARCHAR(64) NOT NULL,
        Operation    TINYINT NOT NULL,
        CoreId       NVARCHAR(150) NOT NULL,
        MobileId     NVARCHAR(64) NULL,
        Status       TINYINT NOT NULL CONSTRAINT DF_TB_SyncPushOutbox_Status DEFAULT (0),
        BatchId      UNIQUEIDENTIFIER NULL,
        CreatedAt    DATETIMEOFFSET(7) NOT NULL CONSTRAINT DF_TB_SyncPushOutbox_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ClaimedAt    DATETIMEOFFSET(7) NULL,
        CompletedAt  DATETIMEOFFSET(7) NULL,
        ErrorMessage NVARCHAR(4000) NULL,
        CONSTRAINT CK_TB_SyncPushOutbox_Operation CHECK (Operation IN (0, 1, 2)),
        CONSTRAINT CK_TB_SyncPushOutbox_Status CHECK (Status IN (0, 1, 2))
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'[dbo].[TB_SyncPushOutbox]')
      AND name = N'IX_TB_SyncPushOutbox_Claim'
)
BEGIN
    CREATE INDEX IX_TB_SyncPushOutbox_Claim
        ON dbo.TB_SyncPushOutbox (Status, TableName, OutboxId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'[dbo].[TB_SyncPushOutbox]')
      AND name = N'IX_TB_SyncPushOutbox_BatchId'
)
BEGIN
    CREATE INDEX IX_TB_SyncPushOutbox_BatchId
        ON dbo.TB_SyncPushOutbox (BatchId)
        WHERE BatchId IS NOT NULL;
END;
GO
