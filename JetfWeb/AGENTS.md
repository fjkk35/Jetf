- Model class 需加 XML 註解，並獨立檔案，不放在 service。

## 網站端

網站使用 ASP.NET Core（.NET 10）。`Lib/TelegramLibrary`、`Lib/CompanyRegistrationLibrary` 另有 .NET Framework 專案使用，修改時要能同時編譯兩個版本。

## 共用程式庫

`Lib/` 的下列專案由 JetfWeb、TaxPortalApi 與 PdtPortalApi（手機 API）共用，修改後三個方案（`JETFTAX.sln`、`TaxPortalApi.slnx`、`PdtPortalApi.slnx`）都要能編譯。命名空間沿用 `Service.Data`、`Service.EnumTax`、`Service.Extensions`、`Service.Services`。

| 專案 | 內容 |
| --- | --- |
| `JetfCommon` | 與資料庫無關的共用列舉、擴充方法、商業規則（例如 `ShipmentInboundFeePolicy`） |
| `JetfData.EFCore` | jetf 與 DATA_CENTER 的資料表類別（`Jetf`、`DataCenter` 資料夾），以及 EF Core 的 `JetfDbContext`、`DataCenterDbContext` 與 `JetfConnectionFactory`，JetfWeb 與 TaxPortalApi 以 `AddJetfData` 註冊。PdtPortalApi 有自己的資料表類別與 DbContext，只使用 `UseJetfSqlServer` 與捷利倉庫通知的資料表類別 |
| `JetfService` | JetfWeb 與 PdtPortalApi 共用、會讀寫資料庫的商業邏輯服務（例如 `SjlWarehouseNoticeService`），在 `JetfServiceCollectionExtensions` 註冊，並指定各網站使用的 DbContext |

- 新增或修改資料表欄位只改 `JetfData.EFCore` 的資料表類別。新增資料表時，在 DbContext 加上 `DbSet`；複合主鍵另外在 `OnModelCreating` 以 `HasKey` 設定。
- 主鍵欄位在資料庫中不可有 NULL，EF Core 讀到時會讓整個查詢失敗。只供批次寫入與查詢、沒有主鍵的資料表使用 `HasNoKey()`，例如 `SeaTaxUploadEntity`。
- 只有 TaxPortalApi 需要的對應寫在 `TaxPortalJetfDbContext`，例如更新貨件時檢查出庫日期。
- 新增入庫、出庫或取消出庫的程式時，要注入 `SjlWarehouseNoticeService` 寫入捷利倉庫通知，並和倉庫作業在同一個交易存檔。
- 資料庫連線一律使用 `Microsoft.Data.SqlClient`，不要使用 `System.Data.SqlClient`。
- EF Core 查詢以 `GroupBy` 分組後直接 `ToDictionary` 時，先用 `AsEnumerable()` 取回，再以 `DatabaseTextComparer.Instance` 分組。直接分組時，只有大小寫或尾端空白不同的代碼可能重複出現而發生例外。
- EF Core 查詢條件或 `??` 不要直接寫 `DateTime.MinValue`、`new DateTime(...)`，先存成區域變數。直接寫會變成日期文字，遇到 `datetime` 欄位會轉換失敗。
- 不支援延遲載入，用到關聯資料時要先 `Include`。
- `join` 的兩邊都是 NULL 時不會配對，與 EF6 不同。
- 兩個網站都會用到的列舉與規則放在 `JetfCommon`，不要各寫一份；只有 JetfWeb 使用的留在 `Service`。

