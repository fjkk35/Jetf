# G類資料上傳

<!-- AI權限
稅金操作 → 2-1.G類資料上傳 | UploadSeaTaxG | jetf.FEE_MASTER、jetf.FEE_MASTER_DETAIL、jetf.FEE_MASTER_LOG、jetf.FEE_MASTER_MODIFY_G、DATA_CENTER.SYS_CUST
-->

## 功能概要

- **用途**：稅金操作 2-1.G類資料上傳。上傳 G 類（海運簡易申報）稅金 Excel，依派送單號寫入海運費用主檔（來源類型 G），同時把同派送單號的一般海運資料標記為不下載，並記錄 G 類稅金調整明細。
- **選單位置**：稅金操作 → 2-1.G類資料上傳（`/SeaTaxGUpload/Index`）
- **權限**：`UploadSeaTaxG`
- **程式位置**：`JETFTAX/Controllers/SeaTaxGUploadController.cs`、`Service/Services/SeaTaxGUpload/SeaTaxGUploadService.cs`
- **資料來源**：本文件依 2026-12-21 的程式整理，尚未連線資料庫確認資料現況。

## 畫面用語對照

G 類資料寫入 `jetf.dbo.FEE_MASTER`（`SOURCE_TYPE = '2'`）與 `FEE_MASTER_DETAIL`。共通的費用主檔用語見「海運稅金資料上傳」文件。

| Excel 欄位 / 畫面用語 | 寫入欄位 | 備註 |
| --- | --- | --- |
| 資料日期 | `DATADATE` | 畫面選的日期，`yyyyMMdd` |
| 倉儲 | `SOURCE` | 稅金種類代碼；填「G類」時轉成 `TPCT` |
| 分提單號 | `TRACKINGNO` | |
| 派送單號 | `DLV_INV` | 物流貨號，G 類以它為唯一鍵 |
| 稅金 | `TAX1` | |
| 報關費 | `CCFEE` | |
| 到付款 | `COD` | |
| 代收手續 | `FEE` | 手續費 |
| 稅金類別 | `INCLUDE_TAX` | 填代碼，例如 `C`、`N`；畫面顯示名稱見「海運稅金資料上傳」的包稅方式代碼 |
| 客戶名 | `RECIPIENT` | 收件人，個資 |
| 客戶 | `CUSTOMER` | Excel 填客戶名稱，系統轉成海運客戶代碼 |
| 納稅義務人 | `TAX_PAYER` | 選填，個資 |
| 電話 | `RECPHONE` | 選填，個資 |
| 三聯稅單、四聯稅單 | `THREE_PART_TAX`、`FOUR_PART_TAX` | 選填，整數 |
| 原物流貨號 | `ORIGINAL_DLV_INV` | 選填，對應原本的一般海運物流貨號 |
| 應向物流代收金額 | `TO_DLV_COD` | 計算見「金額計算」 |
| 派件公司代收稅金 | `TRANS_COD` | |
| 向客戶收取稅金 | `CUSTOMER_COD`、`CUSTOMER_TAX` | |
| 報關類型 | `TYPE` | 固定 `G`；海運物流代收檔的備註會顯示「G類」 |
| 出倉時間 | `OUT_DATETIME` | 資料日期 00:00 |

## 上傳前檢查

| 檢查 | 錯誤訊息 |
| --- | --- |
| 日期格式錯誤 | 請選擇正確的日期 |
| 未選檔案 | 未選擇檔案 |
| 副檔名不是 `.xlsx`（不分大小寫） | 副檔名需為 xlsx |
| 該資料日期已有客戶或物流銷帳（規則同海運稅金資料上傳，任一來源都算） | yyyy/MM/dd 已有客戶或物流銷帳資料，不能重新執行稅金轉檔。 |

- 不檢查檔名。原始檔案會另存一份，檔名加上上傳時間。

## Excel 格式與檢查

- 只讀第一個工作表。由上往下找到同時含有「倉儲、分提單號、派送單號、稅金、報關費、到付款、代收手續、稅金類別、客戶名、客戶」的列當作標題列，欄位順序不限；找不到時顯示「找不到完整表頭，請確認包含：…」。同名標題取第一欄（例如有兩個「倉儲」時取第一個）。
- 選填欄位：納稅義務人、電話、三聯稅單、四聯稅單、原物流貨號。
- 整列空白略過；沒有任何資料時顯示「上傳檔案筆數：0」。
- 金額欄位空白視為 0，有填時需為整數，否則顯示「第 N 列「欄位」必須是整數」。
- 倉儲、分提單號、派送單號、稅金類別、客戶必填，缺少時顯示「第 N 列必填欄位不可空白：…」。
- 同一份 Excel 的派送單號不可重複，顯示「派送單號重複：…」（最多列 10 個）。
- 客戶名稱要完全等於 `DATA_CENTER.dbo.SYS_CUST` 中 `CUST_TYPE = 'SEA'` 的 `CUST_NAME`，否則顯示「第 N 列查無海運客戶代號：…」。

