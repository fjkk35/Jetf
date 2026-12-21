-- AI 助手設定：Claude API 金鑰。網站讀取後快取 10 分鐘，更新金鑰後最多 10 分鐘生效。
-- AI 助手的查詢功能已封鎖這張表，AI 無法讀取金鑰。
IF OBJECT_ID(N'[jetf].[dbo].[AiAssistantConfig]', N'U') IS NULL
BEGIN
    CREATE TABLE [jetf].[dbo].[AiAssistantConfig]
    (
        [ApiKey] NVARCHAR(255) NOT NULL,
        [UpdateTime] DATETIME NOT NULL CONSTRAINT [DF_AiAssistantConfig_UpdateTime] DEFAULT (GETDATE()),
        [UpdateOpe] NVARCHAR(50) NULL
    );
END;

-- 設定金鑰（只保留一筆；網站讀取 UpdateTime 最新的一筆）：
-- DELETE FROM [jetf].[dbo].[AiAssistantConfig];
-- INSERT INTO [jetf].[dbo].[AiAssistantConfig] (ApiKey, UpdateOpe) VALUES (N'sk-ant-你的金鑰', N'你的帳號');
