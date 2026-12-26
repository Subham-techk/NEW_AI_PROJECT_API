/*
    003_TmsErp.sql  -  everything the TMS_UI screens need (TMS_UI/docs/API.md)

    Run this once, by hand, AFTER 001_AddTenancy.sql and 002_TenantCompanyDetails.sql (SSMS or sqlcmd).
    Every step checks first, so running it again is safe. The stored procedures are replaced on each run.

    What it does:
      1. Tenants        - company profile columns (legal name, bank, prefixes, terms ...)
      2. BranchMaster   - PublicId (the branch id the UI uses), BranchType, Gstin, Manager
      3. AspNetRoles    - adds the Dispatcher, Accountant and Driver roles
         AspNetUsers    - RoleName (a company can create its own roles)
      4. AlertReads     - alerts each user has marked as read
      5. 20 data tables - Customers, Vendors, Vehicles, Drivers, Routes, Materials, RateContracts,
                          Quotations, Bookings, LorryReceipts, Trips, FuelLogs, MaintenanceJobs, Tyres,
                          Invoices, Receipts, VendorPayments, Settlements, Vouchers, TenantRoles
      6. Stored procedures
           usp_Branch_CreateHeadOffice  - Head Office branch of a newly registered company
           usp_AlertRead_Replace        - replaces a user's list of read alerts
           usp_Erp_RecordUsage          - tells why a record cannot be deleted (who still refers to it)

    Rules of the data tables (the same rules are in Infrastructure_Layer/.../ErpConfigurations.cs):
      - primary key (TenantId, Id); Id is the text id made by the UI, e.g. CUS-my4ahx4mti130
      - text is NOT NULL and empty when not filled; dates are DATE NULL; amounts are DECIMAL(18,4)
      - nested lists (Contacts, Items, Advances, Lines ...) are JSON text in NVARCHAR(MAX)
      - the UI's "from" / "to" are the columns FromCity / ToCity
      - document numbers and codes are unique inside a company
      - records point to each other by Id (CustomerId, TripId ...) without foreign keys, because the UI
        saves them one by one and an empty Id means "none"; usp_Erp_RecordUsage guards deletes instead

    Needs SQL Server 2016 or newer with database compatibility level 130+ (OPENJSON).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Tenants', N'U') IS NULL OR OBJECT_ID(N'dbo.BranchMaster', N'U') IS NULL
BEGIN
    RAISERROR(N'Tenants / BranchMaster not found. Run 001_AddTenancy.sql and 002_TenantCompanyDetails.sql first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.Tenants', N'GstNumber') IS NULL
BEGIN
    RAISERROR(N'Tenants.GstNumber not found. Run 002_TenantCompanyDetails.sql first.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1. Tenants: company profile ----------------------------------- */
IF COL_LENGTH(N'dbo.Tenants', N'LegalName') IS NULL     ALTER TABLE dbo.Tenants ADD LegalName NVARCHAR(200) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'Website') IS NULL       ALTER TABLE dbo.Tenants ADD Website NVARCHAR(200) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'Cin') IS NULL           ALTER TABLE dbo.Tenants ADD Cin NVARCHAR(30) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'TransporterId') IS NULL ALTER TABLE dbo.Tenants ADD TransporterId NVARCHAR(30) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'BankName') IS NULL      ALTER TABLE dbo.Tenants ADD BankName NVARCHAR(100) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'AccountName') IS NULL   ALTER TABLE dbo.Tenants ADD AccountName NVARCHAR(200) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'AccountNo') IS NULL     ALTER TABLE dbo.Tenants ADD AccountNo NVARCHAR(30) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'Ifsc') IS NULL          ALTER TABLE dbo.Tenants ADD Ifsc NVARCHAR(15) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'BankBranch') IS NULL    ALTER TABLE dbo.Tenants ADD BankBranch NVARCHAR(100) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'GstMechanism') IS NULL  ALTER TABLE dbo.Tenants ADD GstMechanism NVARCHAR(20) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'LrPrefix') IS NULL      ALTER TABLE dbo.Tenants ADD LrPrefix NVARCHAR(10) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'TripPrefix') IS NULL    ALTER TABLE dbo.Tenants ADD TripPrefix NVARCHAR(10) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'InvoicePrefix') IS NULL ALTER TABLE dbo.Tenants ADD InvoicePrefix NVARCHAR(10) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'AlertDays') IS NULL     ALTER TABLE dbo.Tenants ADD AlertDays INT NOT NULL CONSTRAINT DF_Tenants_AlertDays DEFAULT (30);
GO
IF COL_LENGTH(N'dbo.Tenants', N'LrTerms') IS NULL       ALTER TABLE dbo.Tenants ADD LrTerms NVARCHAR(MAX) NULL;
GO
IF COL_LENGTH(N'dbo.Tenants', N'InvoiceTerms') IS NULL  ALTER TABLE dbo.Tenants ADD InvoiceTerms NVARCHAR(MAX) NULL;
GO

/* ---------- 2. BranchMaster: fields of the Branches screen ----------------- */
IF COL_LENGTH(N'dbo.BranchMaster', N'BranchType') IS NULL ALTER TABLE dbo.BranchMaster ADD BranchType NVARCHAR(50) NULL;
GO
IF COL_LENGTH(N'dbo.BranchMaster', N'Gstin') IS NULL      ALTER TABLE dbo.BranchMaster ADD Gstin NVARCHAR(15) NULL;
GO
IF COL_LENGTH(N'dbo.BranchMaster', N'Manager') IS NULL    ALTER TABLE dbo.BranchMaster ADD Manager NVARCHAR(150) NULL;
GO

-- PublicId is the branch id the UI works with. Branches that already exist get BRA-<BranchId>.
IF COL_LENGTH(N'dbo.BranchMaster', N'PublicId') IS NULL
    ALTER TABLE dbo.BranchMaster ADD PublicId NVARCHAR(50) NULL;
GO
UPDATE dbo.BranchMaster SET PublicId = N'BRA-' + CAST(BranchId AS NVARCHAR(20)) WHERE PublicId IS NULL;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.BranchMaster') AND name = N'PublicId' AND is_nullable = 1)
    ALTER TABLE dbo.BranchMaster ALTER COLUMN PublicId NVARCHAR(50) NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BranchMaster_TenantId_PublicId' AND object_id = OBJECT_ID(N'dbo.BranchMaster'))
    CREATE UNIQUE INDEX IX_BranchMaster_TenantId_PublicId ON dbo.BranchMaster (TenantId, PublicId);
