/*
    Dentrooper360 — acknowledge a claimed Core push outbox batch.
*/

SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'[dbo].[SP_AckPushOutbox]', N'P') IS NULL
    EXEC('CREATE PROCEDURE [dbo].[SP_AckPushOutbox] AS BEGIN SET NOCOUNT ON; END');
GO

ALTER PROCEDURE dbo.SP_AckPushOutbox
    @BatchId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @BatchId IS NULL
       OR @BatchId = '00000000-0000-0000-0000-000000000000'
    BEGIN
        THROW 55001, 'BatchId is required.', 1;
    END;

    UPDATE dbo.TB_SyncPushOutbox
    SET
        Status = 2,
        CompletedAt = SYSUTCDATETIME(),
        ErrorMessage = NULL
    WHERE BatchId = @BatchId
      AND Status = 1;

    SELECT @@ROWCOUNT AS AckedCount;
END;
GO
