# 已知程式問題

撰寫 AI 助手知識文件時，讀程式發現的問題。依 2026-12-21 的程式整理，**都還沒修正**；第 1～25 項尚未連線資料庫驗證，第 26～33 項的資料表結構已從資料庫確認，第 34 項起依 2026-12-22 的程式整理、尚未驗證。知識文件照目前的實際行為描述，修正後要一併更新對應的知識文件（`JETFTAX/App_Data/AiKnowledge/`）。

優先順序：**高** = 安全風險或會產生錯誤金額；**中** = 功能結果不正確或不一致；**低** = 限制或容易誤解。以下依優先順序由高到低排列；編號是固定的識別編號，不代表順序。

## 總覽

| # | 優先 | 問題 | 位置 | 相關知識文件 |
| --- | --- | --- | --- | --- |
| 1 | 高 | 使用者輸入直接組進 SQL（SQL Injection） | 營業登記、申報人查詢、處置說明批次上傳（已結案）、CPT單一入口網站查詢、海快未收單明細、海快作業具結、海快後段建檔 | 營業登記與申報人查詢、處置說明、CPT單一入口網站查詢 |
| 2 | 高 | 帳號密碼、金鑰寫在程式碼中 | 多個檔案，見第 2 項 | 多份 |
| 3 | 高 | 部分畫面與後端動作沒有權限檢查 | FTZ、TACT、營業登記、新營業登記、Ezway、工作天、CPT收單錯單狀況表、上傳速派及新遞物流貨號、TPCT貨櫃動態、輸入外車交倉時間、刷槍作業差異表、接駁袋數統計表、海快後段報關系統（部分）、客戶管理、異常狀態（部分）、貨件出庫取消批量上傳、派送助理、錯單發送明細、客戶相對應平台、罐頭簡訊、Telegram群組 | FTZ與TACT空運查詢、營業登記與申報人查詢、Ezway電子商務通關平台、工作天、CPT單一入口網站查詢、速派新遞物流貨號與TPCT貨櫃動態 |
| 4 | 高 | 新遞轉棧板的新竹代收金額，會被之後下載的物流代收檔覆蓋 | `SeaShenzhenFeeDownloadService.cs:48` | 新遞 |
| 40 | 高 | 用錯單統計報表的明細檔上傳傳輸異動時，正確姓名與正確ID 會對調 | `SeaWorkErrorOrderReportService.cs:342`、`SeaTransRecordService.cs:84` | 海快未收單與傳輸異動、海快作業錯單與具結 |
| 59 | 高 | LINE 綁定手機沒有驗證，可以綁定別人的手機並收到對方的通知 | `LineLoginController.cs:62` | 錯單發送簡訊 |
| 5 | 中 | 新遞到付款應收比對沒有限定 `DATA_TYPE = '新遞'` | `SeaShenzhenCodTransfer.cs:59` | 新遞 |
| 6 | 中 | 新遞金額人工調整不會傳送新竹物流 | `SeaShenzhenFeeManualToDlvCodService.cs` | 新遞 |
| 7 | 中 | 捷豐稅金轉檔沒有銷帳鎖定 | `SeaShenzhenFeeTransferService.cs:31` | 新遞 |
| 8 | 中 | 淘寶圓通海運稅金的派件公司條件打錯字 | `CainiaoYtoSeaTaxService.cs:36` | 海運物流代收檔 |
| 9 | 中 | 萊爾富接收稅金明細表的接收日期欄寫錯 | `CainiaoHiLifeTaxDetailsService.cs:75` | 稅金報表與調整 |
| 10 | 中 | 海運一般檔的 G 類資料可能重複；特殊客戶（C）檔畫面沒有下載 | `DownloadSeaNewService.cs:135` | 海運物流代收檔 |
| 11 | 中 | G類資料上傳重傳同一天時，舊資料不會刪除 | `SeaTaxGUploadService.cs` | G類資料上傳 |
| 12 | 中 | 處置說明分類 6「待退運」各畫面不一致 | `BatchUploadProcessService.cs:254`、`CargoController.cs:380` | 處置說明 |
| 17 | 中 | 班機派件送達上傳刪除「同月份」資料時不分年份 | `FlightArrivalUploadService.Persistence.cs:120` | 空快作業量與錯單上傳 |
| 18 | 中 | A03/B6F 上傳每次清空整張上傳表 | `FlightArrivalUploadService.Persistence.cs:63` | 空快作業量與錯單上傳 |
| 19 | 中 | 速派新遞物流貨號上傳不檢查重複 | `ShenzhenService.cs:65` | 速派新遞物流貨號與TPCT貨櫃動態、貨況查詢 |
| 20 | 中 | 海快錯單重傳會清空預委標記，B6F 已收單 / 未收單統計跟著改變 | `WorkLoadService.cs:387` | 海快錯單作業 |
| 21 | 中 | 後段報關費用的價格與客戶名單寫在程式中，且有幾處小錯 | `PostClearanceService.cs` | 後段報關費用 |
| 26 | 中 | 物流銷帳紀錄與到付款應收資料表沒有任何索引 | 資料庫 `ReconciliationLogistics`、`FEE_MASTER_COD` | 物流銷帳、應收未收明細 |
| 27 | 中 | 物流銷帳（新竹物流以外）物流貨號對到多筆費用主檔時只銷第一筆 | `ReconciliationLogisticsService.cs:2806` | 物流銷帳 |
| 28 | 中 | 物流回款不足時明細仍標記已物流銷帳，補匯差額無法再銷 | `ReconciliationLogisticsService.cs:3519`、`:3654` | 物流銷帳 |
| 34 | 中 | 空快清關明細表遇到主號空白或沒有 X、G 類的主號時，整批下載失敗 | `EtlClearanceDetailsService.cs:276`、`:323` | 空快清關明細與B6F錯單G報表 |
| 35 | 中 | B6F錯單G報表只查到收單或通關方式其中一項時，另一項不會再查 | `EtlErrorGService.cs:300`、`:387` | 空快清關明細與B6F錯單G報表 |
| 36 | 中 | 掃貨上車簽收單明細頁漏列沒有客戶名稱的貨件；全部被排除時出錯 | `ScanCargoCustomerService.cs:221`、`:183` | 掃貨上車與接駁 |
| 37 | 中 | 出口航班上傳不檢查重複，跨日降落日期錯誤 | `ExportClearanceService.cs:124` | 上傳空運出口航班及出入倉時間 |
| 41 | 中 | 上傳傳輸異動一筆都沒讀到時仍顯示成功；下載的未收單明細無法直接上傳 | `SeaTransRecordService.cs:34`、`:69` | 海快未收單與傳輸異動 |
| 42 | 中 | 海快未收單的現場有貨、短到關聯條件寫錯 | `SeaUnreceivedOrderService.cs:1034`、`:1098`、`:1099`、`:1189`、`:1190` | 海快未收單與傳輸異動 |
| 43 | 中 | 海快具結在正確姓名空白時，進口人資料變成空白 | `SeaWorkRecognizanceService.cs:118` | 海快作業錯單與具結 |
| 45 | 中 | 海快後段轉移倉的報關費用使用「移倉費用」，轉移倉費用設定沒有作用 | `SeaClearanceService.cs:946` | 海快後段報關系統、海快正式報關基本資料 |
| 46 | 中 | 海快後段建檔不檢查檔案內重複 | `SeaClearanceCreateService.cs:289` | 海快後段報關系統 |
| 47 | 中 | 報驗行建檔用類別查詢時欄位來源可能寫錯 | `CustomsBrokerService.cs:67` | 海快正式報關基本資料 |
| 50 | 中 | 取消出庫不會復原已產生的到付款應收與費用主檔重出單號 | `ShipmentOutboundBatchImportRevokeService.cs:204` | 貨件撿貨出庫與倉庫狀態 |
| 51 | 中 | 有稅金的貨件重出時，重出運費與手續費沒有計入應收 | `ShipmentOutboundBatchImportService.cs:329`、`:348` | 貨件撿貨出庫與倉庫狀態 |
| 52 | 中 | 預先登記轉檔會用空白覆蓋退件原因、備註，也會覆蓋客服已處理的內容 | `ShipmentInboundProcessStageTransferJobService.cs:113` | 貨件回倉入庫與處理 |
| 55 | 中 | 捷利帳單中沒有托運資料的貨件，會合併成同一個空白地址計費，運費偏低 | `SjlBillingService.cs:302` | 捷利托運資料與帳單 |
| 56 | 中 | 捷利托運資料上傳的代收、件數等格式錯誤時存成空白，沒有提示 | `SjlBatchImportService.cs:375` | 捷利托運資料與帳單 |
| 57 | 中 | 捷利托運資料一次上傳約超過 2,100 筆會失敗 | `SjlBatchImportService.cs:484` | 捷利托運資料與帳單 |
| 60 | 中 | 錯單發送明細查不到迄日當天的資料，預設條件一定沒有結果 | `ErrorOrderSendDetailService.cs:26` | 錯單發送簡訊 |
| 61 | 中 | 錯單簡訊發送中斷後，整批仍是未發送，再按會重複發送 | `ErrorOrderSendService.cs:78` | 錯單發送簡訊 |
| 63 | 中 | 酷彭通知只用第一筆設定的群組，其他筆的群組代號沒有作用 | `ComponentJobService.cs:63`、`:108` | Telegram群組與通知 |
| 64 | 中 | Telegram 排程發送失敗可能被當成已發送，當天不會補發 | `CainiaoCheckJobService.cs:50` 等 | Telegram群組與通知 |
| 65 | 中 | TelegramPortalApi 發送訊息沒有驗證身分 | `TelegramPortalApi/Controllers/TelegramController.cs` | Telegram群組與通知 |
| 13 | 低 | 稅金查詢明細的「處置說明」區塊沒有資料 | `Views/SearchTax/Index.cshtml:468` | 稅金查詢 |
| 14 | 低 | 一次輸入太多筆時，因 SQL Server 限制而失敗 | 營業登記、批量查詢速派新遞、處置說明批次結案 | 營業登記與申報人查詢、貨況查詢、處置說明 |
| 15 | 低 | 空快錯單% 的分母只算有錯單的主號 | `EtlErrorWorkService.cs:81` | 空快錯單統計 |
| 16 | 低 | 批量查詢與錯單袋號的暫存資料不會清除 | `BatchSearchCargo2Service.cs`、`CargoService.cs`、`WorkLoadService.cs` | 貨況查詢、空快作業量與錯單上傳 |
| 22 | 低 | 空快通關狀態彙總表的查驗比率用袋數除以件數 | `JETFTAX/Controllers/WorkLoadController.cs:548` | 海空快通關狀態彙總表 |
| 23 | 低 | TPCT貨櫃動態每查一個貨櫃固定等 4 秒 | `TpctContainerService.cs:123` | 速派新遞物流貨號與TPCT貨櫃動態 |
| 24 | 低 | CPT收單錯單狀況表選空運一律「查無資料」 | `CptStatusReportService.cs:41` | CPT單一入口網站查詢 |
| 25 | 低 | 空快客戶作業量報表殘留除錯程式 | `EtlCustomerWorkLoadReportService.cs:148` | 空快作業量與錯單上傳 |
| 29 | 低 | 物流銷帳的應收金額用費用主檔總額，未扣除先前已銷帳的明細 | `ReconciliationLogisticsService.cs:2905` | 物流銷帳 |
| 30 | 低 | 代收銷帳上傳空快不檢查檔案內重複分號 | `ReconciliationAirService.cs:541`、`:657` | 代收銷帳上傳發票與空快 |
| 31 | 低 | 稅金物流貨號調整：人員代號未截斷、兩個資料庫分別提交 | `ReconciliationTaxDlvInvAdjustmentService.cs:344`、`:374` | 稅金物流貨號與客戶調整 |
| 32 | 低 | 稅金客戶調整比對區分大小寫、不記錄原客戶 | `ReconciliationTaxCustomerAdjustmentService.cs:319` | 稅金物流貨號與客戶調整 |
| 33 | 低 | 代收銷帳客戶群組的客戶代號不分海運、空運都不能重複 | `ReconciliationCustomerGroupService.cs:242` | 代收銷帳客戶群組與包稅客戶 |
| 38 | 低 | 上傳拆袋資料缺必填欄位的列直接略過，沒有提示 | `CCLWorkService.cs:192`、`:264` | 拆袋作業 |
| 39 | 低 | 接駁統計的蝦皮客戶代號、掃貨比對的原單起始日寫在程式中 | `TransferBagReportService.cs`、`ScanCargoCustomerService.cs:135` | 掃貨上車與接駁 |
| 44 | 低 | 海快錯單統計的預委筆數查詢失敗時當作 0，沒有提示 | `SeaWorkErrorOrderReportService.cs:728` | 海快作業錯單與具結 |
| 48 | 低 | 海快後段自動跳轉的條件依步驟 ID 寫在程式中，跳轉設定沒有維護畫面 | `SeaClearanceStep.cs:397` | 海快後段報關系統、海快正式報關基本資料 |
| 49 | 低 | 約 90 個程式檔是 Big5 編碼，換建置環境時中文判斷可能失效 | `SeaClearanceProcessorService.cs` 等 | 海快後段報關系統 |
| 53 | 低 | 入庫上傳略過日期錯誤的列、出庫上傳錯誤訊息不明確 | `ShipmentInboundBatchImportService.cs:117`、`ShipmentOutboundBatchImportService.cs:214` | 貨件回倉入庫與處理、貨件撿貨出庫與倉庫狀態 |
| 54 | 低 | 貨件回倉處理修改收件人、電話、地址、門市沒有編輯紀錄 | `ShipmentInboundProcessService.cs:155` | 貨件回倉入庫與處理、貨件紀錄與異常查詢 |
| 58 | 低 | 派送助理上傳只用第一列建立車次，駕駛固定 | `DeliveryAssistantService.cs:264` | 派送助理 |
| 62 | 低 | 錯單簡訊上傳略過空白列沒有提示，發送失敗不能單筆重發 | `ErrorOrderSendService.cs:351` | 錯單發送簡訊 |
| 66 | 低 | 通關主號數是「客戶 + 主號」的組數，一個主號有多個客戶時重複計算 | `IncomeController.cs`、`WorkLoadController.cs:208` 等 | 營收報表、海空快通關狀態彙總表 |
| 67 | 低 | 營收報表重新轉檔超過 119 天的日期時沒有重算，也沒有提示 | `SP_Insert_Income_Report_Sea.sql:20` | 營收報表 |
| 68 | 低 | 營收報表、營收總表及明細表以客戶名稱當頁籤名稱，特殊字元或重複會讓下載失敗 | `IncomeController.cs` | 營收報表 |
| 69 | 低 | 營收總表發送 Telegram 時只檢查第一張圖的結果 | `IncomeJobService.cs:272` | 營收報表 |
| 70 | 低 | 營收報表-到港日的客戶明細少算查不到包稅方式的收件人稅金 | 預存程序 `SP_Select_Income_ETA_Report_Day2` | 營收報表 |

