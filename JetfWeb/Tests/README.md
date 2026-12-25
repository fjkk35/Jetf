# JetfWeb 測試

用來記錄目前 .NET Framework 4.7.2 的行為，升級到 .NET 10 後以同一份預期結果驗證。

| 專案 | 內容 |
| --- | --- |
| `Service.Tests` | 稅金、手續費、工作天、上傳檔解析、Excel、檔案保存、加密、AI 助手權限、列舉中文說明 |
| `JETFTAX.Tests` | JSON 輸出與參數繫結、登入與權限、SSO、路由、依賴注入、全部 Action 清單 |

## 執行

- Visual Studio：開啟 `JETFTAX.sln`，在 Test Explorer 執行。
- 命令列：`powershell -ExecutionPolicy Bypass -File Tests\run-tests.ps1`

## 規則

- 測試不連線到資料庫，也不呼叫外部網站（FTZ、TACT、關貿、EZWay、新竹物流、Claude API 等）。
- 測試資料由程式產生，不可放入真實的姓名、電話、地址或客戶檔案。
- 測試記錄的是目前行為。升級期間發現既有問題時另外處理，不要直接改預期值。

## 基準檔

- `Service.Tests/Snapshots/enums.txt`：全部列舉的數值與中文說明。
- `JETFTAX.Tests/Snapshots/actions.txt`：全部 Action 的參數、HTTP 方法與權限。

新增列舉、Action 或調整權限後，設定環境變數 `JETF_UPDATE_SNAPSHOTS=1` 執行一次測試，並用 git 差異確認只有預期的變更，再清除該變數。
