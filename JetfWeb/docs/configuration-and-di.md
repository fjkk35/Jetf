# JetfWeb 設定與依賴注入

## 部署設定

網站由 `JETFTAX/Infrastructure/JetfSettings.cs` 讀取 `appsettings.json` 的下列設定。若要依環境覆寫，請在網站執行程序設定同名且帶有 `JETF_` 前綴的環境變數，例如 `JETF_DefaultConnection`。空白環境變數會回退至 `appsettings.json`。變更後請回收 IIS 應用程式集區，讓網站和 Hangfire 同時套用。

| 設定鍵 | appsettings.json 位置 | 用途及預設行為 |
| --- | --- | --- |
| `DefaultConnection` | `ConnectionStrings` | 必填。供 JetfDbContext、ADO.NET、Dapper 與 Telegram 查詢使用。 |
| `HangfireEnabled` | 最上層 | 是否執行排程，只有 `true` 才執行。正式站在 `appsettings.Production.json` 設為 `true`；本機與測試站在 `appsettings.Development.json`、`appsettings.Test.json` 設為 `false`。三者都不受 `appsettings.json` 影響。 |
| `HangfireConnection` | `ConnectionStrings` | 選填，預設使用主連線。`HangfireEnabled` 為 `false` 時不使用。 |
| `SsoLoginSecretKey` | 最上層 | URL 單一登入需要的簽章密鑰。沒有有效設定時無法使用單一登入。 |
| `DebugAttachmentDirectory` | 最上層 | Debug 處置附件目錄，預設為 `F:\UploadProcess`。 |
| `AttachmentDirectory` | 最上層 | 處置附件目錄。Release 預設為 `D:\UploadProcess`，Test 在 `appsettings.Test.json` 設為 `D:\UploadProcess_Test`。 |

`DataCenterDbContext` 固定沿用 `DefaultConnection` 的伺服器、驗證方式及其他連線選項，僅將 `Initial Catalog` 改為 `DATA_CENTER`。既有跨資料庫 SQL 使用 `[jetf].[dbo]` 和 `[DATA_CENTER].[dbo]` 等完整名稱，更換主連線時請確認該連線能存取這兩個資料庫。

連線字串沒有寫 `Encrypt` 時不加密，由 `JetfSettings` 補上；`Microsoft.Data.SqlClient` 預設要求加密並驗證憑證，內部 SQL Server 沒有受信任的憑證會連不上。要加密時在連線字串寫 `Encrypt=True`，並安裝憑證或加上 `TrustServerCertificate=True`。

## 建置組態與部署

| 組態 | 用途 | 排程 | 設定檔 |
| --- | --- | --- | --- |
| Debug | 本機開發，自動登入 | 不執行 | `appsettings.json`，再由 `appsettings.Development.json` 覆寫 |
| Test | 測試站 | 不執行 | `appsettings.json`，再由 `appsettings.Test.json` 覆寫 |
| Release | 正式站 | 執行；不要在本機以此組態執行網站 | `appsettings.json`，再由 `appsettings.Production.json` 覆寫 |

