using Leitstelle.Core.Dtos;

namespace Leitstelle.Core.Services;

public class SystemCounter
{
    private readonly Lock door = new();
    private int requests;
    private int simulatedSeconds;
    private int failedLogins;

    public void CountRequest()
    {
        lock (door) requests++;
    }

    public void CountSecond()
    {
        lock (door) simulatedSeconds++;
    }

    public void CountFailedLogin()
    {
        lock (door) failedLogins++;
    }

    public SystemNumbers GetNumbers()
    {
        lock (door) return new SystemNumbers(requests, simulatedSeconds, failedLogins);
    }
}
