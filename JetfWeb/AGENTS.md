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
- 每份知識文件的標題下方要有「AI權限」區塊，決定哪些帳號可以問這份文件、可以查哪些資料表。沒有區塊的文件不會開放給任何人：
  ```
  <!-- AI權限
  新遞 → 上傳託運資料 | SeaShenzhenOriginalUpload | jetf.SeaShenzhenOriginal、jetf.FEE_MASTER_COD
  -->
  ```
  - 每個選單功能一列：`選單群組 → 選單名稱 | 權限代碼 | 功能用到的資料表、檢視、預存程序`。名稱與權限要和 `Scripts/_Layout.js` 相同；一個功能有多個權限時用「、」分隔，具有其中一個即可。
  - 選單沒有設 `auth` 時，權限寫選單群組，例如 `群組:Search`；選單群組也沒有設 `partner` 時寫 `所有人`。
  - 資料表寫 `jetf.名稱` 或 `DATA_CENTER.名稱`。AI 助手只能查有列出的物件，功能新增使用的資料表時要補上；`群組:` 與 `所有人` 的功能只列必要的資料表。
  - 文件涵蓋多個權限不同的功能時，在功能章節的標題下一行加上 `<!-- AI權限：權限代碼 -->`，沒有權限的帳號看不到該章節（含下層章節）。
- 選單的名稱、權限或 `partner` 調整時，要同步修改文件中的「AI權限」。
- 新增含個人資料（姓名、電話、地址、身分證號）的資料表欄位時，把欄位名稱加入 `Service/Services/AiAssistant/AiPersonalData.cs`，查詢結果才不會送給 AI。Email 不算個資。
- 文件不可寫入帳號、密碼、金鑰的實際值，也不可寫入真實的個人資料。
- 「營收」選單的營收金額、客戶單價（`customer_price`）與計算方式只寫在 `營收報表.md`，依三個功能各自的權限開放。AI 助手只能查已計算好的 `Income_Report`、`Income_ETA_Report`，不可從原單、清關、費用與單價重新計算，所以「AI權限」不要列入 `customer_price`、來源資料表、轉檔預存程序（`SP_Insert_Income_*`）與即時計算的 `SP_Select_Income_Details*`。其他文件不要描述營收金額，「AI權限」也不要列入營收的資料表與預存程序（名稱含 `Income`，以及 `customer_price`）；功能和營收報表共用預存程序時，只說明非金額的規則。
- AI 助手只能執行 `Service/Services/AiAssistant/AiReadOnlyProcedures.cs` 清單中的預存程序。要加入清單，須先確認預存程序只有 SELECT（只寫入 `#` 暫存表不算），沒有 INSERT、UPDATE、DELETE、MERGE、TRUNCATE、EXEC 其他程序或動態 SQL；輸出含個資欄位時要列入 `PersonalDataProcedures`。修改清單中的預存程序時要重新確認，變成會寫入資料就從清單移除。
- 修正 `docs/known-issues.md` 列出的問題時，從清單移除該項，並把知識文件中描述這個問題的內容改成修正後的行為。