- Controller 一律繼承 `BaseController`。回傳 JSON 直接寫 `Json(data)`，不要使用 `JsonRequestBehavior`、`new JsonResult` 或 `MaxJsonLength`；在瀏覽器開啟 PDF 用 `InlinePdf`，回傳錯誤狀態碼與文字用 `ErrorContent`。
- Controller 只負責接收參數、檢查登入與上傳檔案、呼叫服務、回傳結果。產生 Excel／PDF、計算、業務規則與外部連線寫在該 Controller 對應的 Service（例如 `IncomeController` 對應 `IncomeService`）；內容較多時用 partial 分檔，例如 `IncomeService.Excel.cs`。
- 需要其他服務時由建構式注入，不要用 `new` 建立。
- 讀取 Excel 儲存格文字用 `GetCellData()` 或 `ToCellText()`，`double` 轉文字用 `ToNumberText()`，不要直接 `ToString()`；否則公式算出的 `1234` 會變成 `1233.9999999999998`。判斷日期用 `IsDateCell()`，不要用 `DateUtil.IsCellDateFormatted` 或 `DataFormatter`：NPOI 2.5.6 使用全站共用的暫存，多人同時處理 Excel 時會讀錯。
- Action 參數不需要標示 `[FromBody]`，JSON、表單與網址參數都由 `JetfModelBinder` 轉換；上傳檔案使用 `IFormFile` 或 `IFormFile[]`。
- 檢視中只有標籤的 `href`、`src`、`action` 可寫 `~/`，其他屬性（例如 `ng-href`）用 `@Url.Content("~/...")`。
- 可由網址直接讀取的只有 `Scripts`、`Content`、`fonts`、`img`。範例檔放在 `Download`，用 `Download/DownloadExample?filePath=檔名` 下載。
- 建置組態：Debug 為本機開發，Test 為測試站，Release 為正式站。三者分別以 `appsettings.Development.json`、`appsettings.Test.json`、`appsettings.Production.json` 覆寫 `appsettings.json`。
- 是否執行排程只由設定檔的 `HangfireEnabled` 決定；正式站在 `appsettings.Production.json` 設為 `true`，本機與測試站保持 `false`，不要用 `#if` 判斷。不要在本機以 Release 組態執行網站，否則會執行正式排程。
- Session 只存文字，不存物件。外部系統的登入狀態使用 `IExternalSessionStore`。
- 新增或調整排程只改 `App_Start/HangfireJobs.cs`。
- 前端網址用 `Router.action('Controller', 'Action')` 組成，不要寫死 `/Controller/Action`，網站放在子目錄時才不會失效。

## 紀錄檔（LOG）

- 每個 `catch` 沒有往外丟時，第一行寫 `Logger.Error(ex, "上傳海運稅金時發生錯誤");`，用中文說明正在做什麼；會往外丟的不寫，由最外層記錄，避免重複。`Logger` 為 `private static readonly Logger Logger = LogManager.GetCurrentClassLogger();`。
  - 預期中的情況可以不寫，例如檢查未通過、登入逾時、檔案不存在、版本衝突；在 `catch` 內註解原因。
  - 逐筆處理時在迴圈內攔截例外，用 `Logger.For(單號).Error(ex, "查詢主號時發生錯誤");` 標示是哪一筆；訊息維持固定文字，相同錯誤才能彙總。
  - 沒有例外但結果不正常時寫 `Logger.Warn`，例如外部網站的回應無法解析、檔案讀不到任何資料，內容要看得出原因。
  - 訊息與 `For` 的對象不要放姓名、電話、地址、身分證號、密碼或金鑰。
- 上傳檢查未通過時，把失敗清單放在 `ResponseModel.ReturnObject`（清單本身，或其中的 `Errors`、`data`），每筆有 `RowNo` 與 `FailReason` 或 `Reason`，系統紀錄會自動彙總原因與列號。原因不要放姓名、電話、地址或身分證號。
- 網站停止時還在執行的操作與排程會各寫一筆結果為「未完成」的紀錄（`Service/Services/SystemLog/RunningOperations.cs`）。
- 錯誤紀錄的行號來自 `.pdb`，發行時要和 `.dll` 一起部署。
- 除了原本的文字檔，操作、登入、排程、警告與錯誤也會寫成 `Log/日期/日期_System.jsonl`（每行一筆 JSON），供有 `AiAssistantLog` 權限的帳號透過 AI 助手查詢。所有 LOG 保留 30 天（`SystemLogOptions.KeepDays`），網站啟動時清除更早的資料夾。排程執行期間的錯誤寫在 `Log/日期/Error/日期_Job.log`，寫法相同，由 `NLog.config` 分檔。欄位見 `Service/Models/SystemLog/SystemLogEntry.cs`。
- 參數名稱含 `password`、`token`、`secret`、`captcha` 等字，或為 `sign`、`AcctPw`、`UserPd` 時自動記成 `***`（`Service/Services/SystemLog/LogMasking.cs`）。名稱看不出來的密碼、驗證碼、金鑰，要加上 `[LogMask]`。
- AI 助手查系統紀錄時看得到畫面送出的條件，只有姓名、電話、地址、身分證號不提供，改以表格直接顯示給使用者。新增這類參數時，資料表也有的欄位名稱加入 `AiPersonalData`，只有畫面參數才有的加入 `SystemLogParameters.PersonalNames`；是不是個資要看另一個參數時（例如查詢類型選手機）加入 `PersonalWhen`。