GO

/* ---------- 3. Roles of the TMS screens ------------------------------------ */
-- The UI's "Admin" is the existing TenantAdmin role.
IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'DISPATCHER')
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a03', N'Dispatcher', N'DISPATCHER', N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a03');

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'ACCOUNTANT')
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a04', N'Accountant', N'ACCOUNTANT', N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a04');

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'DRIVER')
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a05', N'Driver', N'DRIVER', N'6f1c2f0e-6c1b-4d57-9c0a-2f0b8f6f1a05');
GO

-- Role name of each user as the UI knows it. A company can create its own roles (TenantRoles), so the
-- name is kept on the user. Users that already exist get the name of their Identity role.
IF COL_LENGTH(N'dbo.AspNetUsers', N'RoleName') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD RoleName NVARCHAR(200) NULL;
GO
UPDATE u
SET RoleName = COALESCE(
        (SELECT TOP (1) CASE r.NormalizedName
                            WHEN N'TENANTADMIN' THEN N'Admin'
                            WHEN N'DISPATCHER'  THEN N'Dispatcher'
                            WHEN N'ACCOUNTANT'  THEN N'Accountant'
                            ELSE N'Driver'
                        END
         FROM dbo.AspNetUserRoles ur
         JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
         WHERE ur.UserId = u.Id
         ORDER BY CASE r.NormalizedName WHEN N'TENANTADMIN' THEN 1 WHEN N'DISPATCHER' THEN 2 WHEN N'ACCOUNTANT' THEN 3 ELSE 4 END),
        N'Driver')
FROM dbo.AspNetUsers u
WHERE u.RoleName IS NULL;
GO

