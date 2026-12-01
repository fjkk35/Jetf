IF NOT EXISTS (SELECT 1 FROM [jetf].[dbo].[Authority] WHERE Id = N'SeaTaxCheck')
BEGIN
    INSERT INTO [jetf].[dbo].[Authority] (Id, [Text], PartnerId, Sort)
    VALUES (N'SeaTaxCheck', N'3-1-6.海運稅金檢核', N'Tax', 316);
END;
