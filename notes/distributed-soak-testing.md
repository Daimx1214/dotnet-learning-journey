# Soak (Endurance) Testing

Soak testing runs a system under a sustained, realistic load for a long period — hours to days — to expose slow-burn problems such as memory leaks, connection leaks, and gradual performance degradation. Short load tests miss these because the damage accumulates too slowly to notice.

## How It Works

- Choose a steady load near expected production levels, not peak stress levels.
- Run for long enough that slow accumulation becomes measurable (commonly 8–72 hours).
- Monitor memory, open connections/file descriptors, thread counts, GC behaviour, latency percentiles, and error rate over time.
- Look for trends, not spikes: a steadily rising baseline that never returns after load pauses is the classic leak signature.
- Compare start-of-test and end-of-test resource usage at the same load level.

## Worked Example

- A service leaks `2 MB` of memory per hour under load — invisible in a 30-minute test, where it adds only `1 MB`.
- Over `24` hours the leak grows to `2 x 24 = 48 MB`; over `7` days it reaches `2 x 24 x 7 = 336 MB`, enough to pressure a container with a 512 MB limit.
- Connection leaks bite faster: at `100` requests/second, leaking `1` connection per `1,000` requests loses `100 x 3600 / 1000 = 360` connections per hour.
- With a pool of `500` connections, that pool is exhausted in `500 / 360`, about `1.39` hours — a failure a short test would never see.

## Code Sketch

```csharp
// Minimal soak-test sampler: log resource usage once a minute
// while a load generator drives steady traffic at the service.
using var process = Process.GetCurrentProcess();

for (int minute = 0; minute < 24 * 60; minute++)
{
    process.Refresh();
    Console.WriteLine(
        $"{DateTime.UtcNow:HH:mm} " +
        $"workingSetMB={process.WorkingSet64 / 1024 / 1024} " +
        $"gcMB={GC.GetTotalMemory(false) / 1024 / 1024} " +
        $"threads={process.Threads.Count} " +
        $"handles={process.HandleCount}");

    await Task.Delay(TimeSpan.FromMinutes(1));
}
```

- A soak test on an unrealistic workload (same request, no data growth) can pass while production still leaks.
- Log rotation, disk fill, and certificate/token expiry during the run can create failures unrelated to the code under test.
- Soak tests are expensive in time; run them on a schedule (for example nightly or pre-release), not on every commit.

## Key Takeaways

- Soak testing finds accumulation bugs — leaks and degradation — that short tests cannot.
- Judge by trend over time at constant load, not by a single snapshot.
- Even a tiny per-request leak becomes an outage given enough hours.
