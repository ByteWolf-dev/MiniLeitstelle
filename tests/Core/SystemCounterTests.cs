using Leitstelle.Core.Services;

namespace Leitstelle.Tests.Core;

public class SystemCounterTests
{
    [Fact]
    public void Ten_threads_count_at_the_same_time_and_nothing_gets_lost()
    {
        var counter = new SystemCounter();

        var threads = new List<Thread>();
        for (var i = 0; i < 10; i++)
        {
            threads.Add(new Thread(() =>
            {
                for (var n = 0; n < 100_000; n++) counter.CountRequest();
            }));
        }

        foreach (var thread in threads) thread.Start();
        foreach (var thread in threads) thread.Join();

        Assert.Equal(1_000_000, counter.GetNumbers().Requests);
    }
}
