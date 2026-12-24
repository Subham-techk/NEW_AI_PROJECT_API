/*
    001_AddTenancy.sql  -  multi-company (tenant) schema

    Run this once, by hand, on the application database (SSMS or sqlcmd).
    It assumes the ASP.NET Identity tables (AspNetUsers, AspNetRoles, ...) already exist.
    Every step checks first, so running it again is safe and changes nothing.

    What it does:
      1. Tenants          - one row per company
      2. BranchMaster     - branches, each owned by one company
      3. AspNetUsers      - adds TenantId, BranchId, IsActive, CreatedDate
      4. AspNetRoles      - adds the TenantAdmin and User roles
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
BEGIN
    RAISERROR(N'AspNetUsers not found. Create the Identity tables first, then run this script.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. Tenants ---------------------------------------------------- */
IF OBJECT_ID(N'dbo.Tenants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tenants
    (
        TenantId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tenants PRIMARY KEY,
        Name        NVARCHAR(200) NOT NULL,
        Code        NVARCHAR(20)  NOT NULL,
        Email       NVARCHAR(256) NULL,
        Phone       NVARCHAR(20)  NULL,
        Address     NVARCHAR(500) NULL,
        IsActive    BIT           NOT NULL CONSTRAINT DF_Tenants_IsActive DEFAULT (1),
        CreatedDate DATETIME2     NOT NULL CONSTRAINT DF_Tenants_CreatedDate DEFAULT (SYSUTCDATETIME())
    );
    PRINT N'Created table Tenants.';
END
ELSE
    PRINT N'Tenants already exists - left as is. Check that its columns match this script.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tenants_Code' AND object_id = OBJECT_ID(N'dbo.Tenants'))
    CREATE UNIQUE INDEX IX_Tenants_Code ON dbo.Tenants (Code);
GO

/* ---------- 2. BranchMaster ----------------------------------------------- */
IF OBJECT_ID(N'dbo.BranchMaster', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BranchMaster
    (
        BranchId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BranchMaster PRIMARY KEY,
        TenantId      INT           NOT NULL,
        BranchName    NVARCHAR(150) NOT NULL,
        BranchCode    NVARCHAR(20)  NOT NULL,
        BranchEmail   NVARCHAR(256) NULL,
        BranchPhone   NVARCHAR(20)  NULL,
        BranchAddress NVARCHAR(500) NULL,
        BranchCity    NVARCHAR(100) NULL,
        BranchState   NVARCHAR(100) NULL,
        BranchPincode NVARCHAR(10)  NULL,
        IsActive      BIT           NOT NULL CONSTRAINT DF_BranchMaster_IsActive DEFAULT (1),
        CreatedDate   DATETIME2     NOT NULL CONSTRAINT DF_BranchMaster_CreatedDate DEFAULT (SYSUTCDATETIME())
    );
    PRINT N'Created table BranchMaster.';
END
ELSE
    PRINT N'BranchMaster already exists - left as is. Check that its columns match this script (BranchId must be the identity primary key).';
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BranchMaster_Tenants_TenantId')
    ALTER TABLE dbo.BranchMaster WITH CHECK
        ADD CONSTRAINT FK_BranchMaster_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BranchMaster_TenantId' AND object_id = OBJECT_ID(N'dbo.BranchMaster'))
    CREATE INDEX IX_BranchMaster_TenantId ON dbo.BranchMaster (TenantId);
GO

-- The same branch code may be used by different companies, but only once inside a company.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BranchMaster_TenantId_BranchCode' AND object_id = OBJECT_ID(N'dbo.BranchMaster'))
    CREATE UNIQUE INDEX IX_BranchMaster_TenantId_BranchCode ON dbo.BranchMaster (TenantId, BranchCode);
GO

/* ---------- 3. AspNetUsers: company columns ------------------------------- */
IF COL_LENGTH(N'dbo.AspNetUsers', N'TenantId') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD TenantId INT NULL;
GO

IF COL_LENGTH(N'dbo.AspNetUsers', N'BranchId') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD BranchId INT NULL;
GO

-- Default 1 so that users who already exist stay active.
IF COL_LENGTH(N'dbo.AspNetUsers', N'IsActive') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD IsActive BIT NOT NULL CONSTRAINT DF_AspNetUsers_IsActive DEFAULT (1);
GO

IF COL_LENGTH(N'dbo.AspNetUsers', N'CreatedDate') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_AspNetUsers_CreatedDate DEFAULT (SYSUTCDATETIME());
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AspNetUsers_TenantId' AND object_id = OBJECT_ID(N'dbo.AspNetUsers'))
    CREATE INDEX IX_AspNetUsers_TenantId ON dbo.AspNetUsers (TenantId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AspNetUsers_BranchId' AND object_id = OBJECT_ID(N'dbo.AspNetUsers'))
    CREATE INDEX IX_AspNetUsers_BranchId ON dbo.AspNetUsers (BranchId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AspNetUsers_Tenants_TenantId')
    ALTER TABLE dbo.AspNetUsers WITH CHECK
        ADD CONSTRAINT FK_AspNetUsers_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AspNetUsers_BranchMaster_BranchId')
    ALTER TABLE dbo.AspNetUsers WITH CHECK
        ADD CONSTRAINT FK_AspNetUsers_BranchMaster_BranchId FOREIGN KEY (BranchId) REFERENCES dbo.BranchMaster (BranchId);
GO

/* ---------- 4. Roles ------------------------------------------------------ */
IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'TENANTADMIN')
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a01', N'TenantAdmin', N'TENANTADMIN', N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a01');

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'USER')
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a02', N'User', N'USER', N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a02');
GO

SET NOEXEC OFF;
GO
PRINT N'001_AddTenancy.sql finished.';
GO
