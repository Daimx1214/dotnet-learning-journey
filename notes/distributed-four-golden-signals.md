# The Four Golden Signals

The four golden signals, from Google's SRE practice, are the minimum set of metrics to monitor for a user-facing service: latency, traffic, errors, and saturation. Together they describe how fast the service is, how much demand it faces, how often it fails, and how close it is to running out of capacity.

## How It Works

- Latency: time to serve a request, tracked as percentiles (p50, p95, p99) and split between successful and failed requests, since failures are often fast.
- Traffic: demand on the system, such as requests per second or concurrent sessions.
- Errors: the rate of failed requests, explicit (HTTP 5xx), implicit (wrong content), or by policy (too slow to be useful).
- Saturation: how full the service is — CPU, memory, thread pool, connection pool, or queue depth — measured against its limit.
- Alert on symptoms users feel (latency and errors) and use traffic and saturation to explain why.

## Worked Example

- A service receives `1,200` requests/second (traffic).
- `18` of those requests per second return errors, so the error ratio is `18 / 1200 = 1.5%` — well above a 0.1% error budget rate.
- Latency: p50 is `60 ms` but p99 is `900 ms`, so most users are fine while the slowest 1% wait almost a second.
- Saturation: `170` of `200` thread-pool threads are busy, i.e. `170 / 200 = 85%` saturated, leaving little headroom for a traffic spike.
- Reading the signals together: high saturation explains rising tail latency and errors, so the fix is capacity or load shedding, not just retrying.

## Code Sketch

```csharp
public sealed class GoldenSignals
{
    private long _requests;
    private long _errors;

    public void RecordRequest(bool success)
    {
        Interlocked.Increment(ref _requests);
        if (!success)
            Interlocked.Increment(ref _errors);
    }

    public double ErrorRatio =>
        _requests == 0 ? 0 : (double)_errors / _requests;

    public static double Saturation(int inUse, int capacity) =>
        capacity == 0 ? 0 : (double)inUse / capacity;
}

// Example snapshot: 1,200 req/s traffic, 18 errors/s,
// 170 of 200 threads busy.
var signals = new GoldenSignals();
for (int i = 0; i < 1200; i++)
    signals.RecordRequest(success: i >= 18);

Console.WriteLine($"Error ratio: {signals.ErrorRatio:P1}");        // 1.5%
Console.WriteLine($"Saturation: {GoldenSignals.Saturation(170, 200):P0}"); // 85%
```

- Averages hide tail latency; always use percentiles for latency.
- Saturation of one resource (CPU) can look fine while another (connection pool) is exhausted — monitor the resource that saturates first.
- Error ratios need enough traffic to be meaningful; at very low volume, a handful of errors swings the percentage wildly.

## Key Takeaways

- Latency, traffic, errors, and saturation are the core health signals for any service.
- Percentiles, not averages, reveal what the slowest users experience.
- The four signals together point from symptom (errors, latency) to cause (traffic, saturation).
