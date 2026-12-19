using System.Net;
using System.Net.Http.Json;

namespace Leitstelle.Tests.Web;

public class LoggingTests : IDisposable
{
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public LoggingTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Writes_down_what_the_dispatcher_does_but_not_what_happened_to_the_patient()
    {
        await client.PostAsJsonAsync("/api/emergencies", new { description = "Chest pain", priority = 1, lat = 48.30, lng = 14.28 });
        await client.PostAsync("/api/emergencies/1/send/2", null);
        await client.PostAsync("/api/emergencies/1/cancel", null);

        Assert.Contains("Information: Emergency 1 created with priority 1.", app.Log.Lines);
        Assert.Contains("Information: RTW 2 sent to emergency 1.", app.Log.Lines);
        Assert.Contains("Information: Emergency 1 cancelled.", app.Log.Lines);
        Assert.DoesNotContain(app.Log.Lines, line => line.StartsWith("Information: Emergency") && line.Contains("Chest pain"));
    }

    [Fact]
    public async Task Writes_down_every_status_change_of_an_ambulance()
    {
        await client.PostAsync("/api/emergencies/random", null);
        await client.PostAsync("/api/emergencies/1/send/1", null);

        await app.Seconds(200);

        var changes = app.Log.Lines.Where(line => line.StartsWith("Information: RTW 1 has status"));
        Assert.Equal(
        [
            "Information: RTW 1 has status 4 (OnScene).",
            "Information: RTW 1 has status 7 (ToHospital).",
            "Information: RTW 1 has status 8 (AtHospital).",
            "Information: RTW 1 has status 1 (FreeOnRadio).",
            "Information: RTW 1 has status 2 (AtStation)."
        ], changes);
    }

    [Fact]
    public async Task Unexpected_error_is_in_the_log_but_not_in_the_answer()
    {
        await client.PostAsync("/api/emergencies/random", null);
        app.Routes.IsBroken = true;

        var answer = await client.GetAsync("/api/emergencies/1/distances");

        Assert.Equal(HttpStatusCode.InternalServerError, answer.StatusCode);
        Assert.DoesNotContain("secret detail", await answer.Content.ReadAsStringAsync());
        Assert.Contains(app.Log.Lines, line => line.StartsWith("Error:"));
    }

    [Fact]
    public async Task Refused_request_is_in_the_log_with_its_reason()
    {
        await client.PostAsync("/api/emergencies/99/cancel", null);

        Assert.Contains("Information: Request refused with 404: Emergency not found.", app.Log.Lines);
    }
}
