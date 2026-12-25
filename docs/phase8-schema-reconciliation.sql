-- Phase 8 schema reconciliation for databases created from earlier packaged phases.
-- Prefer generating an EF Core migration in the target solution. This script is an
-- idempotent SQL Server fallback for the columns introduced/reconciled in Phase 8.
IF COL_LENGTH('dbo.PayrollRuns', 'JurisdictionCode') IS NULL
    ALTER TABLE dbo.PayrollRuns ADD JurisdictionCode nvarchar(16) NOT NULL
        CONSTRAINT DF_PayrollRuns_JurisdictionCode DEFAULT ('GEN');

IF COL_LENGTH('dbo.PayrollLines', 'TaxableIncome') IS NULL
    ALTER TABLE dbo.PayrollLines ADD TaxableIncome decimal(18,2) NOT NULL
        CONSTRAINT DF_PayrollLines_TaxableIncome DEFAULT (0);
IF COL_LENGTH('dbo.PayrollLines', 'IncomeTax') IS NULL
    ALTER TABLE dbo.PayrollLines ADD IncomeTax decimal(18,2) NOT NULL
        CONSTRAINT DF_PayrollLines_IncomeTax DEFAULT (0);
IF COL_LENGTH('dbo.PayrollLines', 'EmployeeInsurance') IS NULL
    ALTER TABLE dbo.PayrollLines ADD EmployeeInsurance decimal(18,2) NOT NULL
        CONSTRAINT DF_PayrollLines_EmployeeInsurance DEFAULT (0);
IF COL_LENGTH('dbo.PayrollLines', 'EmployerInsurance') IS NULL
    ALTER TABLE dbo.PayrollLines ADD EmployerInsurance decimal(18,2) NOT NULL
        CONSTRAINT DF_PayrollLines_EmployerInsurance DEFAULT (0);
