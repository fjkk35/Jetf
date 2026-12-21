IF NOT EXISTS (SELECT 1 FROM [jetf].[dbo].[Authority] WHERE Id = N'AiAssistant')
BEGIN
    INSERT INTO [jetf].[dbo].[Authority] (Id, [Text], PartnerId, Sort)
    VALUES (N'AiAssistant', N'AI 助手', N'User', 40);
END;
