using System.Globalization;
using System.Net;
using Leitstelle.Core.Routing;
using Leitstelle.Domain.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Leitstelle.Tests.Core;

public class OsrmRouteServiceTests
{
    private static readonly Point Hauptplatz = new(48.306, 14.286);
    private static readonly Point Hospital = new(48.3035, 14.306);

    [Fact]
    public async Task Reads_the_road_from_the_answer()
    {
        var internet = new FakeInternet("""
            {"code":"Ok","routes":[{"distance":2415.4,"geometry":{"type":"LineString",
            "coordinates":[[14.286197,48.306079],[14.286232,48.306045],[14.305513,48.30312]]}}]}
            """);

        var road = await Service(internet).GetRoad(Hauptplatz, Hospital);

        Assert.Equal([new(48.306079, 14.286197), new(48.306045, 14.286232), new(48.30312, 14.305513)], road);
    }

    [Fact]
    public async Task Writes_numbers_with_a_dot_even_on_a_german_computer()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de-AT");
        var internet = new FakeInternet("{}");

        await Service(internet).GetRoad(Hauptplatz, Hospital);

        Assert.Contains("/driving/14.286,48.306;14.306,48.3035?", internet.LastUrl);
    }

    [Fact]
    public async Task Reads_the_distance_of_every_start_in_the_same_order()
    {
        var internet = new FakeInternet("""{"code":"Ok","distances":[[0],[2642.3],[3317.2]]}""");

        var meters = await Service(internet).GetMeters([Hauptplatz, Hospital], Hospital);

        Assert.Equal([2642.3, 3317.2], meters);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    [InlineData(HttpStatusCode.OK, "this is not json")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task Uses_a_straight_line_if_the_service_does_not_work(HttpStatusCode code, string answer)
    {
        var service = Service(new FakeInternet(answer, code));

        Assert.Equal([Hauptplatz, Hospital], await service.GetRoad(Hauptplatz, Hospital));
        var meters = Assert.Single(await service.GetMeters([Hauptplatz], Hospital));
        Assert.InRange(meters, 1450, 1550);
    }

    private static OsrmRouteService Service(FakeInternet internet)
    {
        var http = new HttpClient(internet) { BaseAddress = new Uri("https://routes.test") };
        return new OsrmRouteService(http, NullLogger<OsrmRouteService>.Instance);
    }

    private class FakeInternet(string answer, HttpStatusCode code = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string LastUrl { get; private set; } = "";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            LastUrl = request.RequestUri!.ToString();
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(answer) });
        }
    }
}