/* ---------- 4. AlertReads --------------------------------------------------- */
IF OBJECT_ID(N'dbo.AlertReads', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AlertReads
    (
        TenantId INT           NOT NULL,
        UserId   NVARCHAR(450) NOT NULL,
        AlertId  NVARCHAR(200) NOT NULL,
        CONSTRAINT PK_AlertReads PRIMARY KEY (UserId, AlertId),
        CONSTRAINT FK_AlertReads_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table AlertReads.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AlertReads_TenantId' AND object_id = OBJECT_ID(N'dbo.AlertReads'))
    CREATE INDEX IX_AlertReads_TenantId ON dbo.AlertReads (TenantId);
GO

/* ---------- 5. Data tables -------------------------------------------------- */
IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Code             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Code DEFAULT (N''),
        Name             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Name DEFAULT (N''),
        PartyType        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_PartyType DEFAULT (N''),
        Category         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Category DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Status DEFAULT (N''),
        GstType          NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_GstType DEFAULT (N''),
        Gstin            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Gstin DEFAULT (N''),
        Pan              NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Pan DEFAULT (N''),
        Tan              NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Tan DEFAULT (N''),
        Cin              NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Cin DEFAULT (N''),
        Msme             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Msme DEFAULT (N''),
        Address          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Customers_Address DEFAULT (N''),
        City             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_City DEFAULT (N''),
        State            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_State DEFAULT (N''),
        Pincode          NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_Pincode DEFAULT (N''),
        Contacts         NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Customers_Contacts DEFAULT (N'[]'),
        Sites            NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Customers_Sites DEFAULT (N'[]'),
        CreditLimit      DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Customers_CreditLimit DEFAULT (0),
        CreditDays       INT            NOT NULL CONSTRAINT DF_Customers_CreditDays DEFAULT (0),
        OpeningBalance   DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Customers_OpeningBalance DEFAULT (0),
        GstMechanism     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_GstMechanism DEFAULT (N''),
        TdsPct           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Customers_TdsPct DEFAULT (0),
        BillingCycle     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_BillingCycle DEFAULT (N''),
        FreightTerms     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_FreightTerms DEFAULT (N''),
        PodRequired      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Customers_PodRequired DEFAULT (N''),
        Documents        NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Customers_Documents DEFAULT (N'[]'),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Customers_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Customers_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Customers PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Customers_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Customers.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customers_TenantId_Code' AND object_id = OBJECT_ID(N'dbo.Customers'))
    CREATE UNIQUE INDEX IX_Customers_TenantId_Code ON dbo.Customers (TenantId, Code) WHERE Code <> N'';
GO

IF OBJECT_ID(N'dbo.Vendors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vendors
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Code             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Code DEFAULT (N''),
        Name             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Name DEFAULT (N''),
        VendorType       NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_VendorType DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Status DEFAULT (N''),
        ContactName      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_ContactName DEFAULT (N''),
        Phone            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Phone DEFAULT (N''),
        Email            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Email DEFAULT (N''),
        Gstin            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Gstin DEFAULT (N''),
        Pan              NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Pan DEFAULT (N''),
        Address          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Vendors_Address DEFAULT (N''),
        City             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_City DEFAULT (N''),
        State            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_State DEFAULT (N''),
        Pincode          NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Pincode DEFAULT (N''),
        TdsPct           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vendors_TdsPct DEFAULT (0),
        CreditDays       INT            NOT NULL CONSTRAINT DF_Vendors_CreditDays DEFAULT (0),
        OpeningBalance   DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vendors_OpeningBalance DEFAULT (0),
        BankName         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_BankName DEFAULT (N''),
        AccountNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_AccountNo DEFAULT (N''),
        Ifsc             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vendors_Ifsc DEFAULT (N''),
        Documents        NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Vendors_Documents DEFAULT (N'[]'),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Vendors_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Vendors PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Vendors_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Vendors.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Vendors_TenantId_Code' AND object_id = OBJECT_ID(N'dbo.Vendors'))
    CREATE UNIQUE INDEX IX_Vendors_TenantId_Code ON dbo.Vendors (TenantId, Code) WHERE Code <> N'';
GO

IF OBJECT_ID(N'dbo.Vehicles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vehicles
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        RegNo            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_RegNo DEFAULT (N''),
        Type             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_Type DEFAULT (N''),
        Make             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_Make DEFAULT (N''),
        Model            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_Model DEFAULT (N''),
        Year             INT            NOT NULL CONSTRAINT DF_Vehicles_Year DEFAULT (0),
        Ownership        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_Ownership DEFAULT (N''),
        CapacityTon      DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vehicles_CapacityTon DEFAULT (0),
        FuelType         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_FuelType DEFAULT (N''),
        Kmpl             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vehicles_Kmpl DEFAULT (0),
        Odometer         DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vehicles_Odometer DEFAULT (0),
        ChassisNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_ChassisNo DEFAULT (N''),
        EngineNo         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_EngineNo DEFAULT (N''),
        GpsId            NVARCHAR(50)   NOT NULL CONSTRAINT DF_Vehicles_GpsId DEFAULT (N''),
        FastagId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Vehicles_FastagId DEFAULT (N''),
        DriverId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Vehicles_DriverId DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_Status DEFAULT (N''),
        InsuranceNo      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_InsuranceNo DEFAULT (N''),
        InsuranceExpiry  DATE           NULL,
        FitnessExpiry    DATE           NULL,
        PermitType       NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vehicles_PermitType DEFAULT (N''),
        PermitExpiry     DATE           NULL,
        PucExpiry        DATE           NULL,
        RoadTaxExpiry    DATE           NULL,
        NextServiceKm    DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vehicles_NextServiceKm DEFAULT (0),
        Documents        NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Vehicles_Documents DEFAULT (N'[]'),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Vehicles_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Vehicles PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Vehicles_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Vehicles.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Vehicles_TenantId_RegNo' AND object_id = OBJECT_ID(N'dbo.Vehicles'))
    CREATE UNIQUE INDEX IX_Vehicles_TenantId_RegNo ON dbo.Vehicles (TenantId, RegNo) WHERE RegNo <> N'';
GO

IF OBJECT_ID(N'dbo.Drivers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Drivers
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Code             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_Code DEFAULT (N''),
        Name             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_Name DEFAULT (N''),
        Phone            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_Phone DEFAULT (N''),
        AltPhone         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_AltPhone DEFAULT (N''),
        Address          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Drivers_Address DEFAULT (N''),
        City             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_City DEFAULT (N''),
        State            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_State DEFAULT (N''),
        LicenceNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_LicenceNo DEFAULT (N''),
        LicenceType      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_LicenceType DEFAULT (N''),
        LicenceExpiry    DATE           NULL,
        AadhaarLast4     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_AadhaarLast4 DEFAULT (N''),
        JoinDate         DATE           NULL,
        Salary           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Drivers_Salary DEFAULT (0),
        BhattaPerDay     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Drivers_BhattaPerDay DEFAULT (0),
        BankName         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_BankName DEFAULT (N''),
        AccountNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_AccountNo DEFAULT (N''),
        Ifsc             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_Ifsc DEFAULT (N''),
        EmergencyName    NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_EmergencyName DEFAULT (N''),
        EmergencyPhone   NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_EmergencyPhone DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Drivers_Status DEFAULT (N''),
        Documents        NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Drivers_Documents DEFAULT (N'[]'),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Drivers_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Drivers PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Drivers_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Drivers.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Drivers_TenantId_Code' AND object_id = OBJECT_ID(N'dbo.Drivers'))
    CREATE UNIQUE INDEX IX_Drivers_TenantId_Code ON dbo.Drivers (TenantId, Code) WHERE Code <> N'';
GO

IF OBJECT_ID(N'dbo.Routes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Routes
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Code             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Routes_Code DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Routes_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Routes_ToCity DEFAULT (N''),
        Via              NVARCHAR(500)  NOT NULL CONSTRAINT DF_Routes_Via DEFAULT (N''),
        DistanceKm       DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Routes_DistanceKm DEFAULT (0),
        TransitDays      INT            NOT NULL CONSTRAINT DF_Routes_TransitDays DEFAULT (0),
        TollEstimate     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Routes_TollEstimate DEFAULT (0),
        DieselLitres     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Routes_DieselLitres DEFAULT (0),
        DriverAdvance    DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Routes_DriverAdvance DEFAULT (0),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Routes_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Routes_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Routes PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Routes_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Routes.';
END
GO

IF OBJECT_ID(N'dbo.Materials', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Materials
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Code             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Materials_Code DEFAULT (N''),
        Name             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Materials_Name DEFAULT (N''),
        Hsn              NVARCHAR(200)  NOT NULL CONSTRAINT DF_Materials_Hsn DEFAULT (N''),
        Packing          NVARCHAR(200)  NOT NULL CONSTRAINT DF_Materials_Packing DEFAULT (N''),
        Handling         NVARCHAR(500)  NOT NULL CONSTRAINT DF_Materials_Handling DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Materials_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Materials_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Materials PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Materials_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Materials.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Materials_TenantId_Code' AND object_id = OBJECT_ID(N'dbo.Materials'))
    CREATE UNIQUE INDEX IX_Materials_TenantId_Code ON dbo.Materials (TenantId, Code) WHERE Code <> N'';
GO

IF OBJECT_ID(N'dbo.RateContracts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RateContracts
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        ContractNo       NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_ContractNo DEFAULT (N''),
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_RateContracts_CustomerId DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_ToCity DEFAULT (N''),
        VehicleType      NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_VehicleType DEFAULT (N''),
        Basis            NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_Basis DEFAULT (N''),
        Rate             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_RateContracts_Rate DEFAULT (0),
        MinWeightTon     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_RateContracts_MinWeightTon DEFAULT (0),
        LoadingCharge    DECIMAL(18,4)  NOT NULL CONSTRAINT DF_RateContracts_LoadingCharge DEFAULT (0),
        UnloadingCharge  DECIMAL(18,4)  NOT NULL CONSTRAINT DF_RateContracts_UnloadingCharge DEFAULT (0),
        DetentionPerDay  DECIMAL(18,4)  NOT NULL CONSTRAINT DF_RateContracts_DetentionPerDay DEFAULT (0),
        FreeDays         INT            NOT NULL CONSTRAINT DF_RateContracts_FreeDays DEFAULT (0),
        ValidFrom        DATE           NULL,
        ValidTo          DATE           NULL,
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_RateContracts_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_RateContracts_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RateContracts PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_RateContracts_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table RateContracts.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RateContracts_TenantId_ContractNo' AND object_id = OBJECT_ID(N'dbo.RateContracts'))
    CREATE UNIQUE INDEX IX_RateContracts_TenantId_ContractNo ON dbo.RateContracts (TenantId, ContractNo) WHERE ContractNo <> N'';
GO

IF OBJECT_ID(N'dbo.Quotations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Quotations
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        QuoteNo          NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_QuoteNo DEFAULT (N''),
        Date             DATE           NULL,
        ValidTill        DATE           NULL,
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_Quotations_CustomerId DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_ToCity DEFAULT (N''),
        VehicleType      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_VehicleType DEFAULT (N''),
        Material         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_Material DEFAULT (N''),
        WeightTon        DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Quotations_WeightTon DEFAULT (0),
        Basis            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_Basis DEFAULT (N''),
        Rate             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Quotations_Rate DEFAULT (0),
        OtherCharges     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Quotations_OtherCharges DEFAULT (0),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Quotations_Status DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Quotations_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Quotations_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Quotations PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Quotations_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Quotations.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Quotations_TenantId_QuoteNo' AND object_id = OBJECT_ID(N'dbo.Quotations'))
    CREATE UNIQUE INDEX IX_Quotations_TenantId_QuoteNo ON dbo.Quotations (TenantId, QuoteNo) WHERE QuoteNo <> N'';
GO

IF OBJECT_ID(N'dbo.Bookings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bookings
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        BookingNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_BookingNo DEFAULT (N''),
        Date             DATE           NULL,
        BranchId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Bookings_BranchId DEFAULT (N''),
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_Bookings_CustomerId DEFAULT (N''),
        ConsignorId      NVARCHAR(50)   NOT NULL CONSTRAINT DF_Bookings_ConsignorId DEFAULT (N''),
        ConsigneeId      NVARCHAR(50)   NOT NULL CONSTRAINT DF_Bookings_ConsigneeId DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_ToCity DEFAULT (N''),
        PickupAddress    NVARCHAR(500)  NOT NULL CONSTRAINT DF_Bookings_PickupAddress DEFAULT (N''),
        DeliveryAddress  NVARCHAR(500)  NOT NULL CONSTRAINT DF_Bookings_DeliveryAddress DEFAULT (N''),
        PickupDate       DATE           NULL,
        DeliveryDate     DATE           NULL,
        VehicleType      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_VehicleType DEFAULT (N''),
        Material         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_Material DEFAULT (N''),
        Packages         INT            NOT NULL CONSTRAINT DF_Bookings_Packages DEFAULT (0),
        WeightTon        DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Bookings_WeightTon DEFAULT (0),
        Basis            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_Basis DEFAULT (N''),
        Rate             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Bookings_Rate DEFAULT (0),
        Freight          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Bookings_Freight DEFAULT (0),
        FreightTerms     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_FreightTerms DEFAULT (N''),
        CustomerRef      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_CustomerRef DEFAULT (N''),
        QuotationId      NVARCHAR(50)   NOT NULL CONSTRAINT DF_Bookings_QuotationId DEFAULT (N''),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Bookings_Status DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Bookings_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Bookings_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Bookings PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Bookings_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Bookings.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bookings_TenantId_BookingNo' AND object_id = OBJECT_ID(N'dbo.Bookings'))
    CREATE UNIQUE INDEX IX_Bookings_TenantId_BookingNo ON dbo.Bookings (TenantId, BookingNo) WHERE BookingNo <> N'';
GO

IF OBJECT_ID(N'dbo.LorryReceipts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LorryReceipts
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        LrNo             NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_LrNo DEFAULT (N''),
        Date             DATE           NULL,
        BranchId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_BranchId DEFAULT (N''),
        BookingId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_BookingId DEFAULT (N''),
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_CustomerId DEFAULT (N''),
        ConsignorId      NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_ConsignorId DEFAULT (N''),
        ConsigneeId      NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_ConsigneeId DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_ToCity DEFAULT (N''),
        PickupAddress    NVARCHAR(500)  NOT NULL CONSTRAINT DF_LorryReceipts_PickupAddress DEFAULT (N''),
        DeliveryAddress  NVARCHAR(500)  NOT NULL CONSTRAINT DF_LorryReceipts_DeliveryAddress DEFAULT (N''),
        FreightTerms     NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_FreightTerms DEFAULT (N''),
        DeliveryType     NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_DeliveryType DEFAULT (N''),
        RiskType         NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_RiskType DEFAULT (N''),
        Items            NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_LorryReceipts_Items DEFAULT (N'[]'),
        InvoiceNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_InvoiceNo DEFAULT (N''),
        InvoiceDate      DATE           NULL,
        InvoiceValue     DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_InvoiceValue DEFAULT (0),
        EwayBill         NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_EwayBill DEFAULT (N''),
        EwayExpiry       DATE           NULL,
        Freight          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_Freight DEFAULT (0),
        Loading          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_Loading DEFAULT (0),
        Unloading        DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_Unloading DEFAULT (0),
        Detention        DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_Detention DEFAULT (0),
        Docket           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_LorryReceipts_Docket DEFAULT (0),
        TripId           NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_TripId DEFAULT (N''),
        BillId           NVARCHAR(50)   NOT NULL CONSTRAINT DF_LorryReceipts_BillId DEFAULT (N''),
        Pod              NVARCHAR(MAX)  NULL,
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_LorryReceipts_Status DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_LorryReceipts_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_LorryReceipts_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_LorryReceipts PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_LorryReceipts_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table LorryReceipts.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LorryReceipts_TenantId_LrNo' AND object_id = OBJECT_ID(N'dbo.LorryReceipts'))
    CREATE UNIQUE INDEX IX_LorryReceipts_TenantId_LrNo ON dbo.LorryReceipts (TenantId, LrNo) WHERE LrNo <> N'';
GO

IF OBJECT_ID(N'dbo.Trips', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Trips
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        TripNo           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_TripNo DEFAULT (N''),
        Date             DATE           NULL,
        BranchId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Trips_BranchId DEFAULT (N''),
        LrIds            NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Trips_LrIds DEFAULT (N'[]'),
        VehicleMode      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_VehicleMode DEFAULT (N''),
        VehicleId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_Trips_VehicleId DEFAULT (N''),
        VehicleNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_VehicleNo DEFAULT (N''),
        VendorId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Trips_VendorId DEFAULT (N''),
        DriverId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Trips_DriverId DEFAULT (N''),
        DriverName       NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_DriverName DEFAULT (N''),
        DriverPhone      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_DriverPhone DEFAULT (N''),
        FromCity         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_FromCity DEFAULT (N''),
        ToCity           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_ToCity DEFAULT (N''),
        DistanceKm       DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Trips_DistanceKm DEFAULT (0),
        StartKm          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Trips_StartKm DEFAULT (0),
        EndKm            DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Trips_EndKm DEFAULT (0),
        EtaDate          DATE           NULL,
        HireAmount       DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Trips_HireAmount DEFAULT (0),
        Advances         NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Trips_Advances DEFAULT (N'[]'),
        Expenses         NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Trips_Expenses DEFAULT (N'[]'),
        Events           NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Trips_Events DEFAULT (N'[]'),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Trips_Status DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Trips_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Trips_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Trips PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Trips_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Trips.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Trips_TenantId_TripNo' AND object_id = OBJECT_ID(N'dbo.Trips'))
    CREATE UNIQUE INDEX IX_Trips_TenantId_TripNo ON dbo.Trips (TenantId, TripNo) WHERE TripNo <> N'';
GO

IF OBJECT_ID(N'dbo.FuelLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FuelLogs
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        SlipNo           NVARCHAR(200)  NOT NULL CONSTRAINT DF_FuelLogs_SlipNo DEFAULT (N''),
        Date             DATE           NULL,
        VehicleId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_FuelLogs_VehicleId DEFAULT (N''),
        DriverId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_FuelLogs_DriverId DEFAULT (N''),
        TripId           NVARCHAR(50)   NOT NULL CONSTRAINT DF_FuelLogs_TripId DEFAULT (N''),
        Pump             NVARCHAR(200)  NOT NULL CONSTRAINT DF_FuelLogs_Pump DEFAULT (N''),
        City             NVARCHAR(200)  NOT NULL CONSTRAINT DF_FuelLogs_City DEFAULT (N''),
        Litres           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_FuelLogs_Litres DEFAULT (0),
        Rate             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_FuelLogs_Rate DEFAULT (0),
        Amount           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_FuelLogs_Amount DEFAULT (0),
        Odometer         DECIMAL(18,4)  NOT NULL CONSTRAINT DF_FuelLogs_Odometer DEFAULT (0),
        PaidBy           NVARCHAR(200)  NOT NULL CONSTRAINT DF_FuelLogs_PaidBy DEFAULT (N''),
        BillNo           NVARCHAR(200)  NOT NULL CONSTRAINT DF_FuelLogs_BillNo DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_FuelLogs_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_FuelLogs PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_FuelLogs_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table FuelLogs.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FuelLogs_TenantId_SlipNo' AND object_id = OBJECT_ID(N'dbo.FuelLogs'))
    CREATE UNIQUE INDEX IX_FuelLogs_TenantId_SlipNo ON dbo.FuelLogs (TenantId, SlipNo) WHERE SlipNo <> N'';
GO

IF OBJECT_ID(N'dbo.MaintenanceJobs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MaintenanceJobs
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        JobNo            NVARCHAR(200)  NOT NULL CONSTRAINT DF_MaintenanceJobs_JobNo DEFAULT (N''),
        Date             DATE           NULL,
        VehicleId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_MaintenanceJobs_VehicleId DEFAULT (N''),
        JobType          NVARCHAR(200)  NOT NULL CONSTRAINT DF_MaintenanceJobs_JobType DEFAULT (N''),
        Workshop         NVARCHAR(200)  NOT NULL CONSTRAINT DF_MaintenanceJobs_Workshop DEFAULT (N''),
        Odometer         DECIMAL(18,4)  NOT NULL CONSTRAINT DF_MaintenanceJobs_Odometer DEFAULT (0),
        Description      NVARCHAR(500)  NOT NULL CONSTRAINT DF_MaintenanceJobs_Description DEFAULT (N''),
        PartsCost        DECIMAL(18,4)  NOT NULL CONSTRAINT DF_MaintenanceJobs_PartsCost DEFAULT (0),
        LabourCost       DECIMAL(18,4)  NOT NULL CONSTRAINT DF_MaintenanceJobs_LabourCost DEFAULT (0),
        BillNo           NVARCHAR(200)  NOT NULL CONSTRAINT DF_MaintenanceJobs_BillNo DEFAULT (N''),
        CompletedOn      DATE           NULL,
        NextServiceKm    DECIMAL(18,4)  NOT NULL CONSTRAINT DF_MaintenanceJobs_NextServiceKm DEFAULT (0),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_MaintenanceJobs_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_MaintenanceJobs_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MaintenanceJobs PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_MaintenanceJobs_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table MaintenanceJobs.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceJobs_TenantId_JobNo' AND object_id = OBJECT_ID(N'dbo.MaintenanceJobs'))
    CREATE UNIQUE INDEX IX_MaintenanceJobs_TenantId_JobNo ON dbo.MaintenanceJobs (TenantId, JobNo) WHERE JobNo <> N'';
GO

IF OBJECT_ID(N'dbo.Tyres', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tyres
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        SerialNo         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_SerialNo DEFAULT (N''),
        Brand            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_Brand DEFAULT (N''),
        Size             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_Size DEFAULT (N''),
        TyreType         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_TyreType DEFAULT (N''),
        VehicleId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_Tyres_VehicleId DEFAULT (N''),
        Position         NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_Position DEFAULT (N''),
        FitDate          DATE           NULL,
        FitKm            DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Tyres_FitKm DEFAULT (0),
        ExpectedLifeKm   DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Tyres_ExpectedLifeKm DEFAULT (0),
        Cost             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Tyres_Cost DEFAULT (0),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_Tyres_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Tyres_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Tyres PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Tyres_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Tyres.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tyres_TenantId_SerialNo' AND object_id = OBJECT_ID(N'dbo.Tyres'))
    CREATE UNIQUE INDEX IX_Tyres_TenantId_SerialNo ON dbo.Tyres (TenantId, SerialNo) WHERE SerialNo <> N'';
GO

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Invoices
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        InvoiceNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Invoices_InvoiceNo DEFAULT (N''),
        Date             DATE           NULL,
        DueDate          DATE           NULL,
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_Invoices_CustomerId DEFAULT (N''),
        BranchId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Invoices_BranchId DEFAULT (N''),
        Lines            NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Invoices_Lines DEFAULT (N'[]'),
        Taxable          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_Taxable DEFAULT (0),
        GstMechanism     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Invoices_GstMechanism DEFAULT (N''),
        GstPct           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_GstPct DEFAULT (0),
        Cgst             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_Cgst DEFAULT (0),
        Sgst             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_Sgst DEFAULT (0),
        Igst             DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_Igst DEFAULT (0),
        Total            DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Invoices_Total DEFAULT (0),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Invoices_Remarks DEFAULT (N''),
        Cancelled        BIT            NOT NULL CONSTRAINT DF_Invoices_Cancelled DEFAULT (0),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Invoices_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Invoices PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Invoices_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Invoices.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_TenantId_InvoiceNo' AND object_id = OBJECT_ID(N'dbo.Invoices'))
    CREATE UNIQUE INDEX IX_Invoices_TenantId_InvoiceNo ON dbo.Invoices (TenantId, InvoiceNo) WHERE InvoiceNo <> N'';
GO

IF OBJECT_ID(N'dbo.Receipts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Receipts
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        ReceiptNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Receipts_ReceiptNo DEFAULT (N''),
        Date             DATE           NULL,
        CustomerId       NVARCHAR(50)   NOT NULL CONSTRAINT DF_Receipts_CustomerId DEFAULT (N''),
        Mode             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Receipts_Mode DEFAULT (N''),
        RefNo            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Receipts_RefNo DEFAULT (N''),
        Allocations      NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_Receipts_Allocations DEFAULT (N'[]'),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Receipts_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Receipts_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Receipts PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Receipts_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Receipts.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Receipts_TenantId_ReceiptNo' AND object_id = OBJECT_ID(N'dbo.Receipts'))
    CREATE UNIQUE INDEX IX_Receipts_TenantId_ReceiptNo ON dbo.Receipts (TenantId, ReceiptNo) WHERE ReceiptNo <> N'';
GO

IF OBJECT_ID(N'dbo.VendorPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VendorPayments
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        PaymentNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_VendorPayments_PaymentNo DEFAULT (N''),
        Date             DATE           NULL,
        VendorId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_VendorPayments_VendorId DEFAULT (N''),
        TripId           NVARCHAR(50)   NOT NULL CONSTRAINT DF_VendorPayments_TripId DEFAULT (N''),
        Amount           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_VendorPayments_Amount DEFAULT (0),
        Tds              DECIMAL(18,4)  NOT NULL CONSTRAINT DF_VendorPayments_Tds DEFAULT (0),
        Mode             NVARCHAR(200)  NOT NULL CONSTRAINT DF_VendorPayments_Mode DEFAULT (N''),
        RefNo            NVARCHAR(200)  NOT NULL CONSTRAINT DF_VendorPayments_RefNo DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_VendorPayments_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_VendorPayments PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_VendorPayments_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table VendorPayments.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_VendorPayments_TenantId_PaymentNo' AND object_id = OBJECT_ID(N'dbo.VendorPayments'))
    CREATE UNIQUE INDEX IX_VendorPayments_TenantId_PaymentNo ON dbo.VendorPayments (TenantId, PaymentNo) WHERE PaymentNo <> N'';
GO

IF OBJECT_ID(N'dbo.Settlements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Settlements
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        SettlementNo     NVARCHAR(200)  NOT NULL CONSTRAINT DF_Settlements_SettlementNo DEFAULT (N''),
        Date             DATE           NULL,
        TripId           NVARCHAR(50)   NOT NULL CONSTRAINT DF_Settlements_TripId DEFAULT (N''),
        DriverId         NVARCHAR(50)   NOT NULL CONSTRAINT DF_Settlements_DriverId DEFAULT (N''),
        Advance          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Settlements_Advance DEFAULT (0),
        Expenses         DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Settlements_Expenses DEFAULT (0),
        Balance          DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Settlements_Balance DEFAULT (0),
        Mode             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Settlements_Mode DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Settlements_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Settlements_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Settlements PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Settlements_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Settlements.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Settlements_TenantId_SettlementNo' AND object_id = OBJECT_ID(N'dbo.Settlements'))
    CREATE UNIQUE INDEX IX_Settlements_TenantId_SettlementNo ON dbo.Settlements (TenantId, SettlementNo) WHERE SettlementNo <> N'';
GO

IF OBJECT_ID(N'dbo.Vouchers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vouchers
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        VoucherNo        NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_VoucherNo DEFAULT (N''),
        Date             DATE           NULL,
        Type             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_Type DEFAULT (N''),
        Head             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_Head DEFAULT (N''),
        Amount           DECIMAL(18,4)  NOT NULL CONSTRAINT DF_Vouchers_Amount DEFAULT (0),
        Mode             NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_Mode DEFAULT (N''),
        Party            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_Party DEFAULT (N''),
        VehicleId        NVARCHAR(50)   NOT NULL CONSTRAINT DF_Vouchers_VehicleId DEFAULT (N''),
        RefNo            NVARCHAR(200)  NOT NULL CONSTRAINT DF_Vouchers_RefNo DEFAULT (N''),
        Remarks          NVARCHAR(500)  NOT NULL CONSTRAINT DF_Vouchers_Remarks DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_Vouchers_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Vouchers PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_Vouchers_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table Vouchers.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Vouchers_TenantId_VoucherNo' AND object_id = OBJECT_ID(N'dbo.Vouchers'))
    CREATE UNIQUE INDEX IX_Vouchers_TenantId_VoucherNo ON dbo.Vouchers (TenantId, VoucherNo) WHERE VoucherNo <> N'';
GO

-- Roles & Permissions screen. Permissions is a JSON array of menu routes: ["/sales/bookings","/sales/lr"].
-- The standard roles (Admin, Dispatcher, Accountant, Driver) need no row here.
IF OBJECT_ID(N'dbo.TenantRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantRoles
    (
        TenantId         INT            NOT NULL,
        Id               NVARCHAR(50)   NOT NULL,
        Name             NVARCHAR(200)  NOT NULL CONSTRAINT DF_TenantRoles_Name DEFAULT (N''),
        Description      NVARCHAR(500)  NOT NULL CONSTRAINT DF_TenantRoles_Description DEFAULT (N''),
        Permissions      NVARCHAR(MAX)  NOT NULL CONSTRAINT DF_TenantRoles_Permissions DEFAULT (N'[]'),
        Status           NVARCHAR(200)  NOT NULL CONSTRAINT DF_TenantRoles_Status DEFAULT (N''),
        CreatedDate      DATETIME2      NOT NULL CONSTRAINT DF_TenantRoles_CreatedDate DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TenantRoles PRIMARY KEY (TenantId, Id),
        CONSTRAINT FK_TenantRoles_Tenants_TenantId FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (TenantId)
    );
    PRINT N'Created table TenantRoles.';
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TenantRoles_TenantId_Name' AND object_id = OBJECT_ID(N'dbo.TenantRoles'))
    CREATE UNIQUE INDEX IX_TenantRoles_TenantId_Name ON dbo.TenantRoles (TenantId, Name) WHERE Name <> N'';
GO

/* ---------- 6. Stored procedures -------------------------------------------- */

/*
    usp_Branch_CreateHeadOffice
    Called once when a company registers: makes its "Head Office" branch from the company's own
    address and returns the new BranchId.
*/
IF OBJECT_ID(N'dbo.usp_Branch_CreateHeadOffice', N'P') IS NULL
    EXEC (N'CREATE PROCEDURE dbo.usp_Branch_CreateHeadOffice AS RETURN 0;');
GO
ALTER PROCEDURE dbo.usp_Branch_CreateHeadOffice
    @TenantId INT,
    @PublicId NVARCHAR(50),
    @Manager  NVARCHAR(150) = NULL,
    @Phone    NVARCHAR(20)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.BranchMaster
        (TenantId, PublicId, BranchName, BranchCode, BranchType, BranchEmail, BranchPhone,
         BranchAddress, BranchCity, BranchState, BranchPincode, Gstin, Manager, IsActive, CreatedDate)
    SELECT
        t.TenantId, @PublicId, N'Head Office', N'HO', N'Head Office', t.Email, COALESCE(@Phone, t.Phone),
        t.Address, t.City, t.State, t.Pincode, t.GstNumber, @Manager, 1, SYSUTCDATETIME()
    FROM dbo.Tenants t
    WHERE t.TenantId = @TenantId;

    IF @@ROWCOUNT = 0
    BEGIN
        RAISERROR(N'Company not found.', 16, 1);
        RETURN;
    END

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Value];
END
GO

/*
    usp_AlertRead_Replace
    The UI sends the complete list of alert ids a user has read (a JSON array of text).
    Ids no longer in the list are removed, new ones are added, and the stored list is returned.
*/
IF OBJECT_ID(N'dbo.usp_AlertRead_Replace', N'P') IS NULL
    EXEC (N'CREATE PROCEDURE dbo.usp_AlertRead_Replace AS RETURN 0;');
GO
ALTER PROCEDURE dbo.usp_AlertRead_Replace
    @TenantId INT,
    @UserId   NVARCHAR(450),
    @AlertIds NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Ids TABLE (AlertId NVARCHAR(200) NOT NULL PRIMARY KEY);

    INSERT INTO @Ids (AlertId)
    SELECT DISTINCT CAST(j.[value] AS NVARCHAR(200))
    FROM OPENJSON(@AlertIds) j
    WHERE j.[type] = 1                       -- text values only
      AND LEN(j.[value]) BETWEEN 1 AND 200;

    BEGIN TRANSACTION;

        DELETE ar
        FROM dbo.AlertReads ar
        WHERE ar.UserId = @UserId
          AND NOT EXISTS (SELECT 1 FROM @Ids i WHERE i.AlertId = ar.AlertId);

        INSERT INTO dbo.AlertReads (TenantId, UserId, AlertId)
        SELECT @TenantId, @UserId, i.AlertId
        FROM @Ids i
        WHERE NOT EXISTS (SELECT 1 FROM dbo.AlertReads ar WHERE ar.UserId = @UserId AND ar.AlertId = i.AlertId);

    COMMIT TRANSACTION;

    SELECT ar.AlertId AS [Value]
    FROM dbo.AlertReads ar
    WHERE ar.UserId = @UserId
    ORDER BY ar.AlertId;
END
GO

/*
    usp_Erp_RecordUsage
    Called before a record is deleted. Looks through every table of the same company that can refer
    to the record and returns ONE row with the reason it cannot be deleted, or NO row when it is free.

    @Resource is the API path of the record: customers, vendors, vehicles, drivers, branches,
    quotations, bookings, lorry-receipts, trips, invoices, roles. Other resources are never referred to.
*/
IF OBJECT_ID(N'dbo.usp_Erp_RecordUsage', N'P') IS NULL
    EXEC (N'CREATE PROCEDURE dbo.usp_Erp_RecordUsage AS RETURN 0;');
GO
ALTER PROCEDURE dbo.usp_Erp_RecordUsage
    @TenantId INT,
    @Resource NVARCHAR(50),
    @Id       NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Uses TABLE (Seq INT IDENTITY(1,1) PRIMARY KEY, What NVARCHAR(50) NOT NULL, Total INT NOT NULL);

    IF @Resource = N'customers'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'bookings', COUNT(*) FROM dbo.Bookings WHERE TenantId = @TenantId AND @Id IN (CustomerId, ConsignorId, ConsigneeId);
        INSERT INTO @Uses (What, Total) SELECT N'LRs', COUNT(*) FROM dbo.LorryReceipts WHERE TenantId = @TenantId AND @Id IN (CustomerId, ConsignorId, ConsigneeId);
        INSERT INTO @Uses (What, Total) SELECT N'invoices', COUNT(*) FROM dbo.Invoices WHERE TenantId = @TenantId AND CustomerId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'receipts', COUNT(*) FROM dbo.Receipts WHERE TenantId = @TenantId AND CustomerId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'quotations', COUNT(*) FROM dbo.Quotations WHERE TenantId = @TenantId AND CustomerId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'rate contracts', COUNT(*) FROM dbo.RateContracts WHERE TenantId = @TenantId AND CustomerId = @Id;
    END
    ELSE IF @Resource = N'vendors'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'trips', COUNT(*) FROM dbo.Trips WHERE TenantId = @TenantId AND VendorId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'transporter payments', COUNT(*) FROM dbo.VendorPayments WHERE TenantId = @TenantId AND VendorId = @Id;
    END
    ELSE IF @Resource = N'vehicles'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'trips', COUNT(*) FROM dbo.Trips WHERE TenantId = @TenantId AND VehicleId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'fuel entries', COUNT(*) FROM dbo.FuelLogs WHERE TenantId = @TenantId AND VehicleId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'job cards', COUNT(*) FROM dbo.MaintenanceJobs WHERE TenantId = @TenantId AND VehicleId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'tyres', COUNT(*) FROM dbo.Tyres WHERE TenantId = @TenantId AND VehicleId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'vouchers', COUNT(*) FROM dbo.Vouchers WHERE TenantId = @TenantId AND VehicleId = @Id;
    END
    ELSE IF @Resource = N'drivers'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'trips', COUNT(*) FROM dbo.Trips WHERE TenantId = @TenantId AND DriverId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'fuel entries', COUNT(*) FROM dbo.FuelLogs WHERE TenantId = @TenantId AND DriverId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'driver settlements', COUNT(*) FROM dbo.Settlements WHERE TenantId = @TenantId AND DriverId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'vehicles', COUNT(*) FROM dbo.Vehicles WHERE TenantId = @TenantId AND DriverId = @Id;
    END
    ELSE IF @Resource = N'branches'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'bookings', COUNT(*) FROM dbo.Bookings WHERE TenantId = @TenantId AND BranchId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'LRs', COUNT(*) FROM dbo.LorryReceipts WHERE TenantId = @TenantId AND BranchId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'trips', COUNT(*) FROM dbo.Trips WHERE TenantId = @TenantId AND BranchId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'invoices', COUNT(*) FROM dbo.Invoices WHERE TenantId = @TenantId AND BranchId = @Id;
        INSERT INTO @Uses (What, Total)
            SELECT N'users', COUNT(*)
            FROM dbo.AspNetUsers u
            JOIN dbo.BranchMaster b ON b.BranchId = u.BranchId
            WHERE b.TenantId = @TenantId AND b.PublicId = @Id;
    END
    ELSE IF @Resource = N'quotations'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'bookings', COUNT(*) FROM dbo.Bookings WHERE TenantId = @TenantId AND QuotationId = @Id;
    END
    ELSE IF @Resource = N'bookings'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'LRs', COUNT(*) FROM dbo.LorryReceipts WHERE TenantId = @TenantId AND BookingId = @Id;
    END
    ELSE IF @Resource = N'lorry-receipts'
    BEGIN
        -- A trip keeps the ids of its LRs in a JSON array: ["LRS-1","LRS-2"].
        INSERT INTO @Uses (What, Total)
            SELECT N'trips', COUNT(*)
            FROM dbo.Trips t
            WHERE t.TenantId = @TenantId
              AND EXISTS (SELECT 1 FROM OPENJSON(t.LrIds) j WHERE j.[value] = @Id);

        -- An invoice keeps its lines in JSON: [{"lrId":"LRS-1", ...}].
        INSERT INTO @Uses (What, Total)
            SELECT N'invoices', COUNT(*)
            FROM dbo.Invoices i
            WHERE i.TenantId = @TenantId AND i.Cancelled = 0
              AND EXISTS (SELECT 1 FROM OPENJSON(i.Lines) WITH (lrId NVARCHAR(50) '$.lrId') l WHERE l.lrId = @Id);
    END
    ELSE IF @Resource = N'trips'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'LRs', COUNT(*) FROM dbo.LorryReceipts WHERE TenantId = @TenantId AND TripId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'fuel entries', COUNT(*) FROM dbo.FuelLogs WHERE TenantId = @TenantId AND TripId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'transporter payments', COUNT(*) FROM dbo.VendorPayments WHERE TenantId = @TenantId AND TripId = @Id;
        INSERT INTO @Uses (What, Total) SELECT N'driver settlements', COUNT(*) FROM dbo.Settlements WHERE TenantId = @TenantId AND TripId = @Id;
    END
    ELSE IF @Resource = N'invoices'
    BEGIN
        INSERT INTO @Uses (What, Total) SELECT N'LRs', COUNT(*) FROM dbo.LorryReceipts WHERE TenantId = @TenantId AND BillId = @Id;

        -- A receipt keeps the invoices it pays in JSON: [{"invoiceId":"INV-1", ...}].
        INSERT INTO @Uses (What, Total)
            SELECT N'receipts', COUNT(*)
            FROM dbo.Receipts r
            WHERE r.TenantId = @TenantId
              AND EXISTS (SELECT 1 FROM OPENJSON(r.Allocations) WITH (invoiceId NVARCHAR(50) '$.invoiceId') a WHERE a.invoiceId = @Id);
    END

    ELSE IF @Resource = N'roles'
    BEGIN
        -- Users carry the role by name. The company's own version of a standard role can always be
        -- deleted: its users simply go back to the standard menus.
        INSERT INTO @Uses (What, Total)
            SELECT N'users', COUNT(*)
            FROM dbo.TenantRoles r
            JOIN dbo.AspNetUsers u ON u.TenantId = r.TenantId AND u.RoleName = r.Name
            WHERE r.TenantId = @TenantId AND r.Id = @Id
              AND r.Name NOT IN (N'Admin', N'Dispatcher', N'Accountant', N'Driver');
    END

    -- "bookings (2), LRs (1)"  (FOR XML PATH keeps this working on SQL Server 2016, which has no STRING_AGG)
    DECLARE @List NVARCHAR(400) = STUFF((
        SELECT N', ' + What + N' (' + CAST(Total AS NVARCHAR(10)) + N')'
        FROM @Uses
        WHERE Total > 0
        ORDER BY Seq
        FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(400)'), 1, 2, N'');

    IF @List IS NOT NULL
        SELECT N'Cannot delete: it is still used in ' + @List + N'. Remove those first, or mark it Inactive instead.' AS [Value];
END
GO

SET NOEXEC OFF;
GO
PRINT N'003_TmsErp.sql finished.';
GO
