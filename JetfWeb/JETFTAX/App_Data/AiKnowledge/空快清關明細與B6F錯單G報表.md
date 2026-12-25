# 空快清關明細與B6F錯單G報表

<!-- AI權限
清關作業 → 空快清關明細表 | EtlClearanceDetails | jetf.CoupangGoods、jetf.Log_ClearanceWork、DATA_CENTER.ORDER_MANIFEST
清關作業 → 空快清關主號明細表 | EtlClearanceMainDetails | DATA_CENTER.ORDER_CARGO_MANIFEST、DATA_CENTER.ORDER_MANIFEST
清關作業 → 空快B6F錯單G報表 | EtlErrorG | jetf.B6F_UNPACKING_UPLOAD、jetf.EtlDeliveryDate、jetf.USP_Select_EtlB6FErrorG_Report、DATA_CENTER.ETL_PLINK_ERROR、DATA_CENTER.ETL_PRE_APPROVAL、DATA_CENTER.ETL_REPLY_NAME、DATA_CENTER.MAINORDERINFO、DATA_CENTER.MAKELIST
-->

## 功能概要

- **涵蓋功能**：清關作業 → 空快清關明細表、空快清關主號明細表、空快B6F錯單G報表。前兩個匯出 Coupang 空運清關資料（每個主號的 X 類、G 類明細與主單袋號），第三個匯出空運 B6F、A03 錯單的追蹤表，下載時會到關港貿單一窗口更新收單日期與通關方式。
- **業務說明**：清關明細來自客戶傳入的 `ORDER_MANIFEST`、`ORDER_CARGO_MANIFEST`；錯單來自 `ETL_PLINK_ERROR`。
- **資料來源**：本文件依 2026-12-22 的程式整理，預存程序內容已於同日從資料庫確認，其餘尚未確認資料現況。

## 功能與權限

| 選單 | 網址 | 權限 | 程式位置 |
| --- | --- | --- | --- |
| 空快清關明細表 | `/EtlClearanceDetails/Index` | `EtlClearanceDetails` | `JETFTAX/Controllers/EtlClearanceDetailsController.cs`、`Service/Services/EtlClearanceDetails/EtlClearanceDetailsService.cs` |
| 空快清關主號明細表 | `/CCLWork/ETLCCLMainDetails` | `EtlClearanceMainDetails` | `JETFTAX/Controllers/CCLWorkController.cs`、`Service/Services/CCLWorkService.cs`、`CCLWorkService.Excel.cs` |
| 空快B6F錯單G報表 | `/EtlErrorG/Index` | 下載要 `EtlErrorG`；開啟畫面不檢查 | `JETFTAX/Controllers/EtlErrorGController.cs`、`Service/Services/EtlErrorG/EtlErrorGService.cs` |

## 空快清關明細表
<!-- AI權限：EtlClearanceDetails -->

- **條件**：資料時間起迄（到分鐘，預設今天整天），比對 `DATA_CENTER.dbo.ORDER_MANIFEST.CrtDateTime`（資料**建立**時間）。
- **下載**：`起～迄-空快清關明細表.zip`，每個主號一個 Excel，檔名格式 `MMddcoupang(產地)主號 航班華儲總袋數(派件 各派件公司件數)`。每次下載記錄到 `jetf.dbo.Log_ClearanceWork`。

| 工作表 | 內容 |
| --- | --- |
| 捷豐清關明細-X類(主號) | 報單類別 X2、X3 |
| 捷豐清關明細-G類(主號) | 報單類別 G1 |
| G類資料-(主號) | G1 的完整欄位，最後加上對應產地、對應中文品名與 NCC 欄位 |
| 原(主號) | 該主號全部資料，不分類別 |
| 袋號單(主號) | 袋號清單 |
| 其他 | 各派件公司件數、X 類件數、G 類件數 |

- 排序：袋號、袋重（大到小）、分提單號、項次。同一袋的袋號與袋重只顯示在第一列；收件人資料只顯示在項次 1。
- X2、X3 的「特許編號」固定填 `A00070`。
- **對應產地、對應中文品名**：只處理 G1 且裝貨港為 `HKHKG` 的資料，品名包含 `jetf.dbo.CoupangGoods.Goods` 關鍵字時帶出國家與中文品名；比對不到時產地填 `HK`、品名空白。

## 空快清關主號明細表
<!-- AI權限：EtlClearanceMainDetails -->

- **條件**：資料時間起迄（到分鐘），比對 `DATA_CENTER.dbo.ORDER_CARGO_MANIFEST.CrtDateTime`。
- **下載**：`起～迄-空快清關主號明細表.xlsx`，每個主號一個工作表「捷豐清關主單資料(主號)」，沒有主號的放在「(無主號)」。
- **欄位**：表頭為 TO、BROKER、DATE、BILLING CODE、TEL、FAX、FLIGHT NO.、MAWB.NO；明細為 ITEM、MASTER BAG NO.、CTN、G.W.、DESCRIPTION、DECLARED TO、Remark、原袋號進來日期。
- **原袋號進來日期**：同一袋號在 `ORDER_MANIFEST` 的最新建立時間；空白表示還沒有收到這個袋號的明細。

