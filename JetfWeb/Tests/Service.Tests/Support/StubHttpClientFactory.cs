using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Tests.Support
{
    /// <summary>以固定內容回應外部網站查詢，不會連線。</summary>
    internal sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly string _json;

        public StubHttpClientFactory(string json)
        {
            _json = json;
        }

        /// <summary>前幾次查詢回應 HTTP 500。</summary>
        public int FailCount { get; set; }

        /// <summary>收到的查詢次數。</summary>
        public int RequestCount { get; private set; }

        public HttpClient CreateClient(string name) => new HttpClient(new Handler(this));

        private sealed class Handler : HttpMessageHandler
        {
            private readonly StubHttpClientFactory _factory;

            public Handler(StubHttpClientFactory factory)
            {
                _factory = factory;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                _factory.RequestCount++;
                if (_factory.RequestCount <= _factory.FailCount) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_factory._json, Encoding.UTF8, "application/json")
                });
            }
        }
    }
}
