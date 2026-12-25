-- Ashkan Payroll Phase 13 schema additions (SQL Server)
-- Back up the database before applying. Safe to run once; skip existing objects.
IF OBJECT_ID('dbo.PayrollAdjustments','U') IS NULL
BEGIN
 CREATE TABLE dbo.PayrollAdjustments(
  Id uniqueidentifier NOT NULL CONSTRAINT PK_PayrollAdjustments PRIMARY KEY,
  EmployeeId uniqueidentifier NOT NULL, Year int NOT NULL, Month int NOT NULL, Kind int NOT NULL,
  Code nvarchar(40) NOT NULL, Description nvarchar(240) NOT NULL, Amount decimal(18,2) NOT NULL,
  IsTaxable bit NOT NULL, CreatedAtUtc datetime2 NOT NULL, CreatedByUserId uniqueidentifier NULL,
  CONSTRAINT FK_PayrollAdjustments_Employees FOREIGN KEY(EmployeeId) REFERENCES dbo.Employees(Id)
 );
 CREATE INDEX IX_PayrollAdjustments_EmployeeId_Year_Month ON dbo.PayrollAdjustments(EmployeeId,Year,Month);
END;
IF OBJECT_ID('dbo.LeaveEntitlements','U') IS NULL
BEGIN
 CREATE TABLE dbo.LeaveEntitlements(
  Id uniqueidentifier NOT NULL CONSTRAINT PK_LeaveEntitlements PRIMARY KEY,
  EmployeeId uniqueidentifier NOT NULL, Year int NOT NULL, AnnualDays decimal(8,2) NOT NULL,
  CarryOverDays decimal(8,2) NOT NULL, UpdatedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_LeaveEntitlements_Employees FOREIGN KEY(EmployeeId) REFERENCES dbo.Employees(Id),
  CONSTRAINT UQ_LeaveEntitlements_Employee_Year UNIQUE(EmployeeId,Year)
 );
END;
IF COL_LENGTH('dbo.PayrollRuns','ClosedAtUtc') IS NULL ALTER TABLE dbo.PayrollRuns ADD ClosedAtUtc datetime2 NULL;
IF COL_LENGTH('dbo.PayrollRuns','ClosedByUserId') IS NULL ALTER TABLE dbo.PayrollRuns ADD ClosedByUserId uniqueidentifier NULL;
-- PayrollRunStatus adds Closed=6; existing Cancelled=5 values remain compatible.
