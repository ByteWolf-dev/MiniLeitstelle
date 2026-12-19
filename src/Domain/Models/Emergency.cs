using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Exceptions;

namespace Leitstelle.Domain.Models;

public class Emergency
{
    public int Id { get; private set; }
    public string Description { get; private set; } = "";
    public int Priority { get; private set; }
    public Point Place { get; private set; } = null!;
    public EmergencyStatus Status { get; private set; } = EmergencyStatus.Waiting;
    public int? VehicleId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ArrivedAt { get; private set; }

    public int? ResponseSeconds => ArrivedAt == null ? null : (int)(ArrivedAt.Value - CreatedAt).TotalSeconds;

    private Emergency() { }

    public Emergency(string description, int priority, Point place, DateTime createdAt)
    {
        Description = description;
        Priority = priority;
        Place = place;
        CreatedAt = createdAt;
    }

    public void Send(Vehicle vehicle)
    {
        if (Status != EmergencyStatus.Waiting) throw new RuleException("This emergency is not waiting any more.");

        vehicle.StartMission(Place);
        VehicleId = vehicle.Id;
        Status = EmergencyStatus.Running;
    }

    public void Cancel(Vehicle? vehicle)
    {
        if (Status is EmergencyStatus.Done or EmergencyStatus.Cancelled)
            throw new RuleException("This emergency is already over.");

        vehicle?.CancelMission();
        Status = EmergencyStatus.Cancelled;
    }

    public void Follow(Vehicle vehicle, DateTime now)
    {
        if (vehicle.Status == VehicleStatus.OnScene && ArrivedAt == null) ArrivedAt = now;
        if (vehicle.IsFree) Status = EmergencyStatus.Done;
    }
}
