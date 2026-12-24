/*
    002_TenantCompanyDetails.sql  -  extra company details collected by the registration form

    Run this once, by hand, AFTER 001_AddTenancy.sql.
    Every step checks first, so running it again is safe and changes nothing.

    Adds to Tenants: BusinessType, GstNumber, PanNumber, Country, State, City, Pincode
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Tenants', N'U') IS NULL
BEGIN
    RAISERROR(N'Tenants not found. Run 001_AddTenancy.sql first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.Tenants', N'BusinessType') IS NULL
    ALTER TABLE dbo.Tenants ADD BusinessType NVARCHAR(50) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'GstNumber') IS NULL
    ALTER TABLE dbo.Tenants ADD GstNumber NVARCHAR(15) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'PanNumber') IS NULL
    ALTER TABLE dbo.Tenants ADD PanNumber NVARCHAR(10) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'Country') IS NULL
    ALTER TABLE dbo.Tenants ADD Country NVARCHAR(100) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'State') IS NULL
    ALTER TABLE dbo.Tenants ADD State NVARCHAR(100) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'City') IS NULL
    ALTER TABLE dbo.Tenants ADD City NVARCHAR(100) NULL;
GO

IF COL_LENGTH(N'dbo.Tenants', N'Pincode') IS NULL
    ALTER TABLE dbo.Tenants ADD Pincode NVARCHAR(10) NULL;
GO

SET NOEXEC OFF;
GO
PRINT N'002_TenantCompanyDetails.sql finished.';
GO
