using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Exceptions;

namespace Leitstelle.Domain.Models;

public class Vehicle
{
    private const int SecondsWithPatient = 8;
    private const int SecondsAtHospital = 6;

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public VehicleStatus Status { get; private set; } = VehicleStatus.AtStation;

    public Point Station { get; private set; } = null!;
    public Point Position { get; private set; } = null!;
    public Point Destination { get; private set; } = null!;

    public List<Point> Route { get; private set; } = [];
    public int RouteStep { get; private set; }

    public int SecondsLeft { get; private set; }

    public int Version { get; private set; }

    public int StatusCode => (int)Status;
    public bool IsFree => Status is VehicleStatus.FreeOnRadio or VehicleStatus.AtStation;
    public bool IsDriving => Status is VehicleStatus.FreeOnRadio or VehicleStatus.Driving or VehicleStatus.ToHospital;
    public bool NeedsRoute => IsDriving && Route.Count == 0;
    public int? SecondsToArrival => IsDriving && !NeedsRoute ? Route.Count - RouteStep : null;

    private Vehicle() { }

    public Vehicle(string name, Point station)
    {
        Name = name;
        Station = station;
        Position = station;
        Destination = station;
    }

    public void StartMission(Point patient)
    {
        if (!IsFree) throw new RuleException($"{Name} is busy (status {StatusCode}).");
        DriveTo(patient, VehicleStatus.Driving);
    }

    public void CancelMission()
    {
        if (Status != VehicleStatus.Driving) throw new RuleException("Too late: the crew is already with the patient.");
        DriveTo(Station, VehicleStatus.FreeOnRadio);
    }

    public void StartRoute(List<Point> steps)
    {
        Route = steps;
        RouteStep = 0;
    }

    public void NextSecond()
    {
        if (NeedsRoute) return;

        if (IsDriving)
        {
            Position = Route[RouteStep];
            RouteStep++;
            if (RouteStep == Route.Count) Arrive();
        }
        else if (SecondsLeft > 0)
        {
            SecondsLeft--;
            if (SecondsLeft == 0) Leave();
        }
    }

    private void Arrive()
    {
        Version++;
        Route = [];
        switch (Status)
        {
            case VehicleStatus.Driving:
                Status = VehicleStatus.OnScene;
                SecondsLeft = SecondsWithPatient;
                break;
            case VehicleStatus.ToHospital:
                Status = VehicleStatus.AtHospital;
                SecondsLeft = SecondsAtHospital;
                break;
            case VehicleStatus.FreeOnRadio:
                Status = VehicleStatus.AtStation;
                break;
        }
    }

    private void Leave()
    {
        if (Status == VehicleStatus.OnScene) DriveTo(City.Hospital, VehicleStatus.ToHospital);
        else DriveTo(Station, VehicleStatus.FreeOnRadio);
    }

    private void DriveTo(Point destination, VehicleStatus status)
    {
        Version++;
        Status = status;
        Destination = destination;
        Route = [];
    }
}
