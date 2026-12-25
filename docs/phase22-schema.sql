-- Apply to the AshkanPayroll database after taking a verified backup.
CREATE TABLE dbo.EmployeeDocuments (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_EmployeeDocuments PRIMARY KEY,
    EmployeeId uniqueidentifier NOT NULL,
    OriginalFileName nvarchar(255) NOT NULL,
    StorageFileName nvarchar(100) NOT NULL,
    ContentType nvarchar(100) NOT NULL,
    SizeBytes bigint NOT NULL,
    Sha256 nvarchar(64) NOT NULL,
    Category nvarchar(40) NOT NULL,
    Description nvarchar(500) NULL,
    UploadedBy nvarchar(256) NOT NULL,
    UploadedAtUtc datetime2 NOT NULL
);
CREATE INDEX IX_EmployeeDocuments_EmployeeId_UploadedAtUtc ON dbo.EmployeeDocuments(EmployeeId, UploadedAtUtc);
ALTER TABLE dbo.EmployeeDocuments ADD CONSTRAINT FK_EmployeeDocuments_Employees_EmployeeId FOREIGN KEY (EmployeeId) REFERENCES dbo.Employees(Id);
