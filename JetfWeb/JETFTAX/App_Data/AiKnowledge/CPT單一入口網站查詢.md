# CPT單一入口網站查詢

<!-- AI權限
作業量 → CPT單一入口網站查詢 | CptTradeVan | jetf.CompanyList、jetf.CptGb378、jetf.CptSeaMainNumber、jetf.CptSeaMainNumberDetail、jetf.customer_master、DATA_CENTER.AIR_APPROVAL_G、DATA_CENTER.CES_MAIN_ORDER、DATA_CENTER.SEA_ORDER_ORIGINAL、DATA_CENTER.SYS_CUST、DATA_CENTER.VIEW_SEA_MAIN_COUNT
作業量 → CPT收單錯單狀況表 | CptTradeVan | jetf.CptGb378、jetf.CptSeaMainNumber、jetf.CptSeaMainNumberDetail、DATA_CENTER.AIR_APPROVAL_G、DATA_CENTER.CES_MAIN_ORDER、DATA_CENTER.SEA_ORDER_ORIGINAL、DATA_CENTER.SYS_CUST、DATA_CENTER.VIEW_SEA_MAIN_COUNT
-->

## 功能概要

- **涵蓋功能**：作業量 → CPT單一入口網站查詢、CPT收單錯單狀況表。用關港貿單一窗口（`portal.sw.nat.gov.tw`）的查詢功能，批次查海運、空運快遞的收單、錯單、正式報單與銷艙狀況，匯出 Excel。
- **業務說明**：查詢結果大多只匯出不存檔；「海運-主號查詢(海快作業)」與「海運-銷艙率查詢」會把主號、查詢結果寫入資料庫，供 CPT收單錯單狀況表、申報人查詢、貨況查詢、批量製單申報資料查詢等使用。
- **資料來源**：本文件依 2026-12-31 的程式整理，尚未連線資料庫確認資料現況。

### 功能與權限

| 選單（作業量 →） | 網址 | 權限 | 程式 |
| --- | --- | --- | --- |
| CPT單一入口網站查詢 | `/CptTradeVan/Index` | `CptTradeVan` | `JETFTAX/Controllers/CptTradeVanController.cs`、`Service/Services/CptTradeVan/CptTradeVanService.cs`、`CptPortalApi.cs` |
| CPT收單錯單狀況表 | `/CptStatusReport/Index` | 選單設 `CptTradeVan`，**Controller 沒有檢查權限** | `JETFTAX/Controllers/CptStatusReportController.cs`、`Service/Services/CptStatusReport/CptStatusReportService.cs` |

## CPT單一入口網站查詢

### 查詢類型

| 查詢類型 | 輸入 | 處理 | 匯出頁籤與欄位 |
| --- | --- | --- | --- |
| 海運-收單查詢 | Excel：主提單號、分提單號 | 查單一窗口收單狀態（GB321） | 收單查詢：CPT代碼、主提單號、分提單號、狀態列、事件發生日期(最新)、時間、處理狀況(最新)、其他處理狀況 |
| 海運-錯單查詢 | Excel：主提單號、分提單號 | 查錯單（GB353） | 錯單查詢：主提單號、分提單號、狀態列、處理日期時間(最新)、錯誤原因代碼(最新)、錯誤原因說明(最新)、錯誤原因說明(依新到舊) |
| 海運-銷艙率查詢 | Excel：海關通關號碼、貨櫃號碼、卸存地代碼… | 查 GB378，結果寫入 `jetf.dbo.CptGb378`，再統計預委票數 | 銷艙率：客戶、航班主號、海關通關號碼、船名、船舶航次、貨櫃號碼、卸存地代碼、主號總票數、需預委票數、已按預委票數、未按預票數、未按預委件數、銷倉率、Gb378狀態；須預委未按明細：到港日、主號、分提單號、狀態 |
| 海運-主號查詢(海快作業) | 文字框輸入主號 | 寫入主號，帶出分提單號，再查 GB321、GB353、GB326 並回寫 | 海運主號查詢：主提單號、分提單號、是否連線收單建檔、Gb321 查詢狀態/訊息/時間/處理狀況/執行時間、Gb353 查詢狀態/訊息/錯單時間/錯單原因代碼/說明/執行時間 |
| 海運-收單查詢(海快作業) | 文字框輸入分提單號 | 依已登記的明細重查 GB321 | 海運收單查詢 |
| 海運-錯單查詢(海快作業) | 文字框輸入分提單號 | 依已登記的明細重查 GB353 | 海運主號查詢（錯單欄位） |
| 海運-主號刪除(海快作業) | 文字框輸入**一個**主號 | 刪除該主號的登記與明細 | 不下載；輸入多筆時顯示「刪除海運主號只能一筆」 |
| 空運-錯單查詢 | Excel：主提單號… | 查錯單 | 錯單查詢：主提單號、報單號碼、狀態列、分提單號(最新)、處理日期時間、錯誤原因代碼與說明 |
| 空運-正式報單查詢 | Excel：主提單號、分提單號、報單號碼 | 查報單狀態（GB301、GB302），品名與稅則取 `DATA_CENTER.dbo.AIR_APPROVAL_G` | 正式報單查詢：主提單號、分提單號、報單號碼、狀態、不受理原因(項次/時間/狀態)、品名、稅則、Gb301查詢結果、Gb302查詢結果 |

