using System.Net;
using System.Net.Http.Json;

namespace Leitstelle.Tests.Web;

public class ShiftsApiTests : IDisposable
{
    private const string Monday = "2026-12-21";
    private readonly TestApp app = new();
    private readonly HttpClient client;

    public ShiftsApiTests() => client = app.CreateClient();
    public void Dispose() => app.Dispose();

    [Fact]
    public async Task Create_saves_a_shift_and_says_where_to_find_it()
    {
        var answer = await Create("ANNA", "07:00", "19:00");

        Assert.Equal(HttpStatusCode.Created, answer.StatusCode);
        var shift = await client.GetFromJsonAsync<ShiftRow>(answer.Headers.Location);
        Assert.Equal(("ANNA", Monday, "07:00:00", "RTW", false), (shift!.Driver, shift.Date, shift.Start, shift.Type, shift.IsNight));
    }

    [Fact]
    public async Task Read_shows_only_one_day_sorted_by_start()
    {
        await Create("LATE", "18:00", "08:00");
        await Create("EARLY", "07:00", "19:00");
        await Create("OTHER", "07:00", "19:00", date: "2026-12-22");

        var shifts = await GetMonday();

        Assert.Equal(["EARLY", "LATE"], shifts.Select(s => s.Driver));
        Assert.Equal([false, true], shifts.Select(s => s.IsNight));
    }

    [Fact]
    public async Task Update_changes_only_this_shift()
    {
        var id = (await (await Create("ANNA", "07:00", "19:00")).Content.ReadFromJsonAsync<ShiftRow>())!.Id;
        await Create("BENE", "08:00", "19:00");

        var answer = await client.PutAsJsonAsync($"/api/shifts/{id}", Input("CARA", "07:30", "19:00", Monday));

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(["CARA", "BENE"], (await GetMonday()).Select(s => s.Driver));
    }

    [Fact]
    public async Task Delete_removes_only_this_shift()
    {
        var id = (await (await Create("ANNA", "07:00", "19:00")).Content.ReadFromJsonAsync<ShiftRow>())!.Id;
        await Create("BENE", "08:00", "19:00");

        var answer = await client.DeleteAsync($"/api/shifts/{id}");

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(["BENE"], (await GetMonday()).Select(s => s.Driver));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/shifts/{id}")).StatusCode);
    }

    [Fact]
    public async Task Unknown_shift_is_not_found()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/shifts/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/shifts/999", Input("ANNA", "07:00", "19:00", Monday))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/shifts/999")).StatusCode);
    }

    [Fact]
    public async Task Wrong_input_is_refused_when_creating_and_changing()
    {
        var id = (await (await Create("ANNA", "07:00", "19:00")).Content.ReadFromJsonAsync<ShiftRow>())!.Id;

        var create = await Create("", "07:00", "19:00");
        var update = await client.PutAsJsonAsync($"/api/shifts/{id}", Input("", "07:00", "19:00", Monday));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.Contains("Please enter a driver.", await update.Content.ReadAsStringAsync());
        Assert.Equal(["ANNA"], (await GetMonday()).Select(s => s.Driver));
    }

    [Fact]
    public async Task System_numbers_count_requests_seconds_and_failed_logins()
    {
        await client.GetAsync("/api/vehicles");
        using var stranger = app.CreateClient();
        stranger.DefaultRequestHeaders.Authorization = TestApp.Login("tester:wrong");
        await stranger.GetAsync("/api/vehicles");
        await app.Seconds(3);

        var numbers = await client.GetFromJsonAsync<SystemRow>("/api/statistics/system");

        Assert.Equal(new SystemRow(3, 3, 1), numbers);
    }

    private static object Input(string driver, string start, string end, string date) =>
        new { date, start, end, type = "RTW", car = "1", driver };

    private Task<HttpResponseMessage> Create(string driver, string start, string end, string date = Monday) =>
        client.PostAsJsonAsync("/api/shifts", Input(driver, start, end, date));

    private async Task<List<ShiftRow>> GetMonday() =>
        (await client.GetFromJsonAsync<List<ShiftRow>>($"/api/shifts?date={Monday}"))!;

    private record ShiftRow(int Id, string Date, string Start, string End, string Type, string? Car, string Driver, bool IsNight);
    private record SystemRow(int Requests, int SimulatedSeconds, int FailedLogins);
}
