using Leitstelle.Domain.Models;

namespace Leitstelle.Domain.Routing;

public static class RouteSplitter
{
    public static List<Point> Split(List<Point> road, double metersPerStep)
    {
        var steps = new List<Point>();
        var metersToNextStep = metersPerStep;

        for (var i = 0; i < road.Count - 1; i++)
        {
            var from = road[i];
            var to = road[i + 1];

            while (from.MetersTo(to) > metersToNextStep)
            {
                from = Between(from, to, metersToNextStep / from.MetersTo(to));
                steps.Add(from);
                metersToNextStep = metersPerStep;
            }

            metersToNextStep -= from.MetersTo(to);
        }

        steps.Add(road[^1]);
        return steps;
    }

    private static Point Between(Point from, Point to, double part)
    {
        return new Point(
            from.Lat + (to.Lat - from.Lat) * part,
            from.Lng + (to.Lng - from.Lng) * part);
    }
}
