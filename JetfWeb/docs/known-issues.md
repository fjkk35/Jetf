# 已知程式問題

撰寫 AI 助手知識文件時，讀程式發現的問題。依 2026-12-21 的程式整理，**尚未連線資料庫驗證，也都還沒修正**。知識文件照目前的實際行為描述，修正後要一併更新對應的知識文件（`JETFTAX/App_Data/AiKnowledge/`）。

優先順序：**高** = 安全風險或會產生錯誤金額；**中** = 功能結果不正確或不一致；**低** = 限制或容易誤解。

## 總覽

| # | 優先 | 問題 | 位置 | 相關知識文件 |
| --- | --- | --- | --- | --- |
| 1 | 高 | 使用者輸入直接組進 SQL（SQL Injection） | 營業登記、申報人查詢、處置說明批次上傳（已結案）、CPT單一入口網站查詢 | 營業登記與申報人查詢、處置說明、CPT單一入口網站查詢 |
| 2 | 高 | 帳號密碼、金鑰寫在程式碼中 | 多個檔案，見第 2 項 | 多份 |
| 3 | 高 | 部分畫面與後端動作沒有權限檢查 | FTZ、TACT、營業登記、新營業登記、Ezway、工作天、CPT收單錯單狀況表、上傳速派及新遞物流貨號、TPCT貨櫃動態 | FTZ與TACT空運查詢、營業登記與申報人查詢、Ezway電子商務通關平台、工作天、CPT單一入口網站查詢、速派新遞物流貨號與TPCT貨櫃動態 |
| 4 | 高 | 新遞轉棧板的新竹代收金額，會被之後下載的物流代收檔覆蓋 | `SeaShenzhenFeeDownloadService.cs:48` | 新遞 |
| 5 | 中 | 新遞到付款應收比對沒有限定 `DATA_TYPE = '新遞'` | `SeaShenzhenCodTransfer.cs:59` | 新遞 |
| 6 | 中 | 新遞金額人工調整不會傳送新竹物流 | `SeaShenzhenFeeManualToDlvCodService.cs` | 新遞 |
| 7 | 中 | 捷豐稅金轉檔沒有銷帳鎖定 | `SeaShenzhenFeeTransferService.cs:31` | 新遞 |
| 8 | 中 | 淘寶圓通海運稅金的派件公司條件打錯字 | `CainiaoYtoSeaTaxService.cs:36` | 海運物流代收檔 |
| 9 | 中 | 萊爾富接收稅金明細表的接收日期欄寫錯 | `CainiaoHiLifeTaxDetailsService.cs:75` | 稅金報表與調整 |
| 10 | 中 | 海運一般檔的 G 類資料可能重複；特殊客戶（C）檔畫面沒有下載 | `DownloadSeaNewService.cs:135` | 海運物流代收檔 |
| 11 | 中 | G類資料上傳重傳同一天時，舊資料不會刪除 | `SeaTaxGUploadService.cs` | G類資料上傳 |
| 12 | 中 | 處置說明分類 6「待退運」各畫面不一致 | `BatchUploadProcessService.cs:254`、`CargoController.cs:380` | 處置說明 |
| 13 | 低 | 稅金查詢明細的「處置說明」區塊沒有資料 | `Views/SearchTax/Index.cshtml:468` | 稅金查詢 |
| 14 | 低 | 一次輸入太多筆時，因 SQL Server 限制而失敗 | 營業登記、批量查詢速派新遞、處置說明批次結案 | 營業登記與申報人查詢、貨況查詢、處置說明 |
| 15 | 低 | 空快錯單% 的分母只算有錯單的主號 | `EtlErrorWorkService.cs:81` | 空快錯單統計 |
| 16 | 低 | 批量查詢與錯單袋號的暫存資料不會清除 | `BatchSearchCargo2Service.cs`、`CargoService.cs`、`WorkLoadService.cs` | 貨況查詢、空快作業量與錯單上傳 |
| 17 | 中 | 班機派件送達上傳刪除「同月份」資料時不分年份 | `FlightArrivalUploadService.Persistence.cs:120` | 空快作業量與錯單上傳 |
| 18 | 中 | A03/B6F 上傳每次清空整張上傳表 | `FlightArrivalUploadService.Persistence.cs:63` | 空快作業量與錯單上傳 |
| 19 | 中 | 速派新遞物流貨號上傳不檢查重複 | `ShenzhenService.cs:65` | 速派新遞物流貨號與TPCT貨櫃動態、貨況查詢 |
| 20 | 中 | 海快錯單重傳會清空預委標記，B6F 已收單 / 未收單統計跟著改變 | `WorkLoadService.cs:387` | 海快錯單作業 |
| 21 | 中 | 後段報關費用的價格與客戶名單寫在程式中，且有幾處小錯 | `PostClearanceService.cs` | 後段報關費用 |
| 22 | 低 | 空快通關狀態彙總表的查驗比率用袋數除以件數 | `JETFTAX/Controllers/WorkLoadController.cs:548` | 海空快通關狀態彙總表 |
| 23 | 低 | TPCT貨櫃動態每查一個貨櫃固定等 4 秒 | `TpctContainerService.cs:123` | 速派新遞物流貨號與TPCT貨櫃動態 |
| 24 | 低 | CPT收單錯單狀況表選空運一律「查無資料」 | `CptStatusReportService.cs:41` | CPT單一入口網站查詢 |
| 25 | 低 | 空快客戶作業量報表殘留除錯程式 | `EtlCustomerWorkLoadReportService.cs:148` | 空快作業量與錯單上傳 |