以下路徑相對於 `JetfWeb/`。

## 1. 使用者輸入直接組進 SQL（高）

把使用者輸入用 `string.Format` / 字串插值組成 `INSERT INTO @Table VALUES ('…')`，沒有使用參數：

- `Service/Services/BusinessRegistry/BusinessRegistryService.cs:74`：營業登記的統一編號。
- `Service/Services/Importer/ImporterService.cs:149`、`:172`、`:197`、`:220`：申報人查詢的手機、身分證。
- `Service/Services/SeaUnreceivedOrder/SeaUnreceivedOrderService.cs:1048`、`:1119`、`:1209`：海快未收單明細輸入的主號、分提單號；`:1290` 是上傳的正確姓名、ID、電話（姓名含單引號時會直接失敗）。
- `Service/Services/SeaWorkRecognizance/SeaWorkRecognizanceService.cs:102`：海快作業具結輸入的主號。
- `Service/Services/CptTradeVan/CptTradeVanService.cs` 的 `GetCptSeaMainNumberDetails`：海快作業錯單上傳檔案中的分號。
- `Service/Services/SeaClearanceCreate/SeaClearanceCreateService.cs:278`、`:350`、`:453`：海快後段建檔上傳檔案中的主提單號、分提單號。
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
| 派送助理外部 API（dasgo）存取權杖，註解中還有一組舊的 | `Service/Services/DeliveryAssistant/DeliveryAssistantService.cs:29`、`:30` |
| LINE 官方帳號發送訊息權杖 | `Service/Services/ErrorOrderSend/ErrorOrderSendService.cs:29`、`JETFWebAPI/JETFWebAPI/Services/LineMessageService.cs:25` |
| 簡訊平台帳號密碼 | `Service/Services/SendPhoneMessageService.cs:78` |

