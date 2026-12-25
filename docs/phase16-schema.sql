/* Ashkan Payroll — Phase 16
   Run once against the existing AshkanPayroll database after taking a backup.
   Idempotent for repeatable deployment. */
IF OBJECT_ID(N'dbo.PaySlipDocuments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaySlipDocuments
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_PaySlipDocuments PRIMARY KEY,
        PayrollLineId uniqueidentifier NOT NULL,
        DocumentNumber nvarchar(64) NOT NULL,
        ContentHash nvarchar(128) NOT NULL,
        IssuedAtUtc datetime2 NOT NULL,
        IssuedByUserId uniqueidentifier NULL,
        AcknowledgementStatus int NOT NULL CONSTRAINT DF_PaySlipDocuments_AcknowledgementStatus DEFAULT (0),
        AcknowledgedAtUtc datetime2 NULL,
        AcknowledgementComment nvarchar(1000) NULL,
        AcknowledgedBy nvarchar(256) NULL,
        CONSTRAINT FK_PaySlipDocuments_PayrollLines FOREIGN KEY (PayrollLineId)
            REFERENCES dbo.PayrollLines(Id)
    );
    CREATE UNIQUE INDEX IX_PaySlipDocuments_PayrollLineId ON dbo.PaySlipDocuments(PayrollLineId);
    CREATE UNIQUE INDEX IX_PaySlipDocuments_DocumentNumber ON dbo.PaySlipDocuments(DocumentNumber);
    CREATE INDEX IX_PaySlipDocuments_IssuedAtUtc ON dbo.PaySlipDocuments(IssuedAtUtc);
END;
GO