以下路徑相對於 `JetfWeb/`。

## 1. 使用者輸入直接組進 SQL（高）

把使用者輸入用 `string.Format` / 字串插值組成 `INSERT INTO @Table VALUES ('…')`，沒有使用參數：

- `Service/Services/BusinessRegistry/BusinessRegistryService.cs:74`：營業登記的統一編號。
- `Service/Services/Importer/ImporterService.cs:149`、`:172`、`:197`、`:220`：申報人查詢的手機、身分證。
- `Service/Services/BatchUploadProcess/BatchUploadProcessService.cs:229`：處置說明批次上傳「已結案」的物流貨號（來自上傳的 Excel）。
- `Service/Services/CptTradeVan/CptTradeVanService.cs:1583`：CPT單一入口網站查詢「海運-收單查詢 / 錯單查詢(海快作業)」輸入的分提單號。

**影響**：輸入含單引號（'）時查詢失敗；也可能被用來執行任意 SQL。
**建議**：改用參數化查詢，例如 Dapper 的 `IN @List`（筆數多時配合分批），或專案既有的 `WhereBulkContains`。

## 2. 帳號密碼、金鑰寫在程式碼中（高）

以下位置把帳號、密碼或金鑰直接寫在程式碼裡（本文件不列出實際的值）：

| 用途 | 位置 |
| --- | --- |
| 新竹物流 EDI（新遞傳送） | `Service/Services/SeaShenzhenOriginal/SeaShenzhenHctClient.cs:24` |
| 萊爾富 SFTP | `Service/Services/CainiaoHiLifeTax/CainiaoHiLifeTaxService.cs:185` |
| 7-11 FTPS | `Service/Services/SevenElevenEtlTaxTax/SevenElevenEtlTaxTaxService.cs:377` |
| 捷利稅金 API 簽章密鑰 | `Service/Services/Job/TaxJob/TaxJobService.cs:25` |
| 稅單 PDF 內部 FTP | `JETFTAX/Controllers/CargoController.cs:89` |
| 簽收單內部 FTP | `JETFTAX/Controllers/CargoController.cs:129` |
| FTZ 倉儲網站預設登入 | `Service/Services/Ftz/FtzService.cs:97` |
| TACT 倉儲網站預設登入 | `Service/Services/Tact/TactService.cs:96` |
| Ezway 簽章與查詢結果解密金鑰 | `Service/Services/Ezway/EzwayApiService.cs:44` |
| 到貨異常圖片 SFTP | `Service/Services/ShipmentInboundCommon/ShipmentInboundExceptionImageStorageService.cs:15` |
| LINE 登入 Client Secret | `Service/Services/LineLogin/LineLoginService.cs:27` |

