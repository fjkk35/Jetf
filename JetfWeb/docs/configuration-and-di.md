# JetfWeb 設定與依賴注入

## 部署設定

MVC 5 主機由 `JETFTAX/Infrastructure/JetfSettings.cs` 讀取下列設定。現有的 `Web.config` 可以沿用。若要依環境覆寫，請在網站執行程序設定同名且帶有 `JETF_` 前綴的環境變數，例如 `JETF_DefaultConnection`。空白環境變數會回退至 `Web.config`。變更後請回收 IIS 應用程式集區，讓網站和 Hangfire 同時套用。

| 設定鍵 | Web.config 區段 | 用途及預設行為 |
| --- | --- | --- |
| `DefaultConnection` | `connectionStrings` | 必填。供 JetfDbContext、ADO.NET、Dapper 與 Telegram 查詢使用。 |
| `HangfireConnection` | `connectionStrings` | 選填。Release 預設使用主連線。Debug 使用記憶體儲存，不啟動排程伺服器。 |
| `SsoLoginSecretKey` | `appSettings` | URL 單一登入需要的簽章密鑰。沒有有效設定時無法使用單一登入。 |
| `DebugAttachmentDirectory` | `appSettings` | Debug 處置附件目錄，預設為 `F:\UploadProcess`。 |
| `AttachmentDirectory` | `appSettings` | Release 處置附件目錄，預設為 `D:\UploadProcess`。 |

`DataCenterDbContext` 固定沿用 `DefaultConnection` 的伺服器、驗證方式及其他連線選項，僅將 `Initial Catalog` 改為 `DATA_CENTER`。既有跨資料庫 SQL 使用 `[jetf].[dbo]` 和 `[DATA_CENTER].[dbo]` 等完整名稱，更換主連線時請確認該連線能存取這兩個資料庫。

## 新增服務或排程

`JETFTAX/App_Start/DependencyConfig.cs` 建立 Autofac 容器，MVC 和 Hangfire 共用。和網站要求有關的註冊（Controller、登入者、Session）放在這裡；資料庫、檔案、外部連線與服務的註冊放在 `ServiceRegistration.cs`。網站結束時由 `Global.asax.cs` 釋放容器。

- MVC Controller 經由 `RegisterControllers` 註冊。每次解析都會建立新實例。
- Service 組件的 `Service.Services` 命名空間及其子命名空間內，以 `Service` 或 `Api` 結尾的具體類別會自動註冊為自身型別。需要介面對應或不同生命週期時，在 `ServiceRegistration` 明確註冊。
- 新增 `JobService` 時，將執行時間與方法加入 `App_Start/HangfireJobs.cs`，並更新測試基準檔 `jobs.txt`。排程執行時不沿用 MVC 登入者及外部系統 Session。
- HTTP 用戶端透過 `RegisterHttpClients` 加入 `IHttpClientFactory`。Microsoft 的服務註冊會匯入同一個 Autofac 容器。

## 連線生命週期

每次 HTTP 要求或背景工作都有獨立作用域。同一作用域共用各自的 JetfDbContext 與 DataCenterDbContext，交由容器釋放。注入服務的 `SqlConnection` 每次解析都會建立新物件，由容器釋放。

`_BaseService` 的 `conn` 在第一次使用時建立，僅供該服務使用。並行操作或獨立交易請透過 `CreateConnection()` 建立另一條連線，並用 `using` 在操作完成後釋放。不要將連線或 DbContext 存入靜態欄位。

`TelegramBot` 由主機提供連線工廠。JetfWeb 的 MVC 和 Hangfire 都使用 `JetfConnectionFactory.CreateConnection`，套用相同的 `JETF_DefaultConnection` 覆寫規則。PDTWebAPI 和 TelegramPortalApi 各自沿用其 `Web.config` 的 `DefaultConnection`。每次查詢群組或 Bot Token 都會建立獨立連線，查詢結束後立即釋放。

## Session

Session 只存文字。登入者的權限清單存成 JSON；EZWay、華儲與遠雄的登入狀態含 Cookie 等物件，由 `MvcExternalSessionStore` 放在伺服器記憶體，Session 只存識別碼。網站回收後兩者都會清除，需要重新登入。