**影響**：任何能讀原始碼的人都能取得帳密；更換密碼要改程式重新部署。
**建議**：移到設定檔加密區段或資料庫設定表（可比照 `AiAssistantConfig` 的做法），並考慮更換已外流到版本紀錄的密碼。Ezway 的金鑰可能是平台前端固定值，需先確認是否屬於機密。

## 3. 權限檢查不完整（高）

- `JETFTAX/Controllers/FtzController.cs`、`TactController.cs`：完全沒有 `UserAuthorize`。任何登入者都能用公司帳號登入外部倉儲網站查資料。
- `JETFTAX/Controllers/BusinessRegistryController.cs`、`BusinessRegistryNewController.cs`：完全沒有 `UserAuthorize`。
- `JETFTAX/Controllers/EzwayController.cs`、`EzwaySeaController.cs`：只有 `Index` 檢查 `Ezway`，登入、查詢、匯出等動作沒有檢查。
- `JETFTAX/Controllers/WorkDayController.cs`、`WorkDayAreaController.cs`：查詢沒有檢查（修改有檢查）。
- `JETFTAX/Controllers/CptStatusReportController.cs`：選單設定 `CptTradeVan`，但 Controller 完全沒有 `UserAuthorize`。
- `JETFTAX/Controllers/ShenzhenController.cs`（上傳速派及新遞物流貨號，會寫入資料）、`TpctContainerController.cs`：完全沒有 `UserAuthorize`，選單也沒有設 `auth`。
- `JETFTAX/Controllers/PdtScanCargoArrivalTimeController.cs`（輸入外車交倉時間，`:78` 會更新資料）、`TransferBagReportController.cs`：完全沒有 `UserAuthorize`，選單也沒有設 `auth`。
- `JETFTAX/Controllers/ScanCargoCustomerDiffController.cs`：選單設定 `ScanCargoCustomerDetails`，但 Controller 完全沒有 `UserAuthorize`。
- `JETFTAX/Controllers/SeaClearanceController.cs:427`、`:468`：儲存異常狀態、新增備註會寫入資料，沒有檢查。
- `JETFTAX/Controllers/SeaClearanceCustomerController.cs:73`、`:92`、`:111`：客戶新增、刪除、批次處理沒有檢查。
- `JETFTAX/Controllers/AbnormalStateController.cs:206`、`:228`：異常狀態詳細的新增、修改沒有檢查。
- `JETFTAX/Controllers/ShipmentOutboundBatchImportRevokeController.cs:33`：選單設定 `ShipmentOutboundBatchImport`，但 Controller 完全沒有 `UserAuthorize`，任何登入者都能取消出庫。
- `JETFTAX/Controllers/DeliveryAssistantController.cs`：完全沒有 `UserAuthorize`，選單也沒有設 `auth`。任何登入者都能匯出收件人姓名、電話、地址，並傳送資料到外部派送系統。
- `JETFTAX/Controllers/ErrorOrderSendDetailController.cs`、`ErrorOrderSendCustomerController.cs`、`ErrorOrderSmsMessageController.cs`：完全沒有 `UserAuthorize`，只靠選單群組隱藏。任何登入者都能用網址查收件人手機，或修改、刪除罐頭簡訊與平台對應。
- `JETFTAX/Controllers/TelegramGroupController.cs`：完全沒有 `UserAuthorize`，任何登入者都能用網址查看群組並發送測試訊息。

