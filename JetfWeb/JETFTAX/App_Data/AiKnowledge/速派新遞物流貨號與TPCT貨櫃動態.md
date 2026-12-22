# 速派新遞物流貨號與TPCT貨櫃動態

<!-- AI權限
作業量 → 上傳速派及新遞物流貨號資料 | 群組:WorkLoad | jetf.SeaShenzhenOriginal、jetf.ShenzhenCargo
作業量 → TPCT貨櫃動態查詢 | 群組:WorkLoad | jetf.SeaShenzhenOriginal、jetf.ShenzhenCargo
-->

## 功能概要

- **涵蓋功能**：作業量 → 上傳速派及新遞物流貨號資料、TPCT貨櫃動態查詢。前者上傳「分提單號 → 速派新遞物流貨號」對照表，供貨況查詢與後段報關使用；後者查 TPCT 貨櫃場網站的貨櫃動態並匯出。
- **資料來源**：本文件依 2026-12-21 的程式整理，尚未連線資料庫確認資料現況。

### 功能與權限

| 選單（作業量 →） | 網址 | 權限 | 程式 |
| --- | --- | --- | --- |
| 上傳速派及新遞物流貨號資料 | `/Shenzhen/Upload` | 未設權限 | `JETFTAX/Controllers/ShenzhenController.cs`、`Service/Services/ShenzhenService.cs` |
| TPCT貨櫃動態查詢 | `/TpctContainer/Index` | 未設權限 | `JETFTAX/Controllers/TpctContainerController.cs`、`Service/Services/TpctContainerService.cs` |

## 上傳速派及新遞物流貨號資料

- **檔案**：xlsx 第一個工作表，讀到 A「分提單號」、B「物流貨號」表頭後的每一列；分提單號有值才讀。
- **寫入 `jetf.dbo.ShenzhenCargo`**：分提單號（`TrackingNo`）、物流貨號（`DeliveryNo`）、上傳人員、上傳時間。同一交易，任一筆失敗全部取消。
- **不檢查重複**：同一組分提單號與物流貨號重傳會再新增一筆。
- 成功訊息「上傳檔案筆數：N」，沒有資料時「上傳檔案筆數：0」。

### 哪裡會用到

| 功能 | 用法 |
| --- | --- |
| 貨況查詢V2 | 用物流貨號查不到原單時，用速派新遞物流貨號找回分提單號；明細的「速派新遞貨號」視窗 |
| 批量查詢速派新遞物流貨號 | 分提單號查速派新遞物流貨號 |
| 上傳後段報關費用 | 客戶 CN00165、CN00132、CN00145 的派件單號改用這裡的物流貨號 |

這張表和「新遞」選單的託運資料（`SeaShenzhenOriginal`）是不同的資料。

## TPCT貨櫃動態查詢

- **輸入**：貨櫃號碼，一行一個。
- 每個貨櫃呼叫 TPCT 網站（`service.tpct.com.tw` 的貨櫃狀態查詢），**每查一個等 4 秒**，貨櫃多時要等很久，可能超過網頁逾時。
- **匯出**（`yyyyMMddTPCT貨櫃動態查詢.xlsx`）：ContainerNo、Date、Time、ContainerMovesDescription（貨櫃動態）、VesselVoyage（船名航次）、Company（船公司）、查詢結果（失敗時的訊息）。一個貨櫃可能有多筆動態。
- 不寫入資料庫。

## 常見問題

- **貨況查詢用速派新遞物流貨號查不到**：確認這組分提單號與物流貨號是否已上傳到這裡。
- **批量查詢速派新遞出現重複的物流貨號**：同一份資料上傳過不只一次，上傳時不會檢查重複。
- **TPCT 查詢很久或失敗**：每個貨櫃間隔 4 秒，請減少一次查詢的數量；TPCT 網站無法連線時，查詢結果欄會顯示失敗訊息。

## 常用查詢

以下 SQL 依程式整理，尚未在資料庫實際執行過。

```sql
-- 分提單號對應的速派新遞物流貨號（含重複上傳）
select TrackingNo as [分提單號], DeliveryNo as [物流貨號], UploadOpe as [上傳人員], UploadTime as [上傳時間]
from [jetf].[dbo].[ShenzhenCargo]
where TrackingNo = '請填分提單號'
order by UploadTime;

-- 重複上傳的對照資料
select TrackingNo as [分提單號], DeliveryNo as [物流貨號], count(*) as [筆數]
from [jetf].[dbo].[ShenzhenCargo]
group by TrackingNo, DeliveryNo
having count(*) > 1;
```
