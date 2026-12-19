using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Leitstelle.Tests.Web;

public class LoginTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public LoginTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Theory]
    [InlineData("/")]
    [InlineData("/statistics.html")]
    [InlineData("/js/dispatch.js")]
    [InlineData("/api/vehicles")]
    public async Task Pages_and_api_open_only_after_the_login(string url)
    {
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url)).StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var answer = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        Assert.Equal("Basic", answer.Headers.WwwAuthenticate.Single().Scheme);
    }

    [Theory]
    [InlineData("/", "js/dispatch.js")]
    [InlineData("/roster.html", "<app-roster>")]
    [InlineData("/statistics.html", "js/statistics.js")]
    public async Task Every_page_shows_its_own_content(string url, string content)
    {
        Assert.Contains(content, await client.GetStringAsync(url));
    }

    [Fact]
    public async Task Nothing_changes_without_login()
    {
        var login = client.DefaultRequestHeaders.Authorization;
        client.DefaultRequestHeaders.Authorization = null;
        var answer = await client.PostAsync("/api/emergencies/random", null);
        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);

        client.DefaultRequestHeaders.Authorization = login;
        Assert.Empty((await client.GetFromJsonAsync<List<EmergencyRow>>("/api/emergencies"))!);
    }

    [Theory]
    [InlineData("tester:wrong")]
    [InlineData("wrong:test:pass")]
    [InlineData("tester:")]
    [InlineData("tester")]
    [InlineData("")]
    public async Task Wrong_login_is_refused_and_logged(string userAndPassword)
    {
        client.DefaultRequestHeaders.Authorization = TestApp.Login(userAndPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/vehicles")).StatusCode);
        Assert.Contains("Warning: Login failed.", app.Log.Lines);
    }

    [Theory]
    [InlineData("Basic", "this is not base64!")]
    [InlineData("Bearer", "abc")]
    public async Task Broken_header_is_refused(string scheme, string value)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(scheme, value);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/vehicles")).StatusCode);
    }

    [Fact]
    public async Task The_hash_itself_is_not_a_password()
    {
        var hash = app.Services.GetRequiredService<IConfiguration>()["Login:PasswordHash"];
        client.DefaultRequestHeaders.Authorization = TestApp.Login($"tester:{hash}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/vehicles")).StatusCode);
    }

    [Fact]
    public void App_does_not_start_without_a_password()
    {
        using var withoutPassword = app.WithWebHostBuilder(builder => builder.UseSetting("Login:PasswordHash", ""));
        Assert.Throws<InvalidOperationException>(() => withoutPassword.CreateClient());
    }
}