**建議**：在 Controller 層級加上對應的 `UserAuthorize`，並確認選單的 `auth` 設定一致。

## 4. 新遞轉棧板的新竹代收金額被覆蓋（高）

- 轉棧板配送會把到付款應收（`FEE_MASTER_COD`）改成「新竹代收金額」（`SeaShenzhenPalletDeliveryService.cs:151`）。
- 之後下載「物流代收檔」時，`SeaShenzhenFeeDownloadService.cs:48` 以稅金資料的物流代收金額重新寫入同一物流貨號，未銷帳的應收會被改回物流代收金額，棧板的新竹代收金額就不見了。

**建議**：下載物流代收檔時，若該物流貨號有轉棧板配送紀錄，改用新竹代收金額或略過。

## 40. 上傳傳輸異動時姓名與證號對調（高）

- `Service/Services/SeaWorkErrorOrderReport/SeaWorkErrorOrderReportService.cs:342`、`:343`：海快錯單明細第 26、27 欄（Z、AA）輸出「正確ID、正確姓名」。
- `Service/Services/SeaTransRecord/SeaTransRecordService.cs:84`、`:85`：上傳時第 26、27 欄讀成「正確姓名、正確ID」（和範例檔相同）。
- `:69` 的表頭檢查只看 A、B、X 三欄，這份報表剛好都符合，所以會正常讀取，但姓名存進 ID、ID 存進姓名，之後的可傳輸明細與具結也會跟著錯。

**建議**：報表欄位順序改成和範例檔一致，並在上傳時檢查 Y～AF 的表頭。

## 59. LINE 綁定手機沒有驗證（高）

`JETFTAX/Controllers/LineLoginController.cs:62` 的綁定動作不需登入，直接用前端送來的 `UserId` 與 `Phone` 更新：

- 沒有發送驗證碼確認手機是本人的，任何人都可以輸入別人的手機，之後該手機的錯單通知（平台、分提單號）會發到他的 LINE，真正的收件人收不到簡訊。
- 沒有確認 `UserId` 是目前登入 LINE 的人，知道別人的 LINE `UserId` 就能改掉對方綁定的手機。
- 同一手機可以綁定多個 LINE 帳號，發送時只取查到的第一個。

**建議**：綁定前發送簡訊驗證碼；`UserId` 改由伺服器端保存，不接受前端傳入；同一手機只保留最後一次綁定。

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

## 26. 物流銷帳紀錄與到付款應收資料表沒有任何索引（中）

