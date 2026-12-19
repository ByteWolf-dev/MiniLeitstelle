using Leitstelle.Domain.Models;

namespace Leitstelle.Core.Routing;

public interface IRouteService
{
    Task<List<Point>> GetRoad(Point from, Point to);

    Task<List<double>> GetMeters(List<Point> starts, Point to);
}
