using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using Leitstelle.Core.Database;
using Leitstelle.Core.Routing;
using Leitstelle.Core.Services;
using Leitstelle.Domain.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Leitstelle.Tests.Web;

public class TestApp : WebApplicationFactory<Program>
{
    private static readonly string PasswordHash = new PasswordHasher<string>().HashPassword("", "test:pass");
    private readonly string database = $@"Server=(localdb)\MSSQLLocalDB;Database=LeitstelleTest-{Guid.NewGuid()};Connect Timeout=60";

    public FakeClock Clock { get; } = new();
    public FakeRouteService Routes { get; } = new();
    public FakeLog Log { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Database", database);
        builder.UseSetting("Login:User", "tester");
        builder.UseSetting("Login:PasswordHash", PasswordHash);
        builder.UseSetting("TestData", "off");
        builder.UseSetting("Simulation", "off");
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IRouteService>(Routes));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
            services.AddSingleton<ILoggerProvider>(Log);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        TestData.AddVehicles(scope.ServiceProvider.GetRequiredService<AppDb>());
        return host;
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Authorization = Login("tester:test:pass");
    }

    public static AuthenticationHeaderValue Login(string userAndPassword)
    {
        return new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(userAndPassword)));
    }

    public async Task Seconds(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Clock.NextSecond();
            using var scope = Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<SimulationService>().NextSecond();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlServer(database).Options);
        db.Database.EnsureDeleted();
    }
}

public class FakeClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => now;
    public void NextSecond() => now = now.AddSeconds(1);
    public void NextDay() => now = now.AddDays(1);
}

public class FakeRouteService : IRouteService
{
    public int RoadQuestions { get; private set; }
    public bool IsBroken { get; set; }

    public Task<List<Point>> GetRoad(Point from, Point to)
    {
        RoadQuestions++;
        return Task.FromResult(new List<Point> { from, to });
    }

    public Task<List<double>> GetMeters(List<Point> starts, Point to)
    {
        if (IsBroken) throw new InvalidOperationException("secret detail");
        return Task.FromResult(starts.Select(s => s.MetersTo(to)).ToList());
    }
}

public class FakeLog : ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ILogger CreateLogger(string category) => this;
    public IDisposable? BeginScope<T>(T state) where T : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Dispose() { }

    public void Log<T>(LogLevel level, EventId id, T state, Exception? error, Func<T, Exception?, string> text)
    {
        Lines.Enqueue($"{level}: {text(state, error)}");
    }
}

public record VehicleRow(int Id, string Name, int StatusCode, bool IsFree, Point Position, Point Station);
public record EmergencyRow(int Id, string Description, int Priority, string Status, int? VehicleId, int? ResponseSeconds, Point Place);
public record DistanceRow(int VehicleId, int Meters);
