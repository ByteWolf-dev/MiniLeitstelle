namespace Leitstelle.Domain.Models;

public static class City
{
    public static readonly Point Hospital = new(48.3031, 14.3055);

    public const double South = 48.26;
    public const double North = 48.33;
    public const double West = 14.24;
    public const double East = 14.34;

    public static Point RandomPlace() => new(
        South + Random.Shared.NextDouble() * (North - South),
        West + Random.Shared.NextDouble() * (East - West));
}
