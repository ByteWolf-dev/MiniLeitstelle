using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Exceptions;
using Leitstelle.Domain.Models;

namespace Leitstelle.Tests.Domain;

public class EmergencyTests
{
    private static readonly Point Place = new(48.31, 14.28);
    private static readonly DateTime Noon = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    private readonly Emergency emergency = new("Chest pain", priority: 1, Place, createdAt: Noon);
    private readonly Vehicle vehicle = new("RTW 1", new Point(48.30, 14.28));

    [Fact]
    public void Sending_an_ambulance_starts_its_mission()
    {
        emergency.Send(vehicle);

        Assert.Equal(EmergencyStatus.Running, emergency.Status);
        Assert.Equal(Place, vehicle.Destination);
        Assert.Equal(3, vehicle.StatusCode);
    }

    [Fact]
    public void Only_one_ambulance_can_be_sent()
    {
        emergency.Send(vehicle);
        var second = new Vehicle("RTW 2", Place);

        Assert.Throws<RuleException>(() => emergency.Send(second));
        Assert.True(second.IsFree);
    }

    [Fact]
    public void Remembers_how_long_the_patient_waited()
    {
        emergency.Send(vehicle);
        emergency.Follow(vehicle, Noon.AddSeconds(10));
        Assert.Null(emergency.ResponseSeconds);

        Until(4);
        emergency.Follow(vehicle, Noon.AddSeconds(42));
        emergency.Follow(vehicle, Noon.AddSeconds(43));

        Assert.Equal(42, emergency.ResponseSeconds);
    }

    [Fact]
    public void Is_done_when_the_ambulance_is_free_again()
    {
        emergency.Send(vehicle);
        Until(8);
        emergency.Follow(vehicle, Noon);
        Assert.Equal(EmergencyStatus.Running, emergency.Status);

        Until(1);
        emergency.Follow(vehicle, Noon);
        Assert.Equal(EmergencyStatus.Done, emergency.Status);
    }

    [Fact]
    public void Can_be_cancelled_while_waiting_but_only_once()
    {
        emergency.Cancel(null);
        Assert.Equal(EmergencyStatus.Cancelled, emergency.Status);
        Assert.Throws<RuleException>(() => emergency.Cancel(null));
    }

    [Fact]
    public void Cancelling_on_the_way_makes_the_ambulance_free()
    {
        emergency.Send(vehicle);
        emergency.Cancel(vehicle);
        Assert.True(vehicle.IsFree);
    }

    [Fact]
    public void Cannot_be_cancelled_when_the_crew_is_with_the_patient()
    {
        emergency.Send(vehicle);
        Until(4);
        Assert.Throws<RuleException>(() => emergency.Cancel(vehicle));
        Assert.Equal(EmergencyStatus.Running, emergency.Status);
    }

    private void Until(int statusCode)
    {
        for (var i = 0; i < 100 && vehicle.StatusCode != statusCode; i++)
        {
            if (vehicle.NeedsRoute) vehicle.StartRoute([vehicle.Destination]);
            vehicle.NextSecond();
        }
        Assert.Equal(statusCode, vehicle.StatusCode);
    }
}
