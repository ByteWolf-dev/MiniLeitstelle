using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Leitstelle.Domain.Models;
using Microsoft.Extensions.Logging;

namespace Leitstelle.Core.Routing;

public class OsrmRouteService(HttpClient http, ILogger<OsrmRouteService> logger) : IRouteService
{
    public async Task<List<Point>> GetRoad(Point from, Point to)
    {
        var url = $"/route/v1/driving/{Text(from)};{Text(to)}?overview=full&geometries=geojson";
        var answer = await Ask<RouteAnswer>(url);

        if (answer?.Routes == null) return [from, to];
        return answer.Routes[0].Geometry.Coordinates.Select(c => new Point(c[1], c[0])).ToList();
    }

    public async Task<List<double>> GetMeters(List<Point> starts, Point to)
    {
        var places = string.Join(";", starts.Prepend(to).Select(Text));
        var answer = await Ask<TableAnswer>($"/table/v1/driving/{places}?destinations=0&annotations=distance");

        return starts
            .Select((start, i) => answer?.Distances?[i + 1][0] ?? start.MetersTo(to))
            .ToList();
    }

    private async Task<T?> Ask<T>(string url) where T : class
    {
        try
        {
            return await http.GetFromJsonAsync<T>(url);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("The route service does not work, using a straight line: {Message}", error.Message);
            return null;
        }
    }

    private static string Text(Point p) => string.Create(CultureInfo.InvariantCulture, $"{p.Lng},{p.Lat}");

    private record RouteAnswer(List<RouteItem>? Routes);
    private record RouteItem(Geometry Geometry);
    private record Geometry(List<double[]> Coordinates);
    private record TableAnswer(List<double?[]>? Distances);
}