2026-12-21 從資料庫確認：`jetf.dbo.ReconciliationLogistics`（約 118 萬筆）與 `jetf.dbo.FEE_MASTER_COD` 都是沒有主鍵、沒有索引的堆積表。物流銷帳每次上傳都依物流貨號或分提單號檢查是否已上傳過，查詢畫面依回款日期篩選，都要掃描全表；上傳又在 Serializable 交易中執行，資料量增加後會越來越慢，並可能鎖住其他作業。建議 `ReconciliationLogistics` 加上 `Id` 主鍵，以及 `(Company, DlvInv)`、`(Company, TrackingNo)`、`(RepaymentDate)` 索引；`FEE_MASTER_COD` 加上 `ID` 主鍵與 `DLV_INV`、`TRACKINGNO`、`SIGN_OUT_TIME` 索引。

## 27. 物流貨號對到多筆費用主檔時只銷第一筆（中）

`Service/Services/ReconciliationLogistics/ReconciliationLogisticsService.cs:2806`：新竹物流以外的物流公司，同一個比對鍵（物流貨號或分提單號）對到多筆費用主檔時，用 `group.First()` 取其中一筆銷帳，其餘不處理，結果仍顯示「比對成功」或金額差異。新竹物流則會用輔助單號縮小範圍，仍有多筆時標示「物流貨號重複」。建議其他物流公司也標示重複，交由人工確認。

## 28. 回款不足時明細仍標記已物流銷帳（中）

`ReconciliationLogisticsService.cs:3609` 起的分配邏輯：回款金額依序分配到明細，分配到的明細一律寫入 `ReconciliationLogisticsId`；`:3519` 取明細時又排除已有 `ReconciliationLogisticsId` 的明細。因此物流第一次少匯、之後補匯差額時，補匯的檔案會變成「無可銷帳金額」，只能人工處理。需和使用單位確認補匯的處理方式。

## 34. 空快清關明細表整批下載失敗（中）

`Service/Services/EtlClearanceDetails/EtlClearanceDetailsService.cs`：

- `:291`、`:323`、`:491` 對主號執行 `Insert(3, "-")`，主號空白時長度不足而出錯。程式原本有準備「無主號」的檔名與頁籤，但走不到。
- `:276` 取 X 類或 G 類的第一筆資料，主號下完全沒有 X2、X3、G1 時為 null 而出錯。

任一主號出錯，整個 zip 都無法下載。

## 35. B6F錯單G報表的收單狀態不會補查（中）

`Service/Services/EtlErrorG/EtlErrorGService.cs:300`：GB321 只查到收單日期或通關方式其中一項時，另一項寫入空字串；`:387` 只查 `PRO_TYPE` 或 `CLEARANCE_TYPE` 為 NULL 的資料，所以之後不會再查。建議沒有查到的欄位維持 NULL。

## 36. 掃貨上車簽收單明細頁漏列（中）

`Service/Services/ScanCargoCustomer/ScanCargoCustomerService.cs`：

- `:221` 客戶名稱為 NULL 時用空字串篩選，選不到資料；`:225` 只處理派件公司與客戶都是 NULL 的情形。因此有派件公司但沒有客戶（或相反）的貨件，不會出現在明細頁，但會計入簽收單件數。
- `:183` 所有條碼都被排除為空快回倉時，`CopyToDataTable()` 沒有資料列而出錯。

## 37. 出口航班上傳（中）

`Service/Services/ExportClearanceService.cs`：

- 每次上傳都新增，重新上傳會有重複的航班與清關資料。
- `:124` 降落時間使用航班日期組合，跨日抵達的航班降落日期少一天。
- `:138`、`:192` 沒有略過空白列，清關工作表有格式過的空白列時會因轉換失敗而整批取消。

## 41. 上傳傳輸異動沒有讀到資料仍顯示成功（中）

`Service/Services/SeaTransRecord/SeaTransRecordService.cs:34`：表頭不符時清單是空的，仍回傳成功。未收單明細（`SeaUnreceivedOrderService.cs:219`）後來多了「預委回覆代碼」欄，欄位往後移一欄，直接拿來上傳就會遇到。另外主號、分提單號對不到資料時也沒有提示。

**建議**：依表頭名稱讀取，沒有資料時回報錯誤，並回傳實際更新筆數。

## 42. 海快未收單的關聯條件（中）

`Service/Services/SeaUnreceivedOrder/SeaUnreceivedOrderService.cs`：

- `:1034`、`:1098`、`:1189` 現場有貨 `SeaSiteCargo f` 的條件寫成 `a.MainNumber = e.MainNumber`（e 是拆櫃紀錄），應為 `f.MainNumber`。
- `:1099`、`:1190` 短到 `SeaShortCargo g` 同樣寫成 `e.MainNumber`，應為 `g.MainNumber`（未收單明細 `:1035` 是正確的）。

結果：沒有拆櫃紀錄的主號，現場有貨與短到日期都是空白；不同主號有相同分號時會帶錯或重複列出。

## 43. 海快具結進口人空白（中）

`Service/Services/SeaWorkRecognizance/SeaWorkRecognizanceService.cs:118`：只要有上傳人員 `UploadOpe` 就改用正確姓名、ID、電話，沒有檢查正確姓名是否有值。客服只填處置說明就上傳時，具結的進口人會變空白。可申報明細（`SeaUnreceivedOrderService.cs:1315`）是判斷正確姓名有值才取代，建議一致。

## 45. 轉移倉的報關費用（中）

`Service/Services/SeaClearance/SeaClearanceService.cs:945`、`:946`：報關方式「轉移倉」取 `MoveWarehouseFee`（移倉費用），應為 `TransferWarehouseFee`。`:894` 已經把轉移倉費用查出來，但沒有使用，看起來是複製時漏改。需和使用單位確認後修正，會影響匯出 Excel 的報關費用1。