任何一項檢查失敗，整份都不寫入。

## 金額計算

| 稅金類別 | 應向物流代收金額 `TO_DLV_COD` | 派件公司代收稅金 `TRANS_COD` | 向客戶收取 `CUSTOMER_COD` / `CUSTOMER_TAX` |
| --- | --- | --- | --- |
| `C`（大寫） | 到付款 + 代收手續 | 0 | 稅金 + 報關費 / 稅金 |
| 其他 | 報關費 + 到付款 + 代收手續 + 稅金 | 稅金 | 空值 |

## 寫入流程（同一個交易）

1. 先刪除該資料日期的 G 類稅金調整明細（`jetf.dbo.FEE_MASTER_MODIFY_G`，`MODIFY_DATADATE` = 資料日期）。
2. 每一列依派送單號處理：
   1. 已有 G 類資料（`SOURCE_TYPE = '2'`、同 `DLV_INV`，**不限日期**）：先複製到 `FEE_MASTER_LOG`，再刪除其明細與主檔。
   2. 有同派送單號的一般海運資料（`SOURCE_TYPE = '1'`，不限日期）：在調整明細記一筆 `MEMO = '刪除'`，並把該海運資料設為不下載（`Download = '0'`）。
   3. 有填原物流貨號時：把同資料日期、`DLV_INV` = 原物流貨號的一般海運資料設為不下載。
   4. 新增 G 類費用主檔，並複製一筆明細到 `FEE_MASTER_DETAIL`。
   5. 在調整明細記一筆 `MEMO = '新增'`。
3. 全部成功才提交，顯示「上傳檔案筆數：N」；任一列失敗整批回滾，顯示錯誤訊息。

## 對其他功能的影響

- **物流代收檔下載-海運**：G 類資料會出現在一般檔（不包稅），備註顯示「G類」；被設為不下載的一般海運資料不會出現在一般檔。
- **菜鳥 7-11、菜鳥全家、菜鳥超峰海運稅金**：會包含 G 類的不包稅資料（不看下載標記）。
- **G類稅金調整明細表**（3-5）：讀取 `FEE_MASTER_MODIFY_G` 的新增與刪除紀錄。

## 常見問題

- **重新上傳同一天，上次有、這次沒有的單還在**：G 類是依派送單號覆蓋，不會先刪除整天的資料。要移除某筆需另外處理。
- **同一派送單號在不同日期上傳過**：會刪除舊日期的 G 類資料，改成本次日期（舊資料保留在 `FEE_MASTER_LOG`）。
- **一般海運的單沒出現在物流代收檔**：可能因為同派送單號或原物流貨號有 G 類資料，被設為不下載（`Download = '0'`）。可查 `FEE_MASTER_MODIFY_G` 的 `MEMO = '刪除'` 紀錄。
- **查無海運客戶代號**：Excel 的客戶名稱要和客戶主檔的名稱完全相同（包含全半形、空白）。

## 常用查詢

以下 SQL 依程式整理，尚未在資料庫實際執行過。

```sql
-- 某日 G 類費用主檔
select DLV_INV as [派送單號], TRACKINGNO as [分提單號], SOURCE as [倉儲], INCLUDE_TAX as [稅金類別],
       TAX1 as [稅金], CCFEE as [報關費], COD as [到付款], FEE as [代收手續], TO_DLV_COD as [應向物流代收金額]
from [jetf].[dbo].[FEE_MASTER]
where DATADATE = '20261220' and SOURCE_TYPE = '2';

-- 某日 G 類上傳造成的新增與刪除（調整明細）
select MEMO as [異動], SOURCE_TYPE as [來源類型], DATADATE as [原資料日期], DLV_INV as [物流貨號], TO_DLV_COD as [應向物流代收金額]
from [jetf].[dbo].[FEE_MASTER_MODIFY_G]
where MODIFY_DATADATE = '20261220'
order by DLV_INV, MEMO;
```
