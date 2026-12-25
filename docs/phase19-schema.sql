-- Ashkan Payroll Phase 19 — SQL Server
-- Back up the database before applying. Execute once.
IF OBJECT_ID(N'dbo.AccountingAccountMappings', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AccountingAccountMappings (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_AccountingAccountMappings PRIMARY KEY,
  SourceCode nvarchar(64) NOT NULL,
  SourceName nvarchar(160) NOT NULL,
  TargetAccountCode nvarchar(64) NOT NULL,
  TargetAccountName nvarchar(160) NOT NULL,
  EntrySide nvarchar(8) NOT NULL,
  IsActive bit NOT NULL CONSTRAINT DF_AccountingAccountMappings_IsActive DEFAULT(1),
  UpdatedAtUtc datetime2 NOT NULL
 );
 CREATE UNIQUE INDEX IX_AccountingAccountMappings_SourceCode ON dbo.AccountingAccountMappings(SourceCode);
END;
IF OBJECT_ID(N'dbo.AccountingIntegrationBatches', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.AccountingIntegrationBatches (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_AccountingIntegrationBatches PRIMARY KEY,
  PayrollRunId uniqueidentifier NOT NULL,
  [Year] int NOT NULL,
  [Month] int NOT NULL,
  Currency nvarchar(3) NOT NULL,
  IdempotencyKey nvarchar(128) NOT NULL,
  [Status] int NOT NULL CONSTRAINT DF_AccountingIntegrationBatches_Status DEFAULT(0),
  PayloadJson nvarchar(max) NOT NULL,
  ExternalReference nvarchar(128) NULL,
  ResponseSummary nvarchar(1000) NULL,
  CreatedAtUtc datetime2 NOT NULL,
  UpdatedAtUtc datetime2 NULL,
  CreatedByUserId uniqueidentifier NULL
 );
 CREATE UNIQUE INDEX IX_AccountingIntegrationBatches_IdempotencyKey ON dbo.AccountingIntegrationBatches(IdempotencyKey);
 CREATE INDEX IX_AccountingIntegrationBatches_PayrollRunId_CreatedAtUtc ON dbo.AccountingIntegrationBatches(PayrollRunId, CreatedAtUtc);
END;
