IF COL_LENGTH('dbo.SeaShenzhenOriginal', 'HctSendCount') IS NULL
BEGIN
    ALTER TABLE dbo.SeaShenzhenOriginal
        ADD HctSendCount INT NOT NULL
            CONSTRAINT DF_SeaShenzhenOriginal_HctSendCount DEFAULT (0);
END;
