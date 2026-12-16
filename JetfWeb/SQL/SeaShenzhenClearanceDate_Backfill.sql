-- 在 jetf 資料庫執行 SeaShenzhenClearanceDate_Create.sql 後，視需要執行本檔。
-- 每個主號取最早建立的託運資料，沿用該筆的資料日期、報關行、建立人員及時間。重跑時只補缺少的主號。
;WITH Originals AS
(
    SELECT LTRIM(RTRIM(MainNumber)) AS MainNumber, DataDate, DataType, CreatedUser, CreatedTime,
           ROW_NUMBER() OVER (
               PARTITION BY LTRIM(RTRIM(MainNumber))
               ORDER BY CreatedTime, Id
           ) AS RowNum
    FROM dbo.SeaShenzhenOriginal
    WHERE NULLIF(LTRIM(RTRIM(MainNumber)), N'') IS NOT NULL
)
INSERT INTO dbo.SeaShenzhenClearanceDate (MainNumber, DataDate, DataType, CreatedUser, CreatedTime)
SELECT o.MainNumber, o.DataDate, o.DataType, o.CreatedUser, o.CreatedTime
FROM Originals o
WHERE o.RowNum = 1 AND NOT EXISTS
(
    SELECT 1 FROM dbo.SeaShenzhenClearanceDate c WITH (UPDLOCK, HOLDLOCK)
    WHERE c.MainNumber = o.MainNumber
);

SELECT @@ROWCOUNT AS InsertedCount;