## 46. 海快後段建檔檔案內重複（中）

`Service/Services/SeaClearanceCreate/SeaClearanceCreateService.cs:289` 只比對資料庫中已建檔成功的資料。同一個檔案中有兩列相同的主提單 + 分提單時，兩列都會建檔成功，報關系統會出現兩筆。

## 47. 報驗行類別查詢（中）

`Service/Services/CustomsBroker/CustomsBrokerService.cs:67`：類別條件寫成 `cb.Category`（公司資料表），但類別存在聯絡人資料表 `CustomsBrokerContact`（同檔 `:258`，新增公司時也沒有寫入類別），應為 `cbc.Category`。公司資料表若沒有這個欄位，查詢會直接出錯。待連線資料庫確認。

## 50. 取消出庫沒有復原帳務資料（中）

`Service/Services/ShipmentOutboundBatchImportRevoke/ShipmentOutboundBatchImportRevokeService.cs:204` 只清除 `ShipmentInbound` 的出庫資料。出庫時可能已新增 `FEE_MASTER_COD`（重出運費 + 手續費）或寫入 `FEE_MASTER.OutboundTrackingNo`，取消後都還在：到付款應收未收明細會多一筆收不到的應收；之後用另一個新單號重新出庫，又會再新增一筆。

**建議**：取消時一併刪除尚未銷帳的 `FEE_MASTER_COD`（`IsShipmentInbound = 1` 且物流貨號相同），並清除費用主檔的重出單號；已銷帳的不允許取消。

## 51. 重出運費與手續費沒有計入應收（中）

`Service/Services/ShipmentOutboundBatchImport/ShipmentOutboundBatchImportService.cs`：`:329` 只有稅金、報關費、到付款都是 0 時才新增重出運費的應收；`:348` 有稅金等金額時只更新費用主檔的重出單號，沒有增加應收金額。但給派件公司的代收款總金額包含運費與手續費，物流銷帳會出現「回款金額大於明細應收金額」，差額沒有對應的應收。需和會計確認是否為預期做法。

## 52. 預先登記轉檔覆蓋既有內容（中）

`Service/Services/Job/ShipmentInboundProcessStageTransferJob/ShipmentInboundProcessStageTransferJobService.cs`：

- `:113`、`:114` 不論登記內容是否空白，都覆蓋貨件的退件原因與備註，入庫檔案填的內容會被清掉。
- `:82` 只檢查貨件尚未出庫，沒有檢查客服是否已經處理，也沒有檢查編輯鎖定。

舊值都有寫入編輯紀錄，可以查回。**建議**：登記為空白時保留原內容；客服已處理的貨件不自動覆蓋。

## 55. 捷利帳單沒有托運資料時運費偏低（中）

`Service/Services/SjlBilling/SjlBillingService.cs:302` 以「清關日 + 地址」分組套用最低收費 300 元。沒有上傳捷利托運資料的貨件，地址是空白、材積與重量當成 0（`:172`），同一天的這些貨件會被當成同一個地址：例如 10 個不同收件人的貨只收 10 × 55 = 550 元，正常應各自套用最低收費 300 元。帳單沒有任何提示。

**建議**：下載時列出沒有托運資料的運送編號，或地址空白時逐筆計算。

## 56. 捷利托運資料上傳沒有檢查部分欄位格式（中）

`Service/Services/SjlBatchImport/SjlBatchImportService.cs:375` 解析派送日、其他費用、代收、件數失敗時回傳空值，但驗證（`:442`、`:447`）只檢查材積與重量，所以會存成空白，重新上傳時也會蓋掉原本正確的值。代收是派送助理應收款的備用來源，空白時會變成 0，可能少收款。

**建議**：四個欄位比照材積、重量檢查格式。

## 57. 捷利托運資料一次上傳筆數過多會失敗（中）

`Service/Services/SjlBatchImport/SjlBatchImportService.cs:484` 用 `IN @JetfSerials` 查詢已存在的單號，Dapper 會把每個單號展開成一個參數，超過 SQL Server 2,100 個參數的上限就會失敗。多個檔案是合併處理，更容易超過。資料不會寫入一半，但使用者只會看到英文錯誤訊息。捷利托運資料查詢輸入過多單號也有同樣情況。

**建議**：查詢分批執行（例如每 1,000 筆）。

## 60. 錯單發送明細查不到迄日當天（中）

`Service/Services/ErrorOrderSendDetail/ErrorOrderSendDetailService.cs:26` 用 `CrtDateTime between @StartDate and @EndDate`，傳入的日期沒有時間，只比對到迄日 00:00。畫面預設起迄都是今天，直接查詢一定沒有資料。查詢也沒有排除已刪除的批次。

**建議**：改為小於迄日加 1 天，並排除 `IsDelete = 1`。

## 61. 錯單簡訊發送中斷會重複發送（中）

`Service/Services/ErrorOrderSend/ErrorOrderSendService.cs:78` 逐筆發送，全部完成後才把批次更新為已發送（`:93`）。筆數多超過 10 分鐘（`Web.config` 的 `executionTimeout`）、網站重新啟動或更新資料庫失敗時，批次仍是未發送；再按一次會重發**全部**明細，沒有略過已發送的。

**建議**：發送時只取 `IsSend = '0'` 的明細，並改為背景執行。

## 63. 酷彭通知只用第一筆設定的群組（中）

`Service/Services/Job/ComponentJob/ComponentJobService.cs:63`、`:108` 在迴圈中取 `dt.Rows[0]["GroupId"]`，應該是 `dt.Rows[i]`。同一次檢查有多筆排程要發送時，全部發到第一筆的群組。菜鳥的排程沒有這個問題。

## 64. Telegram 排程發送失敗可能被當成已發送（中）

