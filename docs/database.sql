/* Ashkan Payroll - SQL Server initial schema (Phase 1)
   Run against a dedicated development database. Production deployments should use EF Core migrations. */
IF DB_ID(N'AshkanPayroll') IS NULL CREATE DATABASE AshkanPayroll;
GO
USE AshkanPayroll;
GO
IF OBJECT_ID(N'dbo.Employees', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.Employees (
  Id uniqueidentifier NOT NULL CONSTRAINT PK_Employees PRIMARY KEY,
  EmployeeNumber nvarchar(32) NOT NULL,
  FirstName nvarchar(100) NOT NULL,
  LastName nvarchar(100) NOT NULL,
  Email nvarchar(256) NOT NULL,
  PhoneNumber nvarchar(40) NULL,
  Department nvarchar(120) NOT NULL,
  JobTitle nvarchar(120) NOT NULL,
  BaseSalary decimal(18,2) NOT NULL CONSTRAINT CK_Employees_BaseSalary CHECK (BaseSalary >= 0),
  IsActive bit NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT 1,
  HireDate date NOT NULL,
  CreatedAtUtc datetime2 NOT NULL,
  UpdatedAtUtc datetime2 NULL
 );
 CREATE UNIQUE INDEX UX_Employees_EmployeeNumber ON dbo.Employees(EmployeeNumber);
 CREATE UNIQUE INDEX UX_Employees_Email ON dbo.Employees(Email);
END;
GO