**影響**：任何能讀原始碼的人都能取得帳密；更換密碼要改程式重新部署。
**建議**：移到設定檔加密區段或資料庫設定表（可比照 `AiAssistantConfig` 的做法），並考慮更換已外流到版本紀錄的密碼。Ezway 的金鑰可能是平台前端固定值，需先確認是否屬於機密。

## 3. 權限檢查不完整（高）

- `JETFTAX/Controllers/FtzController.cs`、`TactController.cs`：完全沒有 `UserAuthorize`。任何登入者都能用公司帳號登入外部倉儲網站查資料。
- `JETFTAX/Controllers/BusinessRegistryController.cs`、`BusinessRegistryNewController.cs`：完全沒有 `UserAuthorize`。
- `JETFTAX/Controllers/EzwayController.cs`、`EzwaySeaController.cs`：只有 `Index` 檢查 `Ezway`，登入、查詢、匯出等動作沒有檢查。
- `JETFTAX/Controllers/WorkDayController.cs`、`WorkDayAreaController.cs`：查詢沒有檢查（修改有檢查）。
- `JETFTAX/Controllers/CptStatusReportController.cs`：選單設定 `CptTradeVan`，但 Controller 完全沒有 `UserAuthorize`。
- `JETFTAX/Controllers/ShenzhenController.cs`（上傳速派及新遞物流貨號，會寫入資料）、`TpctContainerController.cs`：完全沒有 `UserAuthorize`，選單也沒有設 `auth`。

**建議**：在 Controller 層級加上對應的 `UserAuthorize`，並確認選單的 `auth` 設定一致。

## 4. 新遞轉棧板的新竹代收金額被覆蓋（高）

- 轉棧板配送會把到付款應收（`FEE_MASTER_COD`）改成「新竹代收金額」（`SeaShenzhenPalletDeliveryService.cs:151`）。
- 之後下載「物流代收檔」時，`SeaShenzhenFeeDownloadService.cs:48` 以稅金資料的物流代收金額重新寫入同一物流貨號，未銷帳的應收會被改回物流代收金額，棧板的新竹代收金額就不見了。

**建議**：下載物流代收檔時，若該物流貨號有轉棧板配送紀錄，改用新竹代收金額或略過。

## 5. 新遞到付款應收比對沒有限定資料類型（中）

`Service/Services/SeaShenzhenOriginal/SeaShenzhenCodTransfer.cs:59` 只用物流貨號找 `FEE_MASTER_COD` 既有資料，沒有加 `DATA_TYPE = '新遞'`。同一物流貨號若有其他類型的應收資料，未銷帳時也會被改成新遞的金額。刪除（同檔 `DeleteUnreceivedRows`）有限定類型，兩邊不一致。

## 6. 新遞金額人工調整不會傳送新竹物流（中）

`Service/Services/SeaShenzhenOriginal/SeaShenzhenFeeManualToDlvCodService.cs` 修改金額後，沒有重設傳送狀態或呼叫新竹物流傳送，也不會直接更新到付款應收（要等下載上傳當天的物流代收檔）。「代收金額調整」則會傳送。需確認這是業務刻意的設計，還是遺漏。

## 7. 捷豐稅金轉檔沒有銷帳鎖定（中）

`Service/Services/SeaShenzhenOriginal/SeaShenzhenFeeTransferService.cs:31` 重新轉檔時沒有檢查銷帳（海運稅金轉檔有 `TaxTransferGuardService`）。已下載物流代收檔或已銷帳的日期仍可重轉，金額人工調整改過的稅金與手續費會被覆蓋。

## 8. 淘寶圓通海運稅金條件打錯字（中）

`Service/Services/CainiaoYtoSeaTax/CainiaoYtoSeaTaxService.cs:36`：`'N淘寶圓通C'` 應為 `N'淘寶圓通C'`。目前比對的字串是「N淘寶圓通C」，派件公司為「淘寶圓通C」的資料不會被選到。

## 9. 萊爾富接收稅金明細表的接收日期欄寫錯（中）

