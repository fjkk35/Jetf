using Anthropic;
using Dapper;
using NLog;
using Service.Data;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 提供整個網站共用的 Claude API 用戶端。
    /// API 金鑰存在 jetf.dbo.AiAssistantConfig，讀取後快取 10 分鐘；金鑰變更時重建用戶端。
    /// 由主機以單一執行個體註冊。
    /// </summary>
    public sealed class AiAnthropicClientProvider
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

        /// <summary>
        /// 讀取資料庫失敗時，隔一段較短的時間再重試，期間沿用先前的用戶端。
        /// </summary>
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private const string ApiKeySql = "select top 1 ApiKey from [jetf].[dbo].[AiAssistantConfig] order by UpdateTime desc";

        private readonly JetfConnectionFactory _connectionFactory;
        private readonly SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);
        private string _apiKey;
        private AnthropicClient _client;
        private DateTime _expiresAtUtc = DateTime.MinValue;

        /// <summary>
        /// 建立 Claude API 用戶端提供者。
        /// </summary>
        /// <param name="connectionFactory">JETF 資料庫連線工廠，用於讀取 API 金鑰。</param>
        public AiAnthropicClientProvider(JetfConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// 取得 Claude API 用戶端；資料庫中沒有設定 API 金鑰時回傳 null。
        /// </summary>
        /// <param name="cancellationToken">取消權杖。</param>
        internal async Task<AnthropicClient> GetClientAsync(CancellationToken cancellationToken)
        {
            await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (DateTime.UtcNow < _expiresAtUtc)
                {
                    return _client;
                }

                try
                {
                    var apiKey = (await ReadApiKeyAsync(cancellationToken).ConfigureAwait(false))?.Trim();
                    if (!string.Equals(apiKey, _apiKey, StringComparison.Ordinal))
                    {
                        _client = string.IsNullOrEmpty(apiKey) ? null : CreateClient(apiKey);
                        _apiKey = apiKey;
                        Logger.Info(_client == null ? "AI 助手未設定 API 金鑰" : "AI 助手已載入新的 API 金鑰");
                    }

                    _expiresAtUtc = DateTime.UtcNow.Add(CacheDuration);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    Logger.Warn(ex, "AI 助手讀取 API 金鑰失敗，沿用先前的設定");
                    _expiresAtUtc = DateTime.UtcNow.Add(RetryDelay);
                }

                return _client;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        private async Task<string> ReadApiKeyAsync(CancellationToken cancellationToken)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                var command = new CommandDefinition(ApiKeySql, commandTimeout: 30, cancellationToken: cancellationToken);
                return await connection.QueryFirstOrDefaultAsync<string>(command).ConfigureAwait(false);
            }
        }

        private static AnthropicClient CreateClient(string apiKey)
        {
            // 網站的 httpRuntime 目標為 4.6.1，不一定預設啟用 TLS 1.2；Claude API 需要 TLS 1.2 以上。
            // 只加入 TLS 1.2，不移除既有的通訊協定設定。
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            return new AnthropicClient
            {
                ApiKey = apiKey,
                // 單次呼叫的逾時；SDK 會在逾時或暫時性錯誤時自動重試。
                Timeout = TimeSpan.FromMinutes(3),
                MaxRetries = 2
            };
        }
    }
}
