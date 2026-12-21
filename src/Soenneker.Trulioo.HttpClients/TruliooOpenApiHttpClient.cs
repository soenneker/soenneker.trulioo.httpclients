using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Trulioo.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Trulioo.HttpClients;

/// <inheritdoc cref="ITruliooOpenApiHttpClient" />
public sealed class TruliooOpenApiHttpClient : ITruliooOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _cacheKey = CreateCacheKey();

    private static readonly Uri _prodBaseAddress = new("https://verification.trulioo.com/");

    public TruliooOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_cacheKey, _config, static config =>
        {
            string? baseUrl = config["Trulioo:ClientBaseUrl"];
            var apiKey = config.GetStringStrict("Trulioo:ApiKey");
            string authHeaderName = config["Trulioo:AuthHeaderName"] ?? "Authorization";
            string? template = config["Trulioo:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? "Bearer " + apiKey : template.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_cacheKey);
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_cacheKey);
    }
}
