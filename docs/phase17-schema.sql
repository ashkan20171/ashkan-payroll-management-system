-- Ashkan Payroll Phase 17: employee notifications
-- Run once against the existing Ashkan Payroll database after taking a backup.
IF OBJECT_ID(N'dbo.EmployeeNotifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmployeeNotifications
    (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_EmployeeNotifications PRIMARY KEY,
        UserId uniqueidentifier NOT NULL,
        Type nvarchar(40) NOT NULL,
        Title nvarchar(160) NOT NULL,
        Message nvarchar(1000) NOT NULL,
        ReferenceType nvarchar(60) NULL,
        ReferenceId uniqueidentifier NULL,
        CreatedAtUtc datetime2 NOT NULL,
        ReadAtUtc datetime2 NULL,
        CONSTRAINT FK_EmployeeNotifications_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_EmployeeNotifications_UserId_CreatedAtUtc ON dbo.EmployeeNotifications(UserId, CreatedAtUtc DESC);
END;
GO