`CainiaoCheckJobService.cs:50`、`CainiaoNeedJobService.cs:59`、`:103`、`ComponentJobService.cs:50`、`:94`（都在 `Service/Services/Job/`）的 `success` 宣告在迴圈外，沒有逐筆重設：

- 前一筆排程發送成功後，後面的即使失敗也會更新 `SendDate`，當天不會再發。
- 同一筆有多個群組時，任何一個成功就算成功，失敗的群組不會補發，也沒有紀錄。

**建議**：每筆排程重設 `success`，並記錄失敗的群組。

## 65. TelegramPortalApi 沒有驗證身分（中）

`TelegramPortalApi/TelegramPortalApi/Controllers/TelegramController.cs` 的 `SendMessage` 只要傳入群組代號就會用公司的機器人發送文字或圖片，程式中沒有驗證呼叫者。需確認這個 API 是否只有內部網路能連線；若對外開放，任何人都能假冒系統發送通知。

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

## 22. 空快通關狀態彙總表的查驗比率單位不同（低）

`JETFTAX/Controllers/WorkLoadController.cs:548`：空運的「查驗比率 E/A」= 查驗**袋數** ÷ 入倉**件數**，分子分母單位不同，一袋多件時比率偏低。海運是件數 ÷ 件數。需和使用單位確認公式。

## 23. TPCT貨櫃動態每查一個貨櫃固定等 4 秒（低）

`Service/Services/TpctContainerService.cs:123` 每個貨櫃查完 `Thread.Sleep(4000)`，且整個查詢在同一個網頁請求內同步執行。貨櫃數量多時會超過網頁逾時，使用者拿不到檔案。可改成背景作業，或限制一次查詢的數量。

## 24. CPT收單錯單狀況表選空運一律「查無資料」（低）

`Service/Services/CptStatusReport/CptStatusReportService.cs:41`：只實作海運，畫面卻提供空運選項。建議隱藏空運選項，或補上空運的查詢。

## 25. 空快客戶作業量報表殘留除錯程式（低）

`Service/Services/EtlCustomerWorkLoadReport/EtlCustomerWorkLoadReportService.cs:148`：`var blno = details.Where(r => r.BlNo == "0H4PZ7HM")` 是寫死袋號的除錯程式，結果沒有使用，可以刪除。

## 29. 物流銷帳的應收金額用費用主檔總額（低）

`ReconciliationLogisticsService.cs:2905`：畫面與 Excel 的應收金額、差異用費用主檔 `TO_DLV_COD`，但實際分配只針對尚未物流銷帳的明細。同一主檔下部分明細先前已銷帳時，差異會和實際分配不一致。

## 30. 代收銷帳上傳空快不檢查檔案內重複分號（低）

`Service/Services/ReconciliationAir/ReconciliationAirService.cs:541` 只檢查欄位格式；`:657` 先刪除資料庫中同分號的資料，再新增檔案內所有列。檔案內同一分號出現兩次時會寫入兩筆，包稅客戶明細下載只取其中一筆。建議比照發票上傳，檔案內重複時整批失敗。

## 31. 稅金物流貨號調整的人員代號與交易（低）

`Service/Services/ReconciliationTaxDlvInvAdjustment/ReconciliationTaxDlvInvAdjustmentService.cs`：

- `:344` 成功流程的上傳人員沒有截成 10 字（驗證失敗流程有截），`FEE_MASTER_DLVINV_MODIFY.CreatedUserId` 只有 10 字，帳號超過 10 字時整批失敗。
- `:374` 先提交 `DATA_CENTER`（空運原單）再提交 `jetf`（費用資料）；第二個提交失敗時，原單物流貨號已改、費用資料沒改。

## 32. 稅金客戶調整的比對與紀錄（低）

`Service/Services/ReconciliationTaxCustomerAdjustment/ReconciliationTaxCustomerAdjustmentService.cs:319`：資料庫查詢不分大小寫，但程式再比對時用 `==`（區分大小寫、不去除空白），單號大小寫或空白不同時顯示「查無資料」；物流貨號調整則不分大小寫。另外修改紀錄 `FEE_MASTER_CUSTOMER_MODIFY` 只存新客戶代號，沒有原客戶代號，無法追查改前是誰。

## 33. 代收銷帳客戶群組的客戶代號不分海運、空運（低）

`Service/Services/ReconciliationCustomerGroup/ReconciliationCustomerGroupService.cs:242` 檢查「客戶已加入其他群組」時不分類型，資料表 `ReconciliationCustomerGroupDetail.CustCode` 也有唯一索引。海運客戶代號與空運舊代碼相同時，兩者不能分別加入海運、空運群組；應收未收明細與包稅明細依客戶代號找群組時也不分類型。

## 38. 上傳拆袋資料略過不完整的列（低）

`Service/Services/CCLWorkService.cs:192`（空運）、`:264`（海運）：必填欄位沒有填齊的列直接略過，只顯示讀到的筆數，使用者不容易發現漏傳。建議列出略過的列號。

## 39. 掃貨相關條件寫在程式中（低）

- `Service/Services/TransferBagReport/TransferBagReportService.cs`：蝦皮 7 個客戶代號寫在 SQL 中，新增客戶要改程式。
- `Service/Services/ScanCargoCustomer/ScanCargoCustomerService.cs:135`、`:136`、`:148`、`:149`：只比對 2026-01-01 以後建立的空運原單，之後需要手動調整。

## 44. 預委筆數查詢失敗沒有提示（低）

`Service/Services/SeaWorkErrorOrderReport/SeaWorkErrorOrderReportService.cs:728`：平行查詢 `VIEW_SEA_MAIN_COUNT` 時例外被忽略，該主號的 B6F(已收單) 變成 0，也沒有寫紀錄。

