using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using IGeekFan.AspNetCore.Knife4jUI;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using NLog.Config;
using NLog.Web;
using TaxPortalApi.Infrastructure.Logging;
using TaxPortalApi.Infrastructure.OpenApi;
using TaxPortalApi.Infrastructure.Options;
using TaxPortalApi.Infrastructure.Persistence;
using TaxPortalApi.Middleware;
using TaxPortalApi.Models.Common;
using TaxPortalApi.Services;
using TaxPortalApi.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var configuredLogPath = builder.Configuration["FileLogging:Path"];
var logDirectory = Path.GetFullPath(
    string.IsNullOrWhiteSpace(configuredLogPath) ? "logs" : configuredLogPath,
    AppContext.BaseDirectory);
var nlogConfiguration = new XmlLoggingConfiguration(Path.Combine(AppContext.BaseDirectory, "NLog.config"));
nlogConfiguration.Variables["logDirectory"] = logDirectory;
NLog.LogManager.Configuration = nlogConfiguration;
builder.Logging.ClearProviders();
builder.Host.UseNLog();

var logRetentionDays = builder.Configuration.GetValue("FileLogging:RetentionDays", 30);
if (logRetentionDays > 0)
{
    builder.Services.AddHostedService(services => new ApiLogCleanupService(
        logDirectory,
        logRetentionDays,
        services.GetRequiredService<TimeProvider>(),
        services.GetRequiredService<ILogger<ApiLogCleanupService>>()));
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection 尚未設定，請檢查 appsettings 設定檔或環境變數。");
}

var dataCenterConnectionString = builder.Configuration.GetConnectionString("DataCenterConnection") ?? string.Empty;
if (string.IsNullOrWhiteSpace(dataCenterConnectionString))
{
    throw new InvalidOperationException("ConnectionStrings:DataCenterConnection 尚未設定，請檢查 appsettings 設定檔或環境變數。");
}

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));
var xmlFileName = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFileName);
var controllerSummaryMap = ControllerXmlCommentsProvider.LoadControllerSummaries(xmlPath);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var message = string.Join("；", context.ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .Where(errorMessage => !string.IsNullOrWhiteSpace(errorMessage)));

        var response = ApiResponse<object?>.Fail(
            string.IsNullOrWhiteSpace(message) ? "請求資料驗證失敗" : message,
            StatusCodes.Status400BadRequest);

        return new BadRequestObjectResult(response);
    };
});
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(jwtSection)
    .ValidateDataAnnotations()
    .Validate(options => options.Key.Length >= 32, "Jwt:Key 長度至少需要 32 個字元")
    .ValidateOnStart();
builder.Services
    .AddOptions<TaxDocumentFtpOptions>()
    .Bind(builder.Configuration.GetSection(TaxDocumentFtpOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddDbContext<JetfDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDbContext<DataCenterDbContext>(options => options.UseSqlServer(dataCenterConnectionString));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ITaxDocumentService, TaxDocumentService>();
builder.Services.Configure<SeaShenzhenApiOptions>(builder.Configuration.GetSection(SeaShenzhenApiOptions.SectionName));
builder.Services.Configure<CargoSignReceiptFtpOptions>(builder.Configuration.GetSection(CargoSignReceiptFtpOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISeaShenzhenService, SeaShenzhenService>();
builder.Services.Configure<SjlShipmentApiOptions>(builder.Configuration.GetSection(SjlShipmentApiOptions.SectionName));
builder.Services.AddScoped<ISjlShipmentService, SjlShipmentService>();
builder.Services.AddScoped<ICargoSignReceiptFileService, CargoSignReceiptFileService>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.Name
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(ApiResponse<object?>.Fail(
                    "未授權，請提供有效的 Bearer Token",
                    StatusCodes.Status401Unauthorized));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(ApiResponse<object?>.Fail(
                    "您沒有存取此資源的權限",
                    StatusCodes.Status403Forbidden));
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
        | ForwardedHeaders.XForwardedProto
        | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<BearerSecurityOperationFilter>();
    options.OperationFilter<SjlSignatureOperationFilter>();
    var bearerSecurityScheme = new OpenApiSecurityScheme
    {
        Description = "請輸入 JWT Token。格式：Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    };

    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TaxPortal API",
        Version = "v1",
        Description = "TaxPortal API OpenAPI 文件。"
    });

    options.CustomOperationIds(apiDescription =>
    {
        if (apiDescription.ActionDescriptor is ControllerActionDescriptor controllerAction)
        {
            return $"{controllerAction.ControllerName}-{controllerAction.ActionName}";
        }

        return apiDescription.RelativePath;
    });

    options.TagActionsBy(apiDescription =>
    {
        if (apiDescription.ActionDescriptor is ControllerActionDescriptor controllerAction)
        {
            var controllerTypeName = controllerAction.ControllerTypeInfo.FullName;
            if (!string.IsNullOrWhiteSpace(controllerTypeName)
                && controllerSummaryMap.TryGetValue(controllerTypeName, out var controllerDisplayName))
            {
                return [controllerDisplayName];
            }

            return [controllerAction.ControllerName];
        }

        return [apiDescription.GroupName ?? "Default"];
    });

    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: false);
    }

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, bearerSecurityScheme);
});

var app = builder.Build();

app.UseStaticFiles();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    const string knife4jRoute = "knife4j";
    const string knife4jLoginScript = "taxportal-login.js";

    app.UseSwagger(options =>
    {
        options.RouteTemplate = "openapi/{documentName}.json";
        options.PreSerializeFilters.Add((swaggerDocument, httpRequest) =>
        {
            var pathBase = httpRequest.PathBase.HasValue ? httpRequest.PathBase.Value : string.Empty;
            var serverUrl = $"{httpRequest.Scheme}://{httpRequest.Host}{pathBase}";

            swaggerDocument.Servers = new List<OpenApiServer>
            {
                new()
                {
                    Url = serverUrl,
                    Description = "目前 API 主機"
                }
            };

            swaggerDocument.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            swaggerDocument.Extensions["x-openapi"] = new JsonNodeExtension(new JsonObject
            {
                ["x-setting"] = new JsonObject
                {
                    ["showTagStatus"] = false,
                    ["enableDocumentManage"] = true
                }
            });
        });
    });

    app.UseKnife4UI(options =>
    {
        options.RoutePrefix = knife4jRoute;
        options.DocumentTitle = "稅務入口 API 文件";
        options.SwaggerEndpoint("../openapi/v1.json", "TaxPortal API v1");

        var indexStream = options.IndexStream;
        options.IndexStream = () =>
        {
            using var reader = new StreamReader(indexStream());
            var html = reader.ReadToEnd().Replace(
                "</head>",
                $"<script src=\"./{knife4jLoginScript}\"></script></head>",
                StringComparison.OrdinalIgnoreCase);
            return new MemoryStream(Encoding.UTF8.GetBytes(html));
        };
    });

    app.MapGet($"/{knife4jRoute}/{knife4jLoginScript}", () => Results.Stream(
            Assembly.GetExecutingAssembly().GetManifestResourceStream("TaxPortalApi.Infrastructure.OpenApi.knife4j-login.js")!,
            "text/javascript; charset=utf-8"))
        .AllowAnonymous()
        .ExcludeFromDescription();

    app.MapGet("/", (HttpContext context) => Results.Redirect($"{context.Request.PathBase}/{knife4jRoute}"))
        .AllowAnonymous()
        .ExcludeFromDescription();
}

app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"),
    api => api.UseMiddleware<ApiRequestTraceMiddleware>());
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
