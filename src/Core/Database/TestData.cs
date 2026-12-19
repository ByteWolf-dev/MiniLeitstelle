using Leitstelle.Domain.Enums;
using Leitstelle.Domain.Models;

namespace Leitstelle.Core.Database;

public static class TestData
{
    private static readonly string[] Descriptions =
    [
        "Chest pain", "Fall at home", "Car accident", "Burn", "Breathing problems", "Broken arm", "Dizziness",
        "Allergic reaction", "Back pain", "Cut on the hand", "Unconscious person", "Fall from a ladder"
    ];

    private static readonly string[] People =
    [
        "ANNA", "BENE", "CARA", "DAVI", "ELIF", "FINN", "GRET", "HUGO", "IDA1", "JONA", "KIRA", "LEON", "MARA", "NILS", "OLGA",
        "PAUL", "QUIN", "ROSA", "SIMO", "TINA", "URSI", "VERA", "WILL", "XENI", "YARA", "ZENO", "EMIL", "LARA", "OTTO", "PIA1"
    ];

    public static void Fill(AppDb db, DateOnly today, DateTime now)
    {
        AddVehicles(db);
        AddShifts(db, today);
        if (!db.Emergencies.Any()) AddOldEmergencies(db, now);
        AddWaitingEmergencies(db, now);
    }

    public static void AddVehicles(AppDb db)
    {
        if (db.Vehicles.Any()) return;

        Vehicle[] vehicles =
        [
            new("RTW 1", new Point(48.3165, 14.2830)),
            new("RTW 2", new Point(48.2905, 14.2915)),
            new("RTW 3", new Point(48.2890, 14.2660)),
            new("RTW 4", new Point(48.2690, 14.3080)),
            new("RTW 5", new Point(48.3130, 14.3150))
        ];

        foreach (var vehicle in vehicles)
        {
            db.Vehicles.Add(vehicle);
            db.SaveChanges();
        }
    }

    private static void AddShifts(AppDb db, DateOnly today)
    {
        var filled = db.Shifts.Select(s => s.Date).Distinct().ToList();
        for (var day = today.AddDays(-7); day <= today.AddDays(21); day = day.AddDays(1))
            if (!filled.Contains(day)) AddDay(db, day);
        db.SaveChanges();
    }

    private static void AddDay(AppDb db, DateOnly day)
    {
        var mixed = People.ToArray();
        Random.Shared.Shuffle(mixed);
        var next = 0;

        Add(ShiftType.RTW, "1", new(7, 0), new(19, 0), 2);
        Add(ShiftType.RTW, "2", new(7, 0), new(19, 0), 3);
        Add(ShiftType.BH, "12", new(7, 30), new(17, 0), 3);
        Add(ShiftType.NKW, "3", new(8, 0), new(18, 0), 3);
        Add(ShiftType.KTW, "14", new(8, 0), new(17, 0), 2);
        Add(ShiftType.KTW, "15", new(9, 0), new(18, 30), 2);
        Add(ShiftType.RTW, "1", new(19, 0), new(7, 0), 2);
        Add(ShiftType.RTW, "2", new(19, 0), new(7, 0), 3);
        Add(ShiftType.LS, null, new(18, 15), new(6, 15), 1);
        Add(ShiftType.NKW, "3", new(18, 30), new(8, 0), 2);

        void Add(ShiftType type, string? car, TimeOnly start, TimeOnly end, int people)
        {
            db.Shifts.Add(new Shift
            {
                Date = day, Start = start, End = end, Type = type, Car = car,
                Driver = mixed[next++],
                Medic = people >= 2 ? mixed[next++] : null,
                Third = people >= 3 ? mixed[next++] : null
            });
        }
    }

    private static void AddOldEmergencies(AppDb db, DateTime now)
    {
        var cars = db.Vehicles.ToList();
        for (var i = 60; i > 0; i--)
        {
            var emergency = NewEmergency(now.AddHours(-3 * i));
            if (i % 6 == 0) emergency.Cancel(null);
            else PlayMission(emergency, cars[Random.Shared.Next(cars.Count)], Random.Shared.Next(10, 60));
            db.Emergencies.Add(emergency);
            db.SaveChanges();
        }
    }

    private static void AddWaitingEmergencies(AppDb db, DateTime now)
    {
        var yesterday = now.AddHours(-12);
        foreach (var old in db.Emergencies.Where(e => e.Status == EmergencyStatus.Waiting && e.CreatedAt < yesterday))
            old.Cancel(null);
        db.SaveChanges();

        if (db.Emergencies.Any(e => e.Status == EmergencyStatus.Waiting)) return;
        for (var i = 0; i < 4; i++) db.Emergencies.Add(NewEmergency(now));
        db.SaveChanges();
    }

    private static Emergency NewEmergency(DateTime createdAt)
    {
        var description = Descriptions[Random.Shared.Next(Descriptions.Length)];
        return new Emergency(description, Random.Shared.Next(1, 4), City.RandomPlace(), createdAt);
    }

    private static void PlayMission(Emergency emergency, Vehicle car, int responseSeconds)
    {
        emergency.Send(car);
        while (car.Status != VehicleStatus.AtStation)
        {
            if (car.NeedsRoute) car.StartRoute([car.Destination]);
            car.NextSecond();
            emergency.Follow(car, emergency.CreatedAt.AddSeconds(responseSeconds));
        }
    }
}
