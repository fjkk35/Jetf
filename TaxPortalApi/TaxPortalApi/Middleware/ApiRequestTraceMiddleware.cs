using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NLog;

namespace TaxPortalApi.Middleware;

public sealed class ApiRequestTraceMiddleware(
    RequestDelegate next,
    ILogger<ApiRequestTraceMiddleware> logger)
{
    private const string AuditLoggerName = "ApiRequestTrace";
    private static readonly Logger AuditLogger = LogManager.GetLogger(AuditLoggerName);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly HashSet<string> ReservedFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = DateTime.Now;
        var stopwatch = Stopwatch.StartNew();
        var request = context.Request;
        var response = context.Response;
        var path = $"{request.PathBase}{request.Path}";
        var originalBody = response.Body;
        using var capturedBody = new MemoryStream();
        response.Body = new ResponseCaptureStream(originalBody, capturedBody);

        var parameters = "{}";
        string? loginAccount = null;

        try
        {
            (parameters, loginAccount) = await ReadParametersAsync(context);
            await next(context);
        }
        finally
        {
            response.Body = originalBody;
            stopwatch.Stop();

            try
            {
                var account = context.User.Identity?.Name;
                if (string.IsNullOrWhiteSpace(account))
                {
                    account = loginAccount ?? request.Headers["X-Account"].FirstOrDefault();
                }

                var accountFileName = GetAccountFileName(account);
                Write(accountFileName, startedAt,
                    $"Request_Begin[Debug] - [{request.Method}] {path} | Params={parameters}");

                var responseBody = Encoding.UTF8.GetString(capturedBody.GetBuffer(), 0, (int)capturedBody.Length)
                    .ReplaceLineEndings("\\n");
                Write(accountFileName, DateTime.Now,
                    $"Request_End[Debug] - [{request.Method}] {path} | cost: {stopwatch.ElapsedMilliseconds}ms | StatusCode={response.StatusCode} | Response={responseBody}");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "寫入 API 稽核日誌失敗，Path: {Path}", path);
            }
        }
    }

    private static async Task<(string Parameters, string? LoginAccount)> ReadParametersAsync(HttpContext context)
    {
        var request = context.Request;
        var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in request.RouteValues)
        {
            if (key is not ("controller" or "action"))
            {
                parameters[key] = value;
            }
        }

        foreach (var (key, values) in request.Query)
        {
            parameters[key] = values.Count == 1 ? values[0] : values.ToArray();
        }

        string? loginAccount = null;
        if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
        {
            request.EnableBuffering();
            var position = request.Body.Position;
            try
            {
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync(context.RequestAborted);
                if (body.Length != 0)
                {
                    var bodyParameter = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>()?.Parameters
                        .FirstOrDefault(parameter => parameter.BindingInfo?.BindingSource == BindingSource.Body);
                    var parameterName = bodyParameter?.Name ?? "body";

                    try
                    {
                        using var document = JsonDocument.Parse(body);
                        var json = document.RootElement;
                        parameters[parameterName] = json.Clone();

                        if (HttpMethods.IsPost(request.Method) && request.Path.Equals("/api/auth/login")
                            && json.ValueKind == JsonValueKind.Object)
                        {
                            var userName = json.EnumerateObject().LastOrDefault(property =>
                                property.Name.Equals("userName", StringComparison.OrdinalIgnoreCase));
                            loginAccount = userName.Value.ValueKind == JsonValueKind.String
                                ? userName.Value.GetString()
                                : null;
                        }
                    }
                    catch (JsonException)
                    {
                        parameters[parameterName] = body;
                    }
                }
            }
            catch (IOException)
            {
                // 將無法讀取的請求內容交由既有 API 流程處理。
            }
            finally
            {
                request.Body.Position = position;
            }
        }

        return (JsonSerializer.Serialize(parameters, JsonOptions), loginAccount);
    }

    private static string GetAccountFileName(string? account)
    {
        if (string.IsNullOrWhiteSpace(account))
        {
            return "Unknown";
        }

        var fileName = new string(account.Trim()
            .Select(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.' ? character : '_')
            .Take(80)
            .ToArray()).Trim('.');

        if (fileName.Length == 0)
        {
            return "Unknown";
        }

        return ReservedFileNames.Contains(fileName.Split('.', 2)[0]) ? $"_{fileName}" : fileName;
    }

    private static void Write(string accountFileName, DateTime timestamp, string message)
    {
        var logEvent = new LogEventInfo(NLog.LogLevel.Debug, AuditLoggerName, message)
        {
            TimeStamp = timestamp
        };
        logEvent.Properties["AccountFileName"] = accountFileName;
        AuditLogger.Log(logEvent);
    }

    private sealed class ResponseCaptureStream(Stream destination, MemoryStream capture) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => destination.CanWrite;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => destination.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken) =>
            destination.FlushAsync(cancellationToken);

        public override void Write(byte[] buffer, int offset, int count) =>
            Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            destination.Write(buffer);
            capture.Write(buffer);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await destination.WriteAsync(buffer, cancellationToken);
            capture.Write(buffer.Span);
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