- Excel 類型讀第一個工作表，讀到指定表頭（例如 A「主提單號」、B「分提單號」）後開始。沒有選檔案顯示「未選擇檔案」，文字框類型沒有輸入顯示「請輸入查詢資料」。
- 下載檔名為 `yyyyMMddHHmmss查詢類型.xlsx`。
- 每筆都要呼叫單一窗口，失敗會重試；筆數多時要等比較久。
- 「海運-收單查詢(海快作業)」輸入的分提單號沒有登記過主號時，該筆訊息顯示「查無此分提單號的主號資料」，其餘照常查詢。

### 海運-主號查詢(海快作業) 的資料表

| 資料表 | 內容 |
| --- | --- |
| `jetf.dbo.CptSeaMainNumber` | 每次輸入的主號、上傳人員、上傳時間（同一主號可重複登記） |
| `jetf.dbo.CptSeaMainNumberDetail` | 每個 主號 + 分提單號 一筆，從 `SEA_ORDER_ORIGINAL`（毛重大於 0、狀態不是 E）帶入，已存在不重複新增 |

- 只對還沒收單（`IsReceiveOrder = '0'`）的明細查 GB321、GB353，回寫：是否收單、GB321 狀態/訊息/處理時間/處理狀況；GB353 狀態/訊息/錯單原因代碼與說明/錯單時間。
- 主號還沒有進口日期時查 GB326，回寫 `Gb326ImportDate`。
- 單一窗口查詢失敗（重試後仍連線不上）時不回寫，資料庫保留上次查到的收單狀態、錯單原因與進口日期；匯出的 Excel 在 Gb321、Gb353 訊息顯示這次的失敗原因。海快作業的收單查詢、錯單查詢也相同。
- 修正後申報人（`CorrectImporterName`、`CorrectImporterPhone`、`CorrectImporterId`）不是這裡寫入的，是由海運傳輸紀錄相關上傳維護；申報人查詢、貨況查詢與批量製單申報資料查詢會讀取。

## CPT收單錯單狀況表

- **畫面**：開始、結束日期、資料類型（海運 / 空運）、狀態（全部 / 未收單）。
- 依 `CptSeaMainNumber` 的**上傳時間**在區間內的主號，列出 `CptSeaMainNumberDetail` 的明細；狀態選「未收單」時只列 `IsReceiveOrder = '0'`。
- 匯出格式同「海運-主號查詢(海快作業)」，檔名 `開始～結束-資料類型主號查詢明細.xlsx`。
- **只支援海運**，選空運會顯示「查無資料」。
- 只讀資料庫，不會重新呼叫單一窗口；要更新狀態請到 CPT單一入口網站查詢重查。

## 常見問題

- **狀況表的收單狀態是舊的**：狀況表只讀上次查詢存下的結果，要用「海運-收單查詢(海快作業)」或重新做主號查詢更新。
- **主號查詢後沒有分提單號**：分提單號從海運原單帶入，只取毛重大於 0、狀態不是 E 的原單。
- **主號刪除會刪什麼**：刪除該主號在 `CptSeaMainNumber` 與 `CptSeaMainNumberDetail` 的所有資料，包含修正後申報人。
- **查詢很慢或失敗**：每筆都要呼叫單一窗口，網站忙碌時會重試；請分批查詢。失敗的那幾筆請稍後重新查詢，原本存下的收單、錯單結果不會被清掉。

## 常用查詢

以下 SQL 依程式整理，尚未在資料庫實際執行過。

```sql
-- 某主號各分提單號的收單、錯單狀態
select MainNumber as [主提單號], BagNumber as [分提單號], IsReceiveOrder as [是否收單],
       Gb321Status, Gb321Msg, Gb321ProDateTime, Gb353Status, Gb353RejReasonCode as [錯單原因代碼], Gb353RejReasonDesc as [錯單原因說明], Gb326ImportDate as [進口日期]
from [jetf].[dbo].[CptSeaMainNumberDetail]
where MainNumber = '請填主號'
order by BagNumber;

-- 某段上傳時間還沒收單的主號與票數
select d.MainNumber as [主提單號], count(*) as [未收單票數]
from [jetf].[dbo].[CptSeaMainNumberDetail] d
where d.IsReceiveOrder = '0'
  and exists (select 1 from [jetf].[dbo].[CptSeaMainNumber] m
              where m.MainNumber = d.MainNumber and m.UploadTime between '2026-12-01 00:00:00' and '2026-12-21 23:59:59')
group by d.MainNumber
order by d.MainNumber;
```
