using Anthropic.Exceptions;
using Anthropic.Helpers.Beta;
using Anthropic.Models.Beta.Messages;
using NLog;
using Service.Models.AiAssistant;
using Service.Services.SystemLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// AI 助手：回答系統資料規則與資料查詢問題。
    /// 透過 Claude API 的工具呼叫讀取知識文件、資料庫結構，並執行唯讀的 SELECT 查詢。
    /// </summary>
    public class AiAssistantService
    {
        /// <summary>
        /// AI 助手記錄檔使用的 NLog logger 名稱，NLog.config 依此名稱寫到獨立的記錄檔。
        /// </summary>
        public const string LoggerName = "AiAssistant";

        /// <summary>
        /// 每次提問的編號，記錄檔用來串起同一次提問的各行。
        /// </summary>
        private const string ChatIdProperty = "aiChatId";

        private const int MaxHistoryMessages = 20;
        private const int MaxMessageLength = 4000;
        private const int MaxToolIterations = 12;
        private const int MaxOutputTokens = 16000;
        private const string FallbackBeta = "server-side-fallback-2026-07-01";

        /// <summary>
        /// 支援伺服器端拒答備援的模型；Haiku 等其他模型不送備援參數。
        /// </summary>
        private static readonly HashSet<string> FallbackModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "claude-opus-5-5",
            "claude-opus-5",
            "claude-sonnet-5-5",
            "claude-fable-5-1",
            "claude-fable-5-2"
        };
        private static readonly Logger Logger = LogManager.GetLogger(LoggerName);

        private readonly AiAnthropicClientProvider _clientProvider;
        private readonly AiAssistantOptions _options;
        private readonly AiKnowledgeBaseService _knowledgeBase;
        private readonly AiSchemaService _schema;
        private readonly AiSqlQueryService _query;
        private readonly SystemLogQueryService _systemLog;

        /// <summary>
        /// 建立 AI 助手服務。
        /// </summary>
        /// <param name="clientProvider">Claude API 用戶端提供者。</param>
        /// <param name="options">AI 助手設定。</param>
        /// <param name="knowledgeBase">知識文件服務。</param>
        /// <param name="schema">資料庫結構查詢服務。</param>
        /// <param name="query">SELECT 查詢執行服務。</param>
        /// <param name="systemLog">系統紀錄查詢服務。</param>
        public AiAssistantService(
            AiAnthropicClientProvider clientProvider,
            AiAssistantOptions options,
            AiKnowledgeBaseService knowledgeBase,
            AiSchemaService schema,
            AiSqlQueryService query,
            SystemLogQueryService systemLog)
        {
            _clientProvider = clientProvider ?? throw new ArgumentNullException(nameof(clientProvider));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _knowledgeBase = knowledgeBase ?? throw new ArgumentNullException(nameof(knowledgeBase));
            _schema = schema ?? throw new ArgumentNullException(nameof(schema));
            _query = query ?? throw new ArgumentNullException(nameof(query));
            _systemLog = systemLog ?? throw new ArgumentNullException(nameof(systemLog));
        }

        /// <summary>
        /// 回答使用者的提問。
        /// </summary>
        /// <param name="messages">對話紀錄，最後一則必須是使用者的提問。</param>
        /// <param name="userId">提問的使用者帳號，用於記錄。</param>
        /// <param name="permissions">提問帳號的權限，決定可以回答哪些功能與查詢哪些資料。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        public async Task<AiChatResult> ChatAsync(IReadOnlyList<AiChatMessage> messages, string userId, AiUserPermissions permissions, CancellationToken cancellationToken)
        {
            using (ScopeContext.PushProperty(ChatIdProperty, Guid.NewGuid().ToString("N").Substring(0, 8)))
            {
                var question = messages?.LastOrDefault(message => message?.Role == "user")?.Content;
                Logger.Info($"Request - [{userId}] Chat | 對話則數={messages?.Count ?? 0} | 模型={_options.Model} | 思考強度={_options.Effort}{Environment.NewLine}{question}");
                var stopwatch = Stopwatch.StartNew();
                try
                {
                    var result = await ChatCoreAsync(messages, userId, permissions, cancellationToken).ConfigureAwait(false);
                    LogResult(result, userId, stopwatch.ElapsedMilliseconds);
                    return result;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    Logger.Info($"Response - [{userId}] Chat | 取消（使用者中斷連線） | cost: {stopwatch.ElapsedMilliseconds}ms");
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Response - [{userId}] Chat | 錯誤 | cost: {stopwatch.ElapsedMilliseconds}ms");
                    throw;
                }
            }
        }

        private async Task<AiChatResult> ChatCoreAsync(IReadOnlyList<AiChatMessage> messages, string userId, AiUserPermissions permissions, CancellationToken cancellationToken)
        {
            var client = await _clientProvider.GetClientAsync(cancellationToken).ConfigureAwait(false);
            if (client == null)
            {
                return Fail("AI 助手尚未設定 API 金鑰，請聯絡系統管理員。");
            }

            // 對話中的手機、電話、身分證字號換成代號後才送給 AI。
            var masker = new AiPersonalDataMasker();
            var history = BuildHistory(messages, masker, out var validationError);
            if (history == null)
            {
                return Fail(validationError);
            }

            var access = _knowledgeBase.GetAccess(permissions);
            Logger.Info($"Access - [{userId}] 可讀文件={access.Documents.Count} | 可查物件={access.ObjectCount} | 沒有權限的功能={access.DeniedFunctions.Count}");
            var canReadSystemLog = permissions.HasAny(new[] { nameof(EnumTax.Authority.AiAssistantLog) });
            var tools = new AiAssistantTools(_schema, _query, access, userId, masker, canReadSystemLog ? _systemLog : null);
            var parameters = new MessageCreateParams
            {
                Model = _options.Model,
                MaxTokens = MaxOutputTokens,
                System = AiAssistantPrompt.Build(access, DateTime.Today, canReadSystemLog),
                Messages = history,
                OutputConfig = new BetaOutputConfig { Effort = ParseEffort(_options.Effort) },
                // 自動快取到最後一個內容區塊，工具迴圈中重送的前段對話只算快取讀取的費用。
                CacheControl = new BetaCacheControlEphemeral()
            };

            if (FallbackModels.Contains(_options.Model))
            {
                // 模型因安全分類拒答時，由伺服器改用建議的備援模型重試。
                parameters = parameters with { Betas = [FallbackBeta], Fallbacks = new Default() };
            }

            try
            {
                var runner = client.Beta.Messages.ToolRunner(parameters, tools.Create(), maxIterations: MaxToolIterations);
                BetaMessage last = null;
                var turns = 0;
                long inputTokens = 0, outputTokens = 0, cacheReadTokens = 0, cacheWriteTokens = 0;

                await foreach (var message in runner.WithCancellation(cancellationToken).ConfigureAwait(false))
                {
                    last = message;
                    turns++;
                    inputTokens += message.Usage.InputTokens;
                    outputTokens += message.Usage.OutputTokens;
                    cacheReadTokens += message.Usage.CacheReadInputTokens ?? 0;
                    cacheWriteTokens += message.Usage.CacheCreationInputTokens ?? 0;
                    LogApiResponse(message, turns, userId);
                }

                Logger.Info($"API_Total - [{userId}] 模型={last?.Model.Raw()} | 回合={turns} | 工具呼叫={tools.Calls.Count} | 輸入={inputTokens} | 輸出={outputTokens} | 快取讀取={cacheReadTokens} | 快取寫入={cacheWriteTokens} | 停止原因={last?.StopReason?.Raw()}");

                var result = BuildResult(last, tools.Calls);
                // 回答中的代號換回使用者輸入的原文；含個資的查詢結果直接附給畫面。
                result.Answer = masker.Unmask(result.Answer);
                result.Tables = tools.Tables;
                return result;
            }
            catch (AnthropicRateLimitException ex)
            {
                Logger.Warn(ex, "AI 助手呼叫 Claude API 超過速率限制");
                return Fail("目前使用人數較多，請稍後再試。", tools.Calls);
            }
            catch (AnthropicUnauthorizedException ex)
            {
                Logger.Error(ex, "AI 助手的 Claude API 金鑰無效");
                return Fail("AI 助手的 API 金鑰無效，請聯絡系統管理員。", tools.Calls);
            }
            catch (AnthropicServiceException ex)
            {
                Logger.Error(ex, "AI 助手呼叫 Claude API 失敗");
                return Fail("AI 服務暫時無法使用，請稍後再試。", tools.Calls);
            }
            catch (AnthropicIOException ex)
            {
                Logger.Error(ex, "AI 助手無法連線到 Claude API");
                return Fail("無法連線到 AI 服務，請確認網站主機可以連到 api.anthropic.com。", tools.Calls);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                // SDK 的逾時以 TaskCanceledException 呈現。
                Logger.Warn(ex, "AI 助手呼叫 Claude API 逾時");
                return Fail("回答逾時，請把問題縮小範圍後再試。", tools.Calls);
            }
        }

        /// <summary>
        /// 把回答或失敗訊息寫進記錄檔。含個資的查詢結果只記筆數，不記內容。
        /// </summary>
        private static void LogResult(AiChatResult result, string userId, long elapsedMilliseconds)
        {
            if (!result.IsSuccess)
            {
                Logger.Warn($"Response - [{userId}] Chat | 失敗 | cost: {elapsedMilliseconds}ms | 工具呼叫={result.ToolCalls?.Count ?? 0} | 訊息={result.ErrorMessage}");
                return;
            }

            var tables = result.Tables ?? new List<AiResultTable>();
            var tableRows = string.Join("、", tables.Select(table => $"{table.Rows.Count} 筆"));
            var tableText = tables.Count == 0 ? "無" : $"{tables.Count} 個（{tableRows}，內容不記錄）";
            Logger.Info($"Response - [{userId}] Chat | 成功 | cost: {elapsedMilliseconds}ms | 工具呼叫={result.ToolCalls?.Count ?? 0} | 含個資表格={tableText}{Environment.NewLine}{result.Answer}");
        }

        /// <summary>
        /// 記錄 Claude API 每一回合的回應：停止原因、要求呼叫的工具與 token 用量。
        /// </summary>
        private static void LogApiResponse(BetaMessage message, int turn, string userId)
        {
            var toolNames = message.Content
                .Select(block => block.TryPickToolUse(out var toolUse) ? toolUse.Name : null)
                .Where(name => name != null)
                .ToList();
            var toolText = toolNames.Count == 0 ? "無" : string.Join("、", toolNames);
            Logger.Info($"API_Response - [{userId}] 第 {turn} 回合 | 停止原因={message.StopReason?.Raw()} | 要求工具={toolText} | 輸入={message.Usage.InputTokens} | 輸出={message.Usage.OutputTokens} | 快取讀取={message.Usage.CacheReadInputTokens ?? 0} | 快取寫入={message.Usage.CacheCreationInputTokens ?? 0}");
        }

        private static AiChatResult BuildResult(BetaMessage message, List<AiToolCallRecord> calls)
        {
            if (message == null)
            {
                return Fail("沒有取得回答，請再試一次。", calls);
            }

            var text = string.Join(
                "\n\n",
                message.Content
                    .Select(block => block.TryPickText(out var textBlock) ? textBlock.Text : null)
                    .Where(item => !string.IsNullOrWhiteSpace(item)));

            switch (message.StopReason?.Raw())
            {
                case "refusal":
                    return Fail("這個問題無法回答，請換個方式描述。", calls);
                case "tool_use":
                    // 工具呼叫次數到達上限時，最後一則仍停在要求呼叫工具。
                    return Fail("查詢步驟過多，請把問題拆小後再問。", calls);
                case "max_tokens":
                    text = $"{text}\n\n（回答過長被截斷，可以請我只回答其中一部分。）";
                    break;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return Fail("沒有取得回答，請再試一次。", calls);
            }

            return new AiChatResult
            {
                IsSuccess = true,
                Answer = text,
                ToolCalls = calls
            };
        }

        /// <summary>
        /// 將前端傳來的對話紀錄轉成 API 訊息：只保留最近幾則、去掉開頭的助手訊息、限制長度，並遮罩個資。
        /// 先前回合只送文字，不重送工具呼叫與思考內容。
        /// 先前的回答顯示給使用者時已換回原文，所以助手訊息也要再遮罩一次。
        /// </summary>
        private static List<BetaMessageParam> BuildHistory(IReadOnlyList<AiChatMessage> messages, AiPersonalDataMasker masker, out string error)
        {
            error = null;
            var valid = (messages ?? Array.Empty<AiChatMessage>())
                .Where(message => message != null && !string.IsNullOrWhiteSpace(message.Content) &&
                                  (message.Role == "user" || message.Role == "assistant"))
                .ToList();

            if (valid.Count == 0 || valid[valid.Count - 1].Role != "user")
            {
                error = "請輸入問題。";
                return null;
            }

            if (valid[valid.Count - 1].Content.Length > MaxMessageLength)
            {
                error = $"問題太長，請控制在 {MaxMessageLength} 字以內。";
                return null;
            }

            var recent = valid.Skip(Math.Max(0, valid.Count - MaxHistoryMessages)).SkipWhile(message => message.Role != "user");
            var result = new List<BetaMessageParam>();
            foreach (var message in recent)
            {
                var content = masker.Mask(message.Content.Length <= MaxMessageLength
                    ? message.Content
                    : message.Content.Substring(0, MaxMessageLength));

                if (message.Role == "user")
                {
                    result.Add(new BetaUserMessageParam { Content = content });
                }
                else
                {
                    result.Add(new BetaAssistantMessageParam { Content = content });
                }
            }

            return result;
        }

        /// <summary>
        /// 把設定的思考強度轉成 API 參數；空白或無法辨識時使用 medium。
        /// </summary>
        private static Effort ParseEffort(string value)
        {
            switch (value?.Trim().ToLowerInvariant())
            {
                case "low":
                    return Effort.Low;
                case "high":
                    return Effort.High;
                case "xhigh":
                    return Effort.Xhigh;
                case "max":
                    return Effort.Max;
                default:
                    return Effort.Medium;
            }
        }

        private static AiChatResult Fail(string message, List<AiToolCallRecord> calls = null)
        {
            return new AiChatResult
            {
                IsSuccess = false,
                ErrorMessage = message,
                ToolCalls = calls ?? new List<AiToolCallRecord>()
            };
        }
    }
}
