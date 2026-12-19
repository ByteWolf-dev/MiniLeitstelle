namespace Leitstelle.Domain.Models;

public record Point(double Lat, double Lng)
{
    private const double MetersPerDegree = 111_320;

    public double MetersTo(Point other)
    {
        var north = (other.Lat - Lat) * MetersPerDegree;
        var east = (other.Lng - Lng) * MetersPerDegree * Math.Cos(Lat * Math.PI / 180);
        return Math.Sqrt(north * north + east * east);
    }
}
