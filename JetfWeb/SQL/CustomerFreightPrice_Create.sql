-- 在 jetf 資料庫執行。部署新版本前建立客戶運價（應收費用）、作業服務費、代收手續費、櫃務費資料表及權限，可重複執行。
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.CustomerFreightPrice', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerFreightPrice
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_CustomerFreightPrice PRIMARY KEY,
        CustType NVARCHAR(10) NOT NULL,
        CustCode NVARCHAR(20) NOT NULL,
        Supplier INT NOT NULL,
        JobType INT NOT NULL,
        BillingType INT NOT NULL,
        WeightRounding INT NOT NULL,
        WeightDecimals INT NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL,
        CONSTRAINT UQ_CustomerFreightPrice_Key
            UNIQUE (CustType, CustCode, Supplier, JobType, StartDate, EndDate)
    );
END;

IF OBJECT_ID(N'dbo.CustomerFreightPriceDetail', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerFreightPriceDetail
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_CustomerFreightPriceDetail PRIMARY KEY,
        CustomerFreightPriceId INT NOT NULL
            CONSTRAINT FK_CustomerFreightPriceDetail_CustomerFreightPrice
            REFERENCES dbo.CustomerFreightPrice (Id),
        Area INT NULL,
        WeightFrom DECIMAL(18, 2) NOT NULL,
        WeightTo DECIMAL(18, 2) NOT NULL,
        ExtraWeightFrom DECIMAL(18, 2) NOT NULL,
        BaseFee DECIMAL(18, 2) NOT NULL,
        ExtraWeightUnit DECIMAL(18, 2) NOT NULL,
        ExtraFee DECIMAL(18, 2) NOT NULL
    );

    CREATE INDEX IX_CustomerFreightPriceDetail_CustomerFreightPriceId
        ON dbo.CustomerFreightPriceDetail (CustomerFreightPriceId);
END;

IF OBJECT_ID(N'dbo.CustomerServiceFee', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerServiceFee
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_CustomerServiceFee PRIMARY KEY,
        CustType NVARCHAR(10) NOT NULL,
        CustCode NVARCHAR(20) NOT NULL,
        Rate DECIMAL(5, 2) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL,
        CONSTRAINT UQ_CustomerServiceFee_Key UNIQUE (CustType, CustCode, StartDate)
    );
END;

IF OBJECT_ID(N'dbo.CustomerCodFee', N'U') IS NULL
BEGIN
    -- 代收貨款 BaseAmount 元內收 BaseFee 元，每加 ExtraAmount 元另加 ExtraFee 元，不滿一次也算一次。
    CREATE TABLE dbo.CustomerCodFee
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_CustomerCodFee PRIMARY KEY,
        CustType NVARCHAR(10) NOT NULL,
        CustCode NVARCHAR(20) NOT NULL,
        BaseAmount DECIMAL(18, 2) NOT NULL,
        BaseFee DECIMAL(18, 2) NOT NULL,
        ExtraAmount DECIMAL(18, 2) NOT NULL,
        ExtraFee DECIMAL(18, 2) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL,
        CONSTRAINT UQ_CustomerCodFee_Key UNIQUE (CustType, CustCode, StartDate)
    );
END;

IF OBJECT_ID(N'dbo.CustomerContainerFee', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerContainerFee
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_CustomerContainerFee PRIMARY KEY,
        CustType NVARCHAR(10) NOT NULL,
        CustCode NVARCHAR(20) NOT NULL,
        FeePerContainer DECIMAL(18, 2) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL,
        CONSTRAINT UQ_CustomerContainerFee_Key UNIQUE (CustType, CustCode, StartDate)
    );
END;

-- 排在「營收」權限的最後面。
IF NOT EXISTS (SELECT 1 FROM dbo.Authority WHERE Id = N'CustomerFreightPrice')
    INSERT INTO dbo.Authority (Id, [Text], PartnerId, Sort)
    SELECT N'CustomerFreightPrice', N'客戶運價建檔(應收費用)', N'Income', ISNULL(MAX(Sort), 0) + 1
    FROM dbo.Authority
    WHERE PartnerId = N'Income';

COMMIT TRANSACTION;
