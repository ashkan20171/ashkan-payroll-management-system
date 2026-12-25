-- Phase 3 schema reference. Prefer reviewed EF Core migrations for existing databases.
CREATE TABLE dbo.EmployeeContracts (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_EmployeeContracts PRIMARY KEY,
    EmployeeId uniqueidentifier NOT NULL,
    ContractNumber nvarchar(40) NOT NULL,
    Type int NOT NULL,
    Status int NOT NULL,
    StartDate date NOT NULL,
    EndDate date NULL,
    BaseSalary decimal(18,2) NOT NULL,
    Currency nvarchar(3) NOT NULL,
    Notes nvarchar(2000) NULL,
    CreatedAtUtc datetime2 NOT NULL,
    CONSTRAINT FK_EmployeeContracts_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id)
);
CREATE UNIQUE INDEX UX_EmployeeContracts_ContractNumber ON dbo.EmployeeContracts(ContractNumber);

CREATE TABLE dbo.AttendanceRecords (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_AttendanceRecords PRIMARY KEY,
    EmployeeId uniqueidentifier NOT NULL,
    WorkDate date NOT NULL,
    CheckIn time NULL,
    CheckOut time NULL,
    BreakMinutes int NOT NULL,
    Status int NOT NULL,
    Notes nvarchar(1000) NULL,
    CreatedAtUtc datetime2 NOT NULL,
    CONSTRAINT FK_AttendanceRecords_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id)
);
CREATE UNIQUE INDEX UX_AttendanceRecords_EmployeeId_WorkDate ON dbo.AttendanceRecords(EmployeeId, WorkDate);

CREATE TABLE dbo.LeaveRequests (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_LeaveRequests PRIMARY KEY,
    EmployeeId uniqueidentifier NOT NULL,
    Type int NOT NULL,
    StartDate date NOT NULL,
    EndDate date NOT NULL,
    RequestedDays decimal(6,2) NOT NULL,
    Reason nvarchar(2000) NOT NULL,
    Status int NOT NULL,
    ReviewedByUserId uniqueidentifier NULL,
    ReviewedAtUtc datetime2 NULL,
    ReviewComment nvarchar(1000) NULL,
    CreatedAtUtc datetime2 NOT NULL,
    CONSTRAINT FK_LeaveRequests_Employees FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id)
);
CREATE INDEX IX_LeaveRequests_EmployeeId_StartDate_EndDate ON dbo.LeaveRequests(EmployeeId, StartDate, EndDate);
