# Telegram群組與通知

<!-- AI權限
Telegram → Telegram群組 | 群組:Line | jetf.TelegramGroup、jetf.TelegramSendMessageCainiao、jetf.TelegramSendMessageCoupang
-->

## 功能概要

- **涵蓋功能**：Telegram → Telegram群組。查看系統可以發送通知的 Telegram 群組，並發送測試訊息；也說明系統會自動發送哪些 Telegram 通知（海快稅金檢核、菜鳥、蝦皮、酷彭、拆袋備註）與發送時間。
- **業務說明**：排程依「群組代號」找出群組的 ChatId 再發送，發送時間與對象大多設定在資料表中。原本的 LINE 群組通知已改用 Telegram，這個選單以前的名稱是「LINE」。發給收件人的 LINE 與簡訊見「錯單發送簡訊」文件。
- **資料來源**：本文件依 2026-12-22 的程式整理，需預委任的預存程序內容已於同日從資料庫確認，其餘尚未確認資料現況。

## 功能與權限

| 選單 | 網址 | 權限 | 程式位置 |
| --- | --- | --- | --- |
| Telegram群組 | `/TelegramGroup/Index` | 沒有個別權限 | `JETFTAX/Controllers/TelegramGroupController.cs`、`Service/Services/TelegramGroup/TelegramGroupService.cs`、發送元件 `Lib/TelegramLibrary/TelegramBot.cs` |

選單要有「Telegram」選單群組的權限才會顯示（在權限畫面設定，程式內的代碼是 `Line`）。

## Telegram群組畫面

- 列出全部群組：代號、名稱、ChatId、建立人員、建立時間。
- **測試**：立即發送「測試」兩個字到該群組，群組的人都會看到。失敗時顯示 Telegram 回覆的原因。
- 畫面**不能新增、修改或刪除群組**，要由系統管理員在資料庫設定。

## 自動通知

| 通知 | 發送時間 | 內容 | 對象 |
| --- | --- | --- | --- |
| 海快稅金檢核 | 週一至週五 19:50 | 當天各作業區海運稅金資料最後的執行時間（不含連捷）；沒有時間代表當天還沒有資料 | 固定群組 `A0008` 海快通知 |
| 菜鳥資料檢查 | 08:00～18:50 每 10 分鐘檢查 | 某段時間菜鳥預報的接收、已回、未回、差異筆數（空運、海運） | 排程設定 `CainiaoCheck` |
| 菜鳥需預委任 | 08:50、11:50、14:50、16:50 檢查 | 菜鳥海運或空運，昨天與今天的總筆數、預先委任、委任確認、未回委任、實際未回 | 排程設定 `CainiaoNeed` |
| 蝦皮需預委任 | 同上 | 蝦皮空運，昨天與今天的預先委任、委任確認、實際未回 | 排程設定 `ShopeeNeed` |
| 酷彭 Manifest | 整天每 10 分鐘檢查 | 某段時間收到的件數、票數、G 類、X 類件數 | 排程設定 `Manifest` |
| 酷彭 Cargo Manifest | 同上 | 每個主號一則：件數、票數、主號、航班 | 排程設定 `CargoManifest` |
| 拆袋備註 | 掃描到有備註的袋號時立即發送 | 拆袋備註 | 固定群組，設定在 PDT 程式，**不讀 Telegram群組的設定** |

### 需預委任的筆數怎麼算

統計 00:00～23:59 建立的資料，昨天與今天分開計算。

| 欄位 | 菜鳥（海運、空運） | 蝦皮空運 |
| --- | --- | --- |
| 總筆數 | 菜鳥預申報中需要預委任（`TYPE = 'NEED'`）的不重複單號 | 沒有這一欄 |
| 預先委任 | 其中已有預委任紀錄的筆數 | 客戶「蝦皮空運_預委任」（`CN00102`）的空運預委任紀錄筆數 |
| 委任確認 | 預委任回覆碼為 `00` 或 `14` | 同左 |
| 未回委任 | 標記需預先申報，但回傳菜鳥的訊息不是「00：核准」或還沒有回傳 | 沒有這一欄 |
| 實際未回 | 預先委任 − 委任確認 | 同左 |

