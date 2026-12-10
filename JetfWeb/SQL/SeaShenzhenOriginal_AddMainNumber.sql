IF COL_LENGTH('dbo.SeaShenzhenOriginal', 'MainNumber') IS NULL
BEGIN
    ALTER TABLE dbo.SeaShenzhenOriginal
        ADD MainNumber NVARCHAR(100) NULL;
END;
