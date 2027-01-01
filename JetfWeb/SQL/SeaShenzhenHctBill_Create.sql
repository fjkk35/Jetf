-- 在 jetf 資料庫執行。部署新版本前建立新遞帳單的新竹物流請款明細表及權限，可重複執行。
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.SeaShenzhenHctBill', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenHctBill
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenHctBill PRIMARY KEY,
        BillCustMainNo NVARCHAR(50) NULL,
        BillCustSubNo NVARCHAR(50) NULL,
        BillCustCheckNo NVARCHAR(50) NULL,
        ShipDate DATE NOT NULL,
        JetfSerial NVARCHAR(50) NOT NULL
            CONSTRAINT UQ_SeaShenzhenHctBill_JetfSerial UNIQUE,
        SerialSubNo NVARCHAR(50) NULL,
        SerialRevisionNo NVARCHAR(50) NULL,
        SendStation NVARCHAR(50) NULL,
        Sender NVARCHAR(200) NULL,
        ArrivalStation NVARCHAR(50) NULL,
        ReceiverName NVARCHAR(200) NULL,
        Quantity INT NOT NULL,
        Gw DECIMAL(18, 2) NOT NULL,
        BaseFee DECIMAL(18, 2) NOT NULL,
        PickupFee DECIMAL(18, 2) NOT NULL,
        DeliveryFee DECIMAL(18, 2) NOT NULL,
        SpecialServiceFee DECIMAL(18, 2) NOT NULL,
        IntermodalFee DECIMAL(18, 2) NOT NULL,
        AdditionalFee DECIMAL(18, 2) NOT NULL,
        BillAmount DECIMAL(18, 2) NOT NULL,
        BillNo NVARCHAR(50) NULL,
        CustomerRefNo NVARCHAR(200) NULL,
        BillType NVARCHAR(50) NULL,
        CustName NVARCHAR(200) NULL,
        BillStation NVARCHAR(50) NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL
    );

    CREATE INDEX IX_SeaShenzhenHctBill_ShipDate
        ON dbo.SeaShenzhenHctBill (ShipDate);
END;

-- 排在「營收」權限的最後面。
IF NOT EXISTS (SELECT 1 FROM dbo.Authority WHERE Id = N'SeaShenzhenBill')
    INSERT INTO dbo.Authority (Id, [Text], PartnerId, Sort)
    SELECT N'SeaShenzhenBill', N'新遞帳單', N'Income', ISNULL(MAX(Sort), 0) + 1
    FROM dbo.Authority
    WHERE PartnerId = N'Income';

COMMIT TRANSACTION;
