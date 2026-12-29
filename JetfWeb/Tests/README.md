# JetfWeb 測試

確認修改沒有改壞既有功能。預期結果建立於 .NET Framework 4.7.2 版本，升級到 .NET 10 後以同一份結果驗證。

| 專案 | 內容 |
| --- | --- |
| `Service.Tests` | 商業邏輯：稅金與手續費、清關與回倉、銷帳、上傳檔解析、匯出報表、排程判斷、外部資料格式、AI 助手、資料表對應 |
| `JETFTAX.Tests` | 網站端：JSON 輸出、JSON／表單／網址參數與上傳檔案的接收、登入與權限、SSO、驗證碼、要求紀錄、路由、依賴注入、全部 Action 清單、全部排程時間、頁面呼叫的網址是否存在，以及啟動網站後開啟全部頁面、下載、上傳與即時通知 |
| `JetfData.Tests` | `Lib/JetfData.EFCore`（TaxPortalApi 使用的 EF Core DbContext）：資料表、欄位、主鍵對應與連線註冊。和 `Service` 有同名的 DbContext，因此分開 |

## 執行

- Visual Studio：開啟 `JETFTAX.sln`，在 Test Explorer 執行。
- 命令列：`powershell -ExecutionPolicy Bypass -File Tests\run-tests.ps1`，加上 `-Configuration Test` 可用測試站的組態執行。

## 規則

- 調整邏輯、新增方法或功能時，同一次修改要補上或更新測試。
- 測試不連線到資料庫，也不呼叫外部網站（FTZ、TACT、關貿、EZWay、新竹物流、Claude API 等）。
- 測試資料由程式產生，不可放入真實的姓名、電話、地址、客戶檔案、帳號或密碼。
- 測試記錄的是目前行為。發現既有問題時另外處理，不要直接改預期值。

## 寫法

| 情況 | 做法 |
| --- | --- |
| 計算、判斷、驗證規則 | 直接寫出輸入與預期值，放在對應的資料夾（`Fees`、`Clearance`、`Shipments`、`Reconciliation`、`Uploads`、`Integrations`、`Jobs`、`AiAssistant`、`Permissions`、`Extensions`） |
| 匯出報表 | 用固定資料產生檔案，與 `Reports/Snapshots` 的基準檔比對 |
| 新增有參數的 Action | 不用另外寫，`JsonBindingTests`、`FormBindingTests` 會自動以 JSON、表單、網址參數與上傳檔案送出範例，檢查每個欄位；出現「需要補上範例」時，在 `RequestSample` 加入該型別 |
| 新增頁面 | 不用另外寫，`SiteTests` 會自動開啟並檢查載入的檔案。顯示前會連線到外部系統的頁面要加入 `ExternalPages`，不可在測試中開啟 |
| 轉換、對應、組文字等方法 | 將方法名稱加入 `Sampled/SampledMethods.cs`，以範例資料執行並與 `Sampled/Snapshots` 比對 |

`JETFTAX.Tests/Support` 的 `TestSite` 以網站實際的啟動設定在本機執行，資料庫位址無效，網站送出的 HTTP 要求也會失敗。

`Service.Tests/Support` 內的共用工具：

- `Target`：建立服務並呼叫方法（含非公開方法），不需要資料庫。
- `Private`：呼叫非公開的靜態方法。
- `Sample`：依欄位名稱產生固定的範例物件；`Tables` 產生 `DataTable`。
- `Workbooks`：產生上傳用的 Excel；`Dump` 將物件或 Excel 轉成可比對的文字。

`Sampled` 只能確認結果和目前相同，無法說明規則是否正確。重要規則仍要另外寫明確的預期值。

## 基準檔

- `Service.Tests/Snapshots/enums.txt`：全部列舉的數值與中文說明。
- `Service.Tests/Entities/Snapshots/entities.txt`：全部資料表、欄位、主鍵與型別對應。
- `Service.Tests/Reports/Snapshots`、`Integrations/Snapshots`：匯出檔的工作表、儲存格內容與格式。
- `Service.Tests/Sampled/Snapshots`：範例資料的執行結果，每個服務一個檔案。
- `JETFTAX.Tests/Snapshots/actions.txt`：全部 Action 的參數、HTTP 方法與權限。
- `JETFTAX.Tests/Snapshots/jobs.txt`：全部排程的名稱、執行時間、時區與執行的方法。

調整上述內容後，設定環境變數 `JETF_UPDATE_SNAPSHOTS=1` 執行一次測試，並用 git 差異確認只有預期的變更，再清除該變數。

## 未涵蓋

- 直接查詢或寫入資料庫的部分：SQL 內容、預存程序、交易，以及先查詢再產生的報表。
- 連線外部系統取得資料的部分，以及 FTZ、TACT 網頁內容的解析。
- 畫面中 JavaScript 的操作。

這些部分需要在測試站實際操作確認。
