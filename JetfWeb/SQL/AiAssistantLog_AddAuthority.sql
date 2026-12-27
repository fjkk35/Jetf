-- AI 助手查詢系統紀錄（操作、登入、排程、錯誤）。可看到所有人的操作內容，只開給管理者；帳號也要有「AI 助手」權限才看得到對話視窗。
IF NOT EXISTS (SELECT 1 FROM [jetf].[dbo].[Authority] WHERE Id = N'AiAssistantLog')
BEGIN
    INSERT INTO [jetf].[dbo].[Authority] (Id, [Text], PartnerId, Sort)
    VALUES (N'AiAssistantLog', N'AI 助手查詢系統紀錄', N'User', 41);
END;