## 空快B6F錯單G報表
<!-- AI權限：EtlErrorG -->

### 條件與流程

1. **日期**：起迄到秒，預設今天整天，比對錯單的 `CREATE_TIME`。
2. **快遞專區綜合資料查詢**（勾選框）：勾選時先到關港貿 GB321 逐筆查詢區間內 `REASON` 為 B6F、A03 且還沒有收單或通關方式的錯單，更新 `DATA_CENTER.dbo.ETL_PLINK_ERROR`：
   - `PRO_TYPE` = 「收單」、`PRO_DATE` = 連線收單建檔日期。
   - `CLEARANCE_TYPE` = 通關方式。
3. 不論有沒有勾選，都會到 GB350 查詢還沒有航班日期的主號，寫入 `jetf.dbo.EtlDeliveryDate`。
4. 執行預存程序 `jetf.dbo.USP_Select_EtlB6FErrorG_Report` 取資料，依航班日期、主號、袋號、分號排序，下載 `起~迄-空快B6F錯單G報表.xlsx`。

### 哪些錯單會列出

- 錯單類別 `REASON` 為 B6F、A03、A49、B15、B6C、B33 的全部列出；**B6E、B6D 只列客戶是「東南亞蝦皮」的**。
- 同一分提單號、同一錯單類別有多筆時只列第一筆；同一分提單號有兩種錯單類別時會各列一筆。
- 收件人、品名取製單 `MAKELIST` 的第一筆；申報金額是該分提單號所有品項的 單價 × 數量 合計。
- 預委任回覆取 `ETL_PRE_APPROVAL` 核准時間最新的一筆，回覆名稱對 `ETL_REPLY_NAME`。

**下載這張報表會更新資料庫**，筆數多時逐筆查詢會很久；不需要最新收單狀態時不要勾選。

### 主要欄位

| 欄位 | 說明 |
| --- | --- |
| ACCS、預委任日期 | 都是航班日期 |
| 日期差 | 今天 − 航班日期（天） |
| 倉儲 | 來源含 CE 為 TACT、含 CX 為 FTZ，其他空白 |
| 報單號碼 | 實際填入的是袋號 `BAG_NO` |
| 項次 | 固定 1 |
| 原袋整袋 (收單 )、小號(收單+日期) | `PRO_TYPE`；「收單MM/dd」 |
| 拆出小號進出倉日期 | 填入的是通關方式 `CLEARANCE_TYPE` |
| 拆袋成功日期 | 分提單號掃描時間（見「拆袋作業」文件） |
| 海關核准文號 | `CUSTOMS_APPROVAL_NUMBER` |

已拆袋新建號碼、公司名義清出、現場回報、正確資料、滯報費、客服聯繫狀況都是空白欄，供人工填寫。

## 常見問題

- **空快清關明細表下載失敗**：區間內有**主號空白**的資料，或某個主號完全沒有 X2、X3、G1 的資料時，整批下載會出錯。縮小時間區間避開該筆，或先補主號。
- **清關明細表找不到資料**：條件是資料建立時間，不是航班日期或進口日期。
- **B6F 報表的收單或通關方式一直空白**：需勾選「快遞專區綜合資料查詢」。若第一次查詢時只查到其中一項，另一項會被存成空字串，之後不會再查詢，需人工確認。
- **B6F 報表的報單號碼怎麼是袋號**：程式就是填袋號。

## 常用查詢

以下 SQL 依程式整理，尚未在資料庫實際執行過。

```sql
-- 某段時間各主號的 Coupang 清關筆數與袋數
select MawbNo as [主號], DeclType as [報單類別], count(distinct HawbNo) as [分提單數], count(distinct BagNo) as [袋數]
from [DATA_CENTER].[dbo].[ORDER_MANIFEST] (nolock)
where CrtDateTime between '2026-12-22 00:00:00' and '2026-12-22 23:59:59'
group by MawbNo, DeclType
order by MawbNo, DeclType;

-- 某分提單號的 B6F、A03 錯單收單狀態
select MAWB as [主號], BAG_NO as [袋號], HAWB as [分提單號], REASON as [錯單代碼], CREATE_TIME as [建立時間],
       PRO_TYPE as [收單], PRO_DATE as [收單日期], CLEARANCE_TYPE as [通關方式]
from [DATA_CENTER].[dbo].[ETL_PLINK_ERROR] (nolock)
where HAWB = '請填分提單號' and REASON in ('B6F', 'A03');
```