`Service/Services/CainiaoHiLifeTaxDetails/CainiaoHiLifeTaxDetailsService.cs:75`：解析出 `replyTime` 後，卻寫入 `replyTax.ToString("yyyy/MM/dd")`（金額欄位）。「萊爾富接收日期」欄的內容不正確，應改為 `replyTime.ToString("yyyy/MM/dd")`。

## 10. 海運一般檔與特殊客戶檔（中）

- `Service/Services/DownloadSeaNew/DownloadSeaNewService.cs:135`：一般檔沿用舊 SQL 的 `UNION ALL`，前段是「`Download = '1'` 且物流公司為新竹物流」，後段是 `SOURCE_TYPE = '2'`（G 類）。G 類資料若同時符合前段條件會出現兩次，金額重複。
- 服務有特殊客戶（客戶付款 C）檔的產生邏輯，但畫面的 3-1 下載按鈕只下載一般、特殊 D、無客戶三個檔。需確認 C 檔是否還要提供。

## 11. G類資料上傳重傳時舊資料不會刪除（中）

`Service/Services/SeaTaxGUpload/SeaTaxGUploadService.cs`：重新上傳同一天時，只處理這次檔案裡的派送單號，不會整天刪除重建。上次有、這次沒有的派送單號，G 類費用主檔仍保留。需確認業務是否預期「重傳 = 取代整天」。

## 12. 處置說明分類 6「待退運」不一致（中）

- 貨況查詢V2 明細可選 1～6（`JETFTAX/Views/SearchCargo/Detail.cshtml:427`）。
- 處置說明批次上傳只接受 1～5，填 6 會整批顯示「分類錯誤」（`Service/Services/BatchUploadProcess/BatchUploadProcessService.cs:254`）。
- 處置說明下載的分類選單沒有 6（`JETFTAX/Controllers/CargoController.cs:380`），只能用「全部」看到。

## 13. 稅金查詢明細的處置說明沒有資料（低）

`JETFTAX/Views/SearchTax/Index.cshtml:468` 只有空白區塊，沒有載入 `Process` 資料。要不是補上，就是移除這個區塊，避免使用者以為沒有處置說明。

## 14. 一次輸入太多筆會失敗（低）

- `INSERT ... VALUES` 一次最多 1,000 列：營業登記（`BusinessRegistryService.cs:74`）、處置說明批次結案（`BatchUploadProcessService.cs:229`）超過 1,000 筆會失敗。申報人查詢已限制 100 筆。
- Dapper `IN @List` 會展開成參數，SQL Server 上限約 2,100 個：批量查詢速派新遞（`BatchSearchShenzhenCargoService.cs:56`）。

修正第 1 項時一併處理。

## 15. 空快錯單% 的分母（低）

`Service/Services/EtlErrorWork/EtlErrorWorkService.cs:81` 的「傳輸筆數」只計算當天**有錯單的主號**在 `MAKELIST` 中的分提單號數，而且要求進倉日期等於錯單日期。錯單% 因此會比全體錯單率高。另外統計頁只計 A03、B6A、B6D、B6E、B6F 五欄，`ETL_PLINK_ERROR_CODE` 若加了其他代碼，明細有、統計沒有。需和使用單位確認計算方式。

## 16. 批量查詢與錯單袋號的暫存資料不會清除（低）

以下功能每次都把單號寫入資料表，只用來產生這一次的下載，程式沒有刪除，資料表會一直變大：

- 批量貨況查詢明細表（`Service/Services/BatchSearchCargo2/BatchSearchCargo2Service.cs`）與蝦皮預約入倉明細表（`Service/Services/CargoService.cs` 的 `InsertBatchSearchCargo2`）→ `jetf.dbo.BatchSearchCargo2`。
- 上傳空快錯單袋號（`Service/Services/WorkLoad/WorkLoadService.cs` 的 `InsertEtl_BagNo_Upload`）→ `jetf.dbo.ETL_BAGNO_UPLOAD`。

建議加入定期清除（例如 Hangfire 排程刪除 30 天前的資料）。

## 17. 班機派件送達上傳刪除同月份資料時不分年份（中）

