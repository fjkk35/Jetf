IF OBJECT_ID(N'dbo.SeaShenzhenPalletDelivery', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenPalletDelivery
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenPalletDelivery PRIMARY KEY,
        JetfSerial NVARCHAR(50) NOT NULL,
        HctPalletFee INT NOT NULL,
        ShenzhenAgreedPalletFee INT NOT NULL,
        Cod INT NOT NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        UpdatedUser NVARCHAR(50) NULL,
        UpdatedTime DATETIME NULL
    );

    CREATE INDEX IX_SeaShenzhenPalletDelivery_JetfSerial
        ON dbo.SeaShenzhenPalletDelivery (JetfSerial);

    CREATE INDEX IX_SeaShenzhenPalletDelivery_CreatedTime
        ON dbo.SeaShenzhenPalletDelivery (CreatedTime);
END;

-- 資料表已建立過時，補上修改人員、修改時間欄位。
IF COL_LENGTH(N'dbo.SeaShenzhenPalletDelivery', N'UpdatedUser') IS NULL
BEGIN
    ALTER TABLE dbo.SeaShenzhenPalletDelivery ADD UpdatedUser NVARCHAR(50) NULL;
END;

IF COL_LENGTH(N'dbo.SeaShenzhenPalletDelivery', N'UpdatedTime') IS NULL
BEGIN
    ALTER TABLE dbo.SeaShenzhenPalletDelivery ADD UpdatedTime DATETIME NULL;
END;

IF NOT EXISTS (SELECT 1 FROM [jetf].[dbo].[Authority] WHERE Id = N'SeaShenzhenPalletDelivery')
BEGIN
    INSERT INTO [jetf].[dbo].[Authority] (Id, [Text], PartnerId, Sort)
    VALUES (N'SeaShenzhenPalletDelivery', N'新增新遞轉棧板配送', N'SeaShenzhen', 1507);
END;

IF NOT EXISTS (SELECT 1 FROM [jetf].[dbo].[Authority] WHERE Id = N'SeaShenzhenPalletDeliveryQuery')
BEGIN
    INSERT INTO [jetf].[dbo].[Authority] (Id, [Text], PartnerId, Sort)
    VALUES (N'SeaShenzhenPalletDeliveryQuery', N'新遞貨件轉棧板配送查詢', N'SeaShenzhen', 1508);
END;
