using Leitstelle.Core.Services;

namespace Leitstelle.Web.Workers;

public class SimulationWorker(IServiceScopeFactory scopes, ILogger<SimulationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stop))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<SimulationService>().NextSecond();
            }
            catch (Exception error)
            {
                logger.LogWarning(error, "This second was skipped.");
            }
        }
    }
}
