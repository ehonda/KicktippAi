using KicktippIntegration;
using KicktippIntegration.Authentication;
using KicktippIntegration.Transport;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Orchestrator.Commands.Utility.Snapshots;
using System.Net;

namespace Orchestrator.Infrastructure.Factories;

/// <summary>
/// Default implementation of <see cref="IKicktippClientFactory"/>.
/// </summary>
/// <remarks>
/// Reads the session cookie from KICKTIPP_LOGIN_COOKIE.
/// </remarks>
public sealed class KicktippClientFactory : IKicktippClientFactory
{
    private static readonly Uri ProductionOrigin = new(KicktippAuthenticationHandler.DefaultBaseUrl);
    private static readonly HttpClient PublicSnapshotHttpClient = new(new HttpClientHandler { UseCookies = false })
    {
        BaseAddress = ProductionOrigin,
        Timeout = TimeSpan.FromMinutes(2)
    };
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36";

    private readonly IMemoryCache _memoryCache;
    private readonly ILoggerFactory _loggerFactory;
    private readonly Lazy<IKicktippClient> _client;
    private readonly Lazy<string> _loginCookie;

    public KicktippClientFactory(
        IMemoryCache memoryCache,
        ILoggerFactory loggerFactory)
    {
        _memoryCache = memoryCache;
        _loggerFactory = loggerFactory;
        _loginCookie = new Lazy<string>(() => Environment.GetEnvironmentVariable("KICKTIPP_LOGIN_COOKIE") ?? string.Empty);
        _client = new Lazy<IKicktippClient>(InitializeClient);
    }

    /// <inheritdoc />
    public IKicktippClient CreateClient() => _client.Value;

    /// <inheritdoc />
    public HttpClient CreateAuthenticatedHttpClient()
    {
        return CreateGenericAuthenticatedHttpClient(
            ProductionOrigin,
            KicktippAuthenticationHandler.CreateCookieContainer(ProductionOrigin, _loginCookie.Value));
    }

    /// <inheritdoc />
    public ISnapshotClient CreateSnapshotClient()
    {
        var httpClient = CreateAuthenticatedHttpClient();
        var logger = _loggerFactory.CreateLogger<SnapshotClient>();
        return new SnapshotClient(httpClient, logger, PublicSnapshotHttpClient);
    }

    private IKicktippClient InitializeClient() => BuildClient(ProductionOrigin);

    internal KicktippClient BuildClient(Uri origin)
    {
        ArgumentNullException.ThrowIfNull(origin);
        var cookies = KicktippAuthenticationHandler.CreateCookieContainer(origin, _loginCookie.Value);
        var httpClient = CreateGenericAuthenticatedHttpClient(origin, cookies);
        var strictTransport = new ChampionsLeagueBonusStrictTransport(origin, cookies, TimeSpan.FromMinutes(2));
        var clientLogger = _loggerFactory.CreateLogger<KicktippClient>();
        return new KicktippClient(httpClient, clientLogger, _memoryCache, strictTransport);
    }

    private static HttpClient CreateGenericAuthenticatedHttpClient(Uri origin, CookieContainer cookies)
    {
        var primaryHandler = new HttpClientHandler
        {
            CookieContainer = cookies,
            UseCookies = true,
            AllowAutoRedirect = false
        };
        var authHandler = new KicktippAuthenticationHandler
        {
            InnerHandler = primaryHandler
        };
        var httpClient = new HttpClient(authHandler)
        {
            BaseAddress = origin,
            Timeout = TimeSpan.FromMinutes(2)
        };
        httpClient.DefaultRequestHeaders.Add("User-Agent", BrowserUserAgent);
        return httpClient;
    }
}
