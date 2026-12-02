using System.Net;

namespace KicktippIntegration.Authentication;

/// <summary>
/// Detects an expired or rejected Kicktipp session without retrying the request.
/// </summary>
public sealed class KicktippAuthenticationHandler : DelegatingHandler
{
    public const string DefaultBaseUrl = "https://www.kicktipp.de";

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

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        var path = response.RequestMessage?.RequestUri?.AbsolutePath;
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            || path?.EndsWith("/profil/login", StringComparison.OrdinalIgnoreCase) == true
            || path?.EndsWith("/profil/loginaction", StringComparison.OrdinalIgnoreCase) == true)
        {
            response.Dispose();
            throw new KicktippAuthenticationException();
        }

        return response;
    }
}
