using Xunit;

namespace CourseRegistration.Tests.Support;

/// <summary>
/// Releases all actions at the same instant with deterministic synchronization (no Task.Delay):
/// every worker signals "ready", then blocks on a ManualResetEventSlim gate that is opened only once
/// all workers are ready. Workers run on dedicated threads so the thread pool cannot starve the gate.
/// </summary>
public static class Simultaneous
{
    public static async Task<IReadOnlyList<T>> Run<T>(IReadOnlyList<Func<T>> actions)
    {
        using var ready = new CountdownEvent(actions.Count);
        using var gate = new ManualResetEventSlim(false);

        var tasks = actions.Select(a => Task.Factory.StartNew(() =>
        {
            ready.Signal();
            Assert.True(gate.Wait(TimeSpan.FromSeconds(30)), "Start gate was never opened.");
            return a();
        }, TaskCreationOptions.LongRunning)).ToList();

        Assert.True(ready.Wait(TimeSpan.FromSeconds(30)), "Workers did not all become ready.");
        gate.Set();
        return await Task.WhenAll(tasks);
    }
}
