using Leitstelle.Domain.Exceptions;
using Leitstelle.Domain.Models;

namespace Leitstelle.Tests.Domain;

public class VehicleTests
{
    private static readonly Point Station = new(48.30, 14.28);
    private static readonly Point Patient = new(48.31, 14.28);
    private static readonly Point Halfway = new(48.305, 14.28);

    private readonly Vehicle vehicle = new("RTW 1", Station);

    [Fact]
    public void Waits_at_the_station_at_first()
    {
        Assert.Equal(2, vehicle.StatusCode);
        Assert.True(vehicle.IsFree);
        Assert.Equal(Station, vehicle.Position);
    }

    [Fact]
    public void Drives_one_step_per_second_to_the_patient()
    {
        vehicle.StartMission(Patient);
        Assert.Equal(3, vehicle.StatusCode);
        Assert.False(vehicle.IsFree);

        vehicle.StartRoute([Halfway, Patient]);
        vehicle.NextSecond();
        Assert.Equal(Halfway, vehicle.Position);
        Assert.Equal(3, vehicle.StatusCode);

        vehicle.NextSecond();
        Assert.Equal(Patient, vehicle.Position);
        Assert.Equal(4, vehicle.StatusCode);
    }

    [Fact]
    public void Crew_does_the_whole_mission_by_itself()
    {
        vehicle.StartMission(Patient);
        Drive(Patient);
        Assert.Equal(4, vehicle.StatusCode);

        Seconds(7);
        Assert.Equal(4, vehicle.StatusCode);
        Seconds(1);
        Assert.Equal(7, vehicle.StatusCode);
        Assert.Equal(City.Hospital, vehicle.Destination);

        Drive(City.Hospital);
        Assert.Equal(8, vehicle.StatusCode);

        Seconds(6);
        Assert.Equal(1, vehicle.StatusCode);
        Assert.True(vehicle.IsFree);
        Assert.Equal(Station, vehicle.Destination);

        Drive(Station);
        Assert.Equal(2, vehicle.StatusCode);
    }

    [Fact]
    public void Needs_a_new_route_for_every_drive_and_waits_until_it_has_one()
    {
        Assert.False(vehicle.NeedsRoute);

        vehicle.StartMission(Patient);
        Assert.True(vehicle.NeedsRoute);
        vehicle.NextSecond();
        Assert.Equal(Station, vehicle.Position);

        Drive(Patient);
        Assert.False(vehicle.NeedsRoute);
        Seconds(8);
        Assert.True(vehicle.NeedsRoute);
    }

    [Fact]
    public void Knows_how_many_seconds_are_left_until_it_arrives()
    {
        Assert.Null(vehicle.SecondsToArrival);
        vehicle.StartMission(Patient);
        vehicle.StartRoute([Halfway, Patient]);
        Assert.Equal(2, vehicle.SecondsToArrival);
        vehicle.NextSecond();
        Assert.Equal(1, vehicle.SecondsToArrival);
    }

    [Fact]
    public void Cannot_start_a_second_mission_while_busy()
    {
        vehicle.StartMission(Patient);
        Assert.Throws<RuleException>(() => vehicle.StartMission(Halfway));
    }

    [Fact]
    public void Can_be_sent_again_on_the_way_home()
    {
        vehicle.StartMission(Patient);
        vehicle.CancelMission();
        Assert.Equal(1, vehicle.StatusCode);
        Assert.Equal(Station, vehicle.Destination);

        vehicle.StartMission(Halfway);
        Assert.Equal(3, vehicle.StatusCode);
        Assert.Equal(Halfway, vehicle.Destination);
    }

    [Fact]
    public void Cannot_be_cancelled_when_the_crew_is_with_the_patient()
    {
        vehicle.StartMission(Patient);
        Drive(Patient);
        Assert.Throws<RuleException>(() => vehicle.CancelMission());
    }

    private void Drive(Point to)
    {
        vehicle.StartRoute([to]);
        vehicle.NextSecond();
    }

    private void Seconds(int count)
    {
        for (var i = 0; i < count; i++) vehicle.NextSecond();
    }
}
