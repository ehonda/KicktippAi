using AngleSharp.Html.Parser;
using System.Net;

namespace KicktippIntegration.Authentication;

/// <summary>
/// Detects an expired or rejected Kicktipp session without retrying the request.
/// </summary>
public sealed class KicktippAuthenticationHandler : DelegatingHandler
{
    public const string DefaultBaseUrl = "https://www.kicktipp.de";
    private const int MaxRedirects = 50;

    public static CookieContainer CreateCookieContainer(Uri origin, string loginCookie)
    {
        if (string.IsNullOrWhiteSpace(loginCookie))
        {
            throw new InvalidOperationException("KICKTIPP_LOGIN_COOKIE is required. Sign in to Kicktipp and supply the value of the login cookie.");
        }

        if (loginCookie.Any(character => character <= ' ' || character >= '\x7f'
            || character is '"' or ',' or ';' or '\\'))
        {
            throw new InvalidOperationException("KICKTIPP_LOGIN_COOKIE must contain the value of the Kicktipp login cookie only.");
        }

        var cookies = new CookieContainer();
        try
        {
            cookies.Add(origin, new Cookie("login", loginCookie, "/")
            {
                Secure = origin.Scheme == Uri.UriSchemeHttps
            });
        }
        catch (CookieException)
        {
            throw new InvalidOperationException("KICKTIPP_LOGIN_COOKIE must contain the value of the Kicktipp login cookie only.");
        }

        return cookies;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
        => SendFollowingRedirectsAsync(request, MaxRedirects, cancellationToken);

    private async Task<HttpResponseMessage> SendFollowingRedirectsAsync(
        HttpRequestMessage request,
        int redirectsRemaining,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        try
        {
            var origin = request.RequestUri!;
            var target = GetRedirectTarget(origin, response);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                || IsLoginPath(response.RequestMessage?.RequestUri ?? origin)
                || (target is not null && IsSameOrigin(origin, target) && IsLoginPath(target))
                || await ContainsLoginFormAsync(response, cancellationToken))
            {
                throw new KicktippAuthenticationException();
            }

            var method = GetRedirectMethod(request.Method, response.StatusCode);
            if (redirectsRemaining == 0 || target is null || !IsSameOrigin(origin, target) || method is null)
            {
                return response;
            }

            response.Dispose();
            using var redirect = new HttpRequestMessage(method, target)
            {
                Version = request.Version,
                VersionPolicy = request.VersionPolicy
            };
            foreach (var header in request.Headers)
            {
                redirect.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            redirect.Headers.TransferEncodingChunked = null;
            return await SendFollowingRedirectsAsync(redirect, redirectsRemaining - 1, cancellationToken);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static Uri? GetRedirectTarget(Uri origin, HttpResponseMessage response)
    {
        return response.StatusCode is HttpStatusCode.MultipleChoices or HttpStatusCode.MovedPermanently
            or HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect
            && response.Headers.Location is { } location
            && Uri.TryCreate(origin, location, out var target) ? target : null;
    }

    private static HttpMethod? GetRedirectMethod(HttpMethod method, HttpStatusCode status)
    {
        if (method == HttpMethod.Get || method == HttpMethod.Head)
        {
            return method;
        }

        // Follow a redirect after submission only if the next request is a GET.
        return status == HttpStatusCode.SeeOther
            || (method == HttpMethod.Post && status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found)
            ? HttpMethod.Get : null;
    }

    private static bool IsSameOrigin(Uri origin, Uri target) =>
        origin.Scheme == target.Scheme && origin.Host == target.Host && origin.Port == target.Port;

    private static bool IsLoginPath(Uri uri) =>
        uri.AbsolutePath.EndsWith("/profil/login", StringComparison.OrdinalIgnoreCase)
        || uri.AbsolutePath.EndsWith("/profil/loginaction", StringComparison.OrdinalIgnoreCase);

    private static async Task<bool> ContainsLoginFormAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (!response.IsSuccessStatusCode || (mediaType is not null
            && !string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!html.Contains("loginForm", StringComparison.OrdinalIgnoreCase)
            && !html.Contains("/profil/loginaction", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var document = await new HtmlParser().ParseDocumentAsync(html, cancellationToken);
        return document.QuerySelector("form#loginForm, form#loginFormular, form[action$='/profil/loginaction']") is not null;
    }
}
