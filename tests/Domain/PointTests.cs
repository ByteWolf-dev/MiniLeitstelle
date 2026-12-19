using Leitstelle.Domain.Models;

namespace Leitstelle.Tests.Domain;

public class PointTests
{
    [Fact]
    public void Measures_the_distance_between_two_places_in_meters()
    {
        var linz = new Point(48.3060, 14.2860);
        var vienna = new Point(48.2082, 16.3738);

        Assert.InRange(linz.MetersTo(vienna), 153_000, 157_000);
    }
}
