- Model class 需加 XML 註解，並獨立檔案，不放在 service。

## AI 助手知識文件

`JETFTAX/App_Data/AiKnowledge/*.md` 是網站內 AI 助手回答使用者問題的依據，內容要和程式行為一致。

- 修改或新增功能時（Controller、Service、View/JS、SQL、預存程序、`Scripts/_Layout.js` 選單），同一次修改要一併更新對應的知識文件。
  - 找對應文件：用檔名或類別名稱搜尋，例如 `grep -l "SearchCargoService" JETFTAX/App_Data/AiKnowledge/*.md`；每份文件的「功能與權限」或「程式位置」都列出程式路徑。
  - 要更新的內容：計算規則、畫面欄位與用語、Excel 欄位、檢查與錯誤訊息、權限、資料表與欄位、常見問題。
  - 修改後把文件中的「依 yyyy-MM-dd 的程式整理」改成當天日期。
- 新增選單功能時：
  - 能歸到既有文件就寫進去；不能就新增一份，格式比照既有文件（`## 功能概要` 第一行是摘要，AI 助手用它挑文件，要寫出涵蓋的選單名稱）。
  - 新檔案要 UTF-8 with BOM，並在 `JETFTAX/JETFTAX.csproj` 加上 `<Content Include="App_Data\AiKnowledge\檔名.md" />`，否則部署不會帶上。
- 新增含個人資料（姓名、電話、地址、身分證號）的資料表欄位時，把欄位名稱加入 `Service/Services/AiAssistant/AiPersonalData.cs`，查詢結果才不會送給 AI。Email 不算個資。
- 文件不可寫入帳號、密碼、金鑰的實際值，也不可寫入真實的個人資料。
- 「營收」選單（營收報表、營收報表-到港日、營收總表及明細表）的資料不提供給 AI 助手：不寫知識文件，也不在其他文件描述營收金額或計算方式。營收用的資料表或預存程序名稱不含 `Income` 時，要加入 `Service/Services/AiAssistant/AiRevenueData.cs` 的清單。
- AI 助手只能執行 `Service/Services/AiAssistant/AiReadOnlyProcedures.cs` 清單中的預存程序。要加入清單，須先確認預存程序只有 SELECT（只寫入 `#` 暫存表不算），沒有 INSERT、UPDATE、DELETE、MERGE、TRUNCATE、EXEC 其他程序或動態 SQL，也不含營收資料；輸出含個資欄位時要列入 `PersonalDataProcedures`。修改清單中的預存程序時要重新確認，變成會寫入資料就從清單移除。
- 修正 `docs/known-issues.md` 列出的問題時，從清單移除該項，並把知識文件中描述這個問題的內容改成修正後的行為。
