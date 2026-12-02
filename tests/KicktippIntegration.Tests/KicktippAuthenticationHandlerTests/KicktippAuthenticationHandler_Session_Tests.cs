using KicktippIntegration.Authentication;
using KicktippIntegration.Tests.Shared;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace KicktippIntegration.Tests.KicktippAuthenticationHandlerTests;

public class KicktippAuthenticationHandler_Session_Tests : WireMockTestBase
{
    [Test]
    public async Task Sends_only_the_configured_login_cookie_on_the_first_request()
    {
        const string path = "/pes-squad/tippabgabe";
        Server.Given(Request.Create().WithPath(path).WithHeader("Cookie", "login=fixture-cookie").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("Authenticated"));

        using var client = CreateClient("fixture-cookie");
        using var response = await client.GetAsync(path);

        await Assert.That(response.IsSuccessStatusCode).IsTrue();
        await Assert.That(Server.LogEntries.Count()).IsEqualTo(1);
    }

    [Test]
    public async Task Captured_prediction_page_is_accepted()
    {
        const string community = "ehonda-test-buli";
        StubWithRealFixture(community, "tippabgabe");

        using var client = CreateClient("fixture-cookie");
        using var response = await client.GetAsync($"/{community}/tippabgabe");

        await Assert.That(response.IsSuccessStatusCode).IsTrue();
    }

    [Test]
    [Arguments(401)]
    [Arguments(403)]
    [Arguments(302)]
    [Arguments(307)]
    [Arguments(308)]
    public async Task Rejected_session_is_reported_without_replaying_the_post(int status)
    {
        const string path = "/pes-squad/tippabgabe";
        const string loginPath = "/pes-squad/profil/login";
        Server.Given(Request.Create().WithPath(path).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Location", loginPath));
        StubHtmlResponse(loginPath, "<form id='loginForm'></form>");

        using var client = CreateClient("fixture-cookie");
        using var content = new StringContent("test");
        await Assert.That(() => client.PostAsync(path, content))
            .Throws<KicktippAuthenticationException>()
            .WithMessageContaining("renew its login cookie");

        await Assert.That(Server.LogEntries.Count(entry => entry.RequestMessage.Method == "POST")).IsEqualTo(1);
        await Assert.That(Server.LogEntries.Count(entry => entry.RequestMessage.Path == loginPath)).IsEqualTo(0);
    }

    [Test]
    [Arguments("loginForm", "text/html; charset=utf-8")]
    [Arguments("loginFormular", "application/xhtml+xml")]
    [Arguments("loginForm", null)]
    public async Task Login_form_on_original_post_url_is_an_authentication_failure(string formId, string? contentType)
    {
        const string path = "/pes-squad/tippabgabe";
        var reply = Response.Create().WithStatusCode(200).WithBody($"<form id=\"{formId}\"></form>");
        if (contentType is not null)
        {
            reply.WithHeader("Content-Type", contentType);
        }
        Server.Given(Request.Create().WithPath(path).UsingPost()).RespondWith(reply);

        using var client = CreateClient("fixture-cookie");
        using var content = new StringContent("test");
        await Assert.That(() => client.PostAsync(path, content)).Throws<KicktippAuthenticationException>();
        await Assert.That(Server.LogEntries.Count()).IsEqualTo(1);
    }

    [Test]
    [Arguments(302)]
    [Arguments(303)]
    public async Task Successful_post_follows_same_origin_redirect_as_get(int status)
    {
        const string path = "/pes-squad/tippabgabe";
        Server.Given(Request.Create().WithPath(path).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Location", path + "?gespeichert=true"));
        Server.Given(Request.Create().WithPath(path).WithParam("gespeichert", "true")
                .WithHeader("Cookie", "login=fixture-cookie").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200)
                .WithHeader("Content-Type", "text/html; charset=utf-8")
                .WithBody("<html><body>Saved</body></html>"));

        using var client = CreateClient("fixture-cookie");
        using var content = new StringContent("test");
        using var response = await client.PostAsync(path, content);

        await Assert.That(response.IsSuccessStatusCode).IsTrue();
        await Assert.That(await response.Content.ReadAsStringAsync()).Contains("Saved");
        await Assert.That(Server.LogEntries.Count()).IsEqualTo(2);
    }

    [Test]
    public async Task Production_cookie_is_scoped_to_the_https_host()
    {
        var origin = new Uri(KicktippAuthenticationHandler.DefaultBaseUrl);
        var cookies = KicktippAuthenticationHandler.CreateCookieContainer(origin, "fixture-cookie");

        await Assert.That(cookies.GetCookieHeader(origin)).IsEqualTo("login=fixture-cookie");
        await Assert.That(cookies.GetCookieHeader(new Uri("http://www.kicktipp.de"))).IsEmpty();
        await Assert.That(cookies.GetCookieHeader(new Uri("https://example.com"))).IsEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("value; SESSION=invalid-example")]
    public async Task Missing_or_invalid_cookie_is_rejected_without_exposing_its_value(string cookie)
    {
        await Assert.That(() => KicktippAuthenticationHandler.CreateCookieContainer(new Uri(ServerUrl), cookie))
            .Throws<InvalidOperationException>()
            .WithMessageContaining("KICKTIPP_LOGIN_COOKIE");
    }

    private HttpClient CreateClient(string loginCookie)
    {
        var origin = new Uri(ServerUrl);
        return new HttpClient(new KicktippAuthenticationHandler
        {
            InnerHandler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                CookieContainer = KicktippAuthenticationHandler.CreateCookieContainer(origin, loginCookie)
            }
        })
        {
            BaseAddress = origin
        };
    }
}