`Service/Services/FlightArrivalUpload/FlightArrivalUploadService.Persistence.cs:120` 以 `DELETE FROM ARRIVE_UPLOAD WHERE MM = @MM` 刪除舊資料，`MM` 只有月份（上傳當月，例如 12）。2026 年 12 月上傳時，2025 年 12 月等所有年份的 12 月班機資料都會被刪除，空快客戶作業量報表查舊資料時就沒有班機時間。另外月份是依「上傳日」而不是班機日期，跨月補傳時會刪錯月份。

**建議**：改存年月（yyyyMM）或依班機日期判斷要刪除的範圍。

## 18. A03/B6F 上傳每次清空整張上傳表（中）

`FlightArrivalUploadService.Persistence.cs:63` 在寫入前 `TRUNCATE TABLE A03_B6F_UPLOAD`，只保留最後一次上傳的內容。若不同人分批上傳，前一批會被清掉；空快客戶作業量報表、FTZ/TACT 主號比對讀到的錯單也只剩最後一批。需確認業務是否預期「每次上傳都是完整清單」。

## 19. 速派新遞物流貨號上傳不檢查重複（中）

`Service/Services/ShenzhenService.cs:65` 每列直接新增到 `ShenzhenCargo`，重傳同一份檔案會產生重複資料。批量查詢速派新遞會列出重複的物流貨號，上傳後段報關費用的派件單號也會重複串接。

**建議**：以 分提單號 + 物流貨號 判斷，已存在就略過，或在資料表加唯一索引。

## 20. 海快錯單重傳會清空預委標記（中）

`Service/Services/WorkLoad/WorkLoadService.cs:387`：上傳海快錯單時，同 主號 + 分號 + 錯單訊息 已存在就更新，並把 `APPOINT` 設為空白。系統自動補的 B6F（`APPOINT = 'V'`，報表算「B6F(已收單)」）若再被檔案上傳一次，就會變成「B6F(未收單)」，而且之後自動補 B6F 時因為已有 B6F 不會再補回 V。需確認這是否為預期行為。

## 21. 後段報關費用的價格寫在程式中，且有幾處小錯（中）

`Service/Services/PostClearanceService.cs`：

- 報關費用1、移倉相關費用、派送手續費級距、改收客匯款的例外客戶，都依**客戶名稱字串**寫在程式中，調價或客戶改名都要改程式；名稱和 `SYS_CUST` 有一字不同就收不到報關費。建議改成資料表設定。
- `:615` 附近，非移倉的分支註解寫「EDI傳輸費」，程式卻再設一次 `RelocationCount = 0`，`EdiShippingFee` 沒有歸零（因為數量為 0，目前不影響金額）。
- `:404` 倉租條件寫了 `DataType == "TPCT"`，但外層已限定移倉、轉移倉，TPCT 的其他報關類別永遠不會算倉租；需確認原本意圖。
- 畫面的資料日期傳進 `InsertPostClearanceUpload`（`:212`），但沒有寫入資料庫。

## 22. 空快通關狀態彙總表的查驗比率單位不同（低）

`JETFTAX/Controllers/WorkLoadController.cs:548`：空運的「查驗比率 E/A」= 查驗**袋數** ÷ 入倉**件數**，分子分母單位不同，一袋多件時比率偏低。海運是件數 ÷ 件數。需和使用單位確認公式。

## 23. TPCT貨櫃動態每查一個貨櫃固定等 4 秒（低）

`Service/Services/TpctContainerService.cs:123` 每個貨櫃查完 `Thread.Sleep(4000)`，且整個查詢在同一個網頁請求內同步執行。貨櫃數量多時會超過網頁逾時，使用者拿不到檔案。可改成背景作業，或限制一次查詢的數量。

## 24. CPT收單錯單狀況表選空運一律「查無資料」（低）

`Service/Services/CptStatusReport/CptStatusReportService.cs:41`：只實作海運，畫面卻提供空運選項。建議隱藏空運選項，或補上空運的查詢。

## 25. 空快客戶作業量報表殘留除錯程式（低）

`Service/Services/EtlCustomerWorkLoadReport/EtlCustomerWorkLoadReportService.cs:148`：`var blno = details.Where(r => r.BlNo == "0H4PZ7HM")` 是寫死袋號的除錯程式，結果沒有使用，可以刪除。
