using Leitstelle.Domain.Models;
using Leitstelle.Domain.Routing;

namespace Leitstelle.Tests.Domain;

public class RouteSplitterTests
{
    private readonly Point start = new(48.30, 14.28);
    private readonly Point end = new(48.31, 14.28);

    [Fact]
    public void Cuts_a_road_into_equal_pieces_and_stops_at_the_end()
    {
        var steps = RouteSplitter.Split([start, end], metersPerStep: 500);

        Assert.Equal(3, steps.Count);
        Assert.Equal(500, start.MetersTo(steps[0]), tolerance: 1);
        Assert.Equal(500, steps[0].MetersTo(steps[1]), tolerance: 1);
        Assert.Equal(end, steps[2]);
    }

    [Fact]
    public void Keeps_the_same_speed_around_corners()
    {
        var corner = new Point(48.303, 14.28);
        var east = new Point(48.303, 14.29);

        var steps = RouteSplitter.Split([start, corner, east], metersPerStep: 500);

        Assert.Equal(166, corner.MetersTo(steps[0]), tolerance: 1);
        Assert.Equal(3, steps.Count);
    }

    [Fact]
    public void Works_when_we_are_already_there()
    {
        Assert.Equal([start], RouteSplitter.Split([start, start], metersPerStep: 500));
    }
}