- AI 助手查系統紀錄時，由 `Service/Services/SystemLog/SystemLogValueNames.cs` 把參數中的代號換成畫面上的名稱。新增列舉、固定選項或資料庫選項的參數時補在這裡：固定選項寫中文名稱，資料庫選項寫資料表與名稱欄位（要是 AI 可以查詢的資料表）。
- AI 助手查系統紀錄時，由 `Service/Services/SystemLog/SystemPageNames.cs` 依 `Scripts/_Layout.js` 的選單把路徑換成功能名稱。選單每個功能寫在同一行；新增不在選單、名稱看不出屬於哪個頁面，或由其他功能的頁面呼叫的 Action 時，補在 `SystemPageNames`。

## 測試

測試專案在 `Tests/`，和正式程式分開：`Tests/Service.Tests` 測商業邏輯，`Tests/JETFTAX.Tests` 測網站端（JSON、登入、權限、路由、依賴注入）。涵蓋範圍與工具說明見 `Tests/README.md`。

- 調整既有邏輯，或新增方法、功能時，同一次修改要補上或更新測試：
  - 計算、判斷、驗證、Excel/檔案解析、匯出內容、外部資料格式轉換都要有測試；新規則至少涵蓋正常、邊界與錯誤情況。
  - 修正錯誤時，先寫出能重現問題的測試，再修正程式。
  - 只有單純轉呼叫、直接查詢資料庫或呼叫外部網站的部分可以不寫。把計算或轉換抽成不連線的方法，才能測試。
- 測試不可連線到資料庫或外部網站（FTZ、TACT、關貿、EZWay、新竹物流、Claude API 等），也不可放入真實的姓名、電話、地址、客戶檔案、帳號或密碼。
- 完成修改後執行全部測試，全部通過才算完成：`powershell -ExecutionPolicy Bypass -File Tests\run-tests.ps1`。
- 測試失敗時先判斷是程式改壞，還是規則本來就要改。只有確定要改變行為時才更新預期值，不可為了通過而修改預期值或刪除測試。
- 部分結果與基準檔（`Snapshots/`）比對。新增或調整 Action、權限、列舉、資料表欄位、匯出欄位後，設定環境變數 `JETF_UPDATE_SNAPSHOTS=1` 執行一次測試，用 git 差異確認只有預期的變更，再清除該變數。
- 新增的測試檔要 UTF-8 with BOM。

## AI 助手知識文件

`JETFTAX/App_Data/AiKnowledge/*.md` 是網站內 AI 助手回答使用者問題的依據，內容要和程式行為一致。

- 修改或新增功能時（Controller、Service、View/JS、SQL、預存程序、`Scripts/_Layout.js` 選單），同一次修改要一併更新對應的知識文件。
  - 找對應文件：用檔名或類別名稱搜尋，例如 `grep -l "SearchCargoService" JETFTAX/App_Data/AiKnowledge/*.md`；每份文件的「功能與權限」或「程式位置」都列出程式路徑。
  - 要更新的內容：計算規則、畫面欄位與用語、Excel 欄位、檢查與錯誤訊息、權限、資料表與欄位、常見問題。
  - 修改後把文件中的「依 yyyy-MM-dd 的程式整理」改成當天日期。
- 新增選單功能時：
  - 能歸到既有文件就寫進去；不能就新增一份，格式比照既有文件（`## 功能概要` 第一行是摘要，AI 助手用它挑文件，要寫出涵蓋的選單名稱）。
  - 新檔案要 UTF-8 with BOM。放在 `App_Data/AiKnowledge` 就會一起發行，不用修改 `JETFTAX.csproj`。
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