營收相關的報表也由排程發到 Telegram，規則寫在「營收報表」文件，要有營收功能的權限才能查詢。

### 菜鳥資料檢查的發送條件

- 差異 = 接收 − 已回 − 未回。
- **只有異常才發送**：接收或已回 ≤ 檢查筆數，或未回、差異 > 檢查筆數（`CheckCount`），空運或海運任一符合就發。沒有收到通知代表資料正常。
- 時段結束約 8 分鐘後才檢查，等待資料回覆。

### 排程設定

菜鳥、蝦皮設定在 `TelegramSendMessageCainiao`，酷彭在 `TelegramSendMessageCoupang`：

| 欄位 | 說明 |
| --- | --- |
| `SendName` | 通知種類，例如 `CainiaoCheck` |
| `GroupId` | 發送的群組代號，多個用逗號分隔，不可有空格 |
| `STime`、`ETime` | 統計時段（時分秒，例如 `090000`、`090959`）；**過了 `ETime` 才會發送** |
| `W1`～`W7` | 週一到週日是否發送，`1` 為發送 |
| `SendDate` | 最後發送日期，每筆設定一天只發一次 |
| `Type` | 菜鳥需預委任：`2` 海運，其他空運 |

- 發送失敗會在下次檢查時再試；連線問題會先自動重試 3 次。
- 一筆設定有多個群組時，**任何一個群組成功就算已發送**，失敗的群組當天不會補發。

## 常見問題

- **群組沒有收到通知**：
  1. 按「測試」確認群組可以收到。失敗通常是機器人不在群組、沒有發言權限，或群組升級後 ChatId 改變。
  2. 測試正常時，檢查排程設定的群組代號、星期與最後發送日期。
  3. 菜鳥資料檢查沒有異常時本來就不會發送；酷彭在該時段沒有資料時也不會發送。
- **要換群組或新增群組**：把機器人加入群組，取得 ChatId 後由系統管理員設定。拆袋備註的群組要另外改 PDT 程式的設定。
- **酷彭的多個時段都發到同一個群組**：程式目前只採用第一筆設定的群組代號，其他筆的設定不會生效。
- **海快稅金檢核有作業區沒有時間**：該作業區當天還沒有上傳或執行海運稅金資料，見「海運稅金資料上傳」文件。

## 主要資料表（`jetf.dbo`）

| 資料表 | 內容 |
| --- | --- |
| `TelegramGroup` | 群組代號 `GroupId`、名稱 `GroupName`、`ChatId` |
| `TelegramSendMessageCainiao` | 菜鳥、蝦皮通知排程 |
| `TelegramSendMessageCoupang` | 酷彭通知排程 |

機器人權杖不開放查詢。

## 常用查詢

以下 SQL 依程式整理，尚未在資料庫實際執行過。

```sql
-- 菜鳥、蝦皮通知的設定與最後發送日期
select SendName as [通知], GroupId as [群組代號], STime as [開始], ETime as [結束], SendDate as [最後發送日期],
       W1 as [一], W2 as [二], W3 as [三], W4 as [四], W5 as [五], W6 as [六], W7 as [日]
from [jetf].[dbo].[TelegramSendMessageCainiao]
order by SendName, ETime;

-- 酷彭通知的設定與最後發送日期
select SendName as [通知], GroupId as [群組代號], STime as [開始], ETime as [結束], SendDate as [最後發送日期]
from [jetf].[dbo].[TelegramSendMessageCoupang]
order by SendName, ETime;

-- 群組清單
select GroupId as [群組代號], GroupName as [群組名稱], CrtDateTime as [建立時間]
from [jetf].[dbo].[TelegramGroup]
order by GroupId;
```
