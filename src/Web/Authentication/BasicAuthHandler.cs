using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Leitstelle.Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Leitstelle.Web.Authentication;

public class BasicAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory loggers, UrlEncoder encoder,
    IConfiguration settings, SystemCounter counter)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggers, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header) || header.Scheme != "Basic")
            return Task.FromResult(AuthenticateResult.NoResult());

        if (!IsCorrect(header.Parameter ?? ""))
        {
            Logger.LogWarning("Login failed.");
            counter.CountFailedLogin();
            return Task.FromResult(AuthenticateResult.Fail("Wrong user or password."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, settings["Login:User"]!)], Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private bool IsCorrect(string sent)
    {
        var bytes = new byte[sent.Length];
        if (!Convert.TryFromBase64String(sent, bytes, out var length)) return false;

        var parts = Encoding.UTF8.GetString(bytes, 0, length).Split(':', 2);
        if (parts.Length != 2) return false;

        var result = new PasswordHasher<string>().VerifyHashedPassword(parts[0], settings["Login:PasswordHash"]!, parts[1]);
        return result != PasswordVerificationResult.Failed && parts[0] == settings["Login:User"];
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Basic realm=\"Leitstelle Mini\", charset=\"UTF-8\"";
        return base.HandleChallengeAsync(properties);
    }
}