## 48. 自動跳轉條件寫在程式中（低）

`Service/Services/SeaClearance/SeaClearanceStep.cs:397` 依步驟 ID（2、7、17、18、20、22）與步驟詳細 ID（25、74、83）判斷必要條件；下一步與跳轉條件存在 `Step`、`StepCondition`，但步驟管理畫面沒有維護功能。步驟刪除後重建會得到新的 ID，條件就不會生效。

## 49. 程式檔編碼不一致（低）

`Service` 專案約有 90 個 `.cs` 檔是 Big5 編碼，大多是 Model 註解，但 `Service/Services/SeaClearance/SeaClearanceProcessorService.cs` 有中文判斷（移倉、轉G1、轉移倉）。目前在繁體中文 Windows 建置結果正確（2026-12-22 檢查 `Service.dll` 沒有亂碼字串）；若改在英文 Windows、Linux 或 CI 建置，中文會變亂碼，負責人就帶不出來。建議統一轉成 UTF-8 with BOM。

## 53. 入庫、出庫上傳的提示不足（低）

- `Service/Services/ShipmentInboundBatchImport/ShipmentInboundBatchImportService.cs:117`：入庫日期空白或格式錯誤的列直接略過，沒有列在失敗明細。
- `Service/Services/ShipmentOutboundBatchImport/ShipmentOutboundBatchImportService.cs:200` 只查詢有處理方式的貨件，客服還沒處理時，`:214` 顯示「找不到該原單號或該單號已出庫」，容易誤會。同一檔案內原單號重複也沒有檢查，會以最後一列為準。

## 54. 收件資料修改沒有紀錄（低）

`Service/Services/ShipmentInboundProcess/ShipmentInboundProcessService.cs:155`：修改收件人、電話、地址、門市、重出派件公司、運費時沒有寫入編輯紀錄，但預先登記轉檔有寫，兩邊不一致，發生糾紛時查不到修改前的地址。

## 58. 派送助理只用第一列建立車次（低）

`Service/Services/DeliveryAssistant/DeliveryAssistantService.cs:264` 的車次編號與到貨日期取 Excel 第一列，檔案內有多個車次編號時，全部單號仍會放進第一個車次，沒有檢查或提示。`:284` 的駕駛帳號固定，Excel 改了駕駛也不會影響車次。

## 62. 錯單簡訊的提示與重發（低）

- `Service/Services/ErrorOrderSend/ErrorOrderSendService.cs:351`：手機、客戶、分提單號任一空白的列直接略過，沒有列出。
- 手機號碼沒有檢查格式，錯誤的號碼要發送後才知道。
- 發送失敗的明細沒有重發功能；LINE 失敗改發簡訊時，LINE 的失敗原因會被簡訊結果覆蓋。

## 66. 通關主號數重複計算（低）

海快、空快通關狀態彙總表的「通關主號數」用 `g.Count()` 計算預存程序 `SP_Select_Income_Details_Report` 的列數，但該預存程序依入倉日、倉儲、**客戶**、主號分組。一個主號有兩個客戶時會算成 2。2026-12-22 查最近 14 天到港的 302 個主號都只有一個客戶，目前影響很小。位置：`JETFTAX/Controllers/IncomeController.cs`（營收總表及明細表）、`JETFTAX/Controllers/WorkLoadController.cs:208`、`:231`、`:458`、`:482`（海空快通關狀態彙總表）、`Service/Services/Job/IncomeJob/IncomeJobService.cs`（Telegram 圖片）。

**建議**：改為計算不重複的 `MAINNUMBER`。需先確認使用者要的是主號數還是「客戶 + 主號」數。

## 67. 營收超過 119 天無法重新轉檔且沒有提示（低）

`SQL/SP_Insert_Income_Report_Sea.sql:20` 對 120 天以前的日期直接 `RETURN`，空快的 `SP_Insert_Income_Report_Air` 也相同。畫面選「重新轉檔：是」仍會正常下載，使用者不知道資料沒有重算。

**建議**：畫面或下載結果提示哪些日期沒有重新計算。

## 68. 客戶名稱當頁籤名稱可能讓下載失敗（低）

`JETFTAX/Controllers/IncomeController.cs` 的營收報表-到港日、營收總表及明細表用客戶名稱建立頁籤，並直接組進 `DataTable.Select` 條件（依程式推論，尚未實際重現）：

- 名稱含 `'` 時篩選條件語法錯誤；含 `/`、`?`、`*`、`[`、`]`、`:` 時不能當頁籤名稱。
- 名稱超過 31 字時會被截斷，截斷後相同就重複；名稱是空字串時頁籤名稱「總表」和原本的總表重複。
- 這兩個動作沒有攔截錯誤，失敗時畫面沒有說明原因。

**建議**：頁籤名稱先去除特殊字元並處理重複，篩選改用 LINQ。

## 69. 營收總表 Telegram 發送結果只檢查第一張圖（低）

`Service/Services/Job/IncomeJob/IncomeJobService.cs:272` 連續發送三張圖，只用第一張的結果判斷成功。海快或空快日統計表發送失敗時仍會更新 `SendDate`，當天不會補發。多個群組時也有第 64 項的問題。

**建議**：三張都成功才算成功，並記錄失敗的群組。

## 70. 到港日客戶明細少算收件人稅金（低）

預存程序 `SP_Select_Income_ETA_Report_Day2`（「{客戶}明細」頁籤）的收件人應付稅金只加總包稅方式 `N`、`D`，沒有包含查不到包稅方式（NULL）的稅金；總表、倉儲總表用的其他三支都有包含，所以兩邊合計不同。2026-12-22 查到 116 筆這種資料。

**建議**：條件加上 `INCLUDE_TAX is null`，和其他三支一致。
