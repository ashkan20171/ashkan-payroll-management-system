-- Ashkan Payroll Phase 20: multi-stage payroll approval workflow
-- Take a full database backup before applying this script.
IF OBJECT_ID(N'dbo.PayrollApprovalSteps', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PayrollApprovalSteps (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_PayrollApprovalSteps PRIMARY KEY,
        PayrollRunId uniqueidentifier NOT NULL,
        Sequence int NOT NULL,
        RequiredRole nvarchar(40) NOT NULL,
        Status int NOT NULL CONSTRAINT DF_PayrollApprovalSteps_Status DEFAULT (0),
        ActionedByUserId uniqueidentifier NULL,
        ActionedAtUtc datetime2 NULL,
        Comment nvarchar(1000) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        CONSTRAINT FK_PayrollApprovalSteps_PayrollRuns FOREIGN KEY (PayrollRunId)
            REFERENCES dbo.PayrollRuns(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_PayrollApprovalSteps_Run_Sequence UNIQUE (PayrollRunId, Sequence)
    );
    CREATE INDEX IX_PayrollApprovalSteps_Status ON dbo.PayrollApprovalSteps(PayrollRunId, Status, Sequence);
END;
GO