- 組態在建置時決定，不受主機的 `ASPNETCORE_ENVIRONMENT` 影響。
- 測試站發行前要在 `appsettings.Test.json` 填入測試資料庫連線；留空時網站不會啟動，避免誤連正式資料庫。
- 主機需要安裝 ASP.NET Core 10 Hosting Bundle。IIS 應用程式集區的 .NET CLR 版本選「沒有 Managed 程式碼」，並設定為 64 位元。
- 發行時使用 `JETFTAX/Properties/PublishProfiles` 的 `FolderProfile`（正式站）或 `TestProfile`（測試站）。
- Session 存在伺服器記憶體，更新或回收網站後使用者需要重新登入。
- 網站執行中會鎖住 DLL，不能像升級前一樣直接覆蓋檔案。更新前先停止應用程式集區，或在網站資料夾放入 `app_offline.htm`，複製完成後再啟動或刪除該檔。
- 第一次上線請使用新的資料夾，不要覆蓋在升級前的網站上；舊資料夾保留，需要時可切換回去。應用程式集區帳號需要能寫入網站資料夾（`Log`、`ExportTemp`、`UploadFIle`）與處置附件目錄。
- 需要和舊站並行比對時，先把 `appsettings.Production.json` 的 `HangfireEnabled` 改成 `false`；排程會傳送資料給外部系統並發送通知。正式切換並停止舊站後，再改成 `true` 並回收應用程式集區。
- 排程停止期間錯過的次數，重新開啟後會全部補執行（`MisfireHandlingMode.Strict`）。例如每 10 分鐘一次的排程停一天，會補跑 144 次，因此新舊兩站都沒有執行排程的時間要盡量短。
- 測試站與正式站可放在同一台主機，兩站的登入 Cookie 名稱不同，不會互相登出。

## 新增服務或排程

`JETFTAX/App_Start/DependencyConfig.cs` 建立 Autofac 容器，MVC 和 Hangfire 共用。和網站要求有關的註冊（Controller、登入者、Session）放在這裡；資料庫、檔案、外部連線與服務的註冊放在 `ServiceRegistration.cs`。容器由 `Program.cs` 建立，網站結束時釋放。

- Controller 由 `Program.cs` 的 `AddControllersAsServices` 註冊。每次要求都會建立新實例。
- Service 組件的 `Service.Services` 命名空間及其子命名空間內，以 `Service` 或 `Api` 結尾的具體類別會自動註冊為自身型別。需要介面對應或不同生命週期時，在 `ServiceRegistration` 明確註冊。
- `Lib/JetfService` 的共用服務（例如 `SjlWarehouseNoticeService`）不在自動註冊範圍，由 `ServiceRegistration.AddDatabase` 註冊，與同一作用域的其他服務共用 `JetfDbContext`。
- 新增 `JobService` 時，將執行時間與方法加入 `App_Start/HangfireJobs.cs`，並更新測試基準檔 `jobs.txt`。排程執行時不沿用 MVC 登入者及外部系統 Session。
- HTTP 用戶端透過 `ServiceRegistration.AddHttpClients` 加入 `IHttpClientFactory`。Microsoft 的服務註冊會匯入同一個 Autofac 容器。

## 連線生命週期

每次 HTTP 要求或背景工作都有獨立作用域。同一作用域共用各自的 JetfDbContext 與 DataCenterDbContext（位於 `Lib/JetfData.EFCore`，由 `ServiceRegistration.AddDatabase` 註冊），交由容器釋放。注入服務的 `SqlConnection` 每次解析都會建立新物件，由容器釋放。

`_BaseService` 的 `conn` 在第一次使用時建立，僅供該服務使用。並行操作或獨立交易請透過 `CreateConnection()` 建立另一條連線，並用 `using` 在操作完成後釋放。不要將連線或 DbContext 存入靜態欄位。

`TelegramBot` 由主機提供連線工廠。JetfWeb 的 MVC 和 Hangfire 都使用 `JetfConnectionFactory.CreateConnection`，套用相同的 `JETF_DefaultConnection` 覆寫規則。PdtPortalApi（手機 API）也使用 `JetfConnectionFactory.CreateConnection`，在背景發送，不讓掃描人員等待重試。PDTWebAPI 和 TelegramPortalApi 各自沿用其 `Web.config` 的 `DefaultConnection`。每次查詢群組或 Bot Token 都會建立獨立連線，查詢結束後立即釋放。

## Session

Session 只存文字。登入者的權限清單存成 JSON；EZWay、華儲與遠雄的登入狀態含 Cookie 等物件，由 `MvcExternalSessionStore` 放在伺服器記憶體，Session 只存識別碼。網站回收後兩者都會清除，需要重新登入。
