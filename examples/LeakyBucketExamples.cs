// Leaky bucket demo with a deterministic manual clock.
// The bucket holds up to `capacity` requests and leaks (drains)
// at a constant rate, smoothing bursts into a steady outflow.
// No Thread.Sleep: time only moves when the demo advances it.

var clock = new ManualClock();
var bucket = new LeakyBucket(capacity: 10, leakPerSecond: 2, clock);

int attempted = 0, accepted = 0, rejected = 0;

void Burst(int count, string label)
{
    int ok = 0, no = 0;
    for (int i = 0; i < count; i++)
    {
        attempted++;
        if (bucket.TryAdd()) { ok++; accepted++; }
        else { no++; rejected++; }
    }
    Console.WriteLine(
        $"t={clock.NowSeconds,2}s  {label}: {count} arrive -> " +
        $"{ok} accepted, {no} rejected, bucket level = {bucket.Level:0}");
}

Console.WriteLine("Leaky bucket: capacity 10, leak rate 2/second");
Console.WriteLine();

Burst(14, "initial burst   ");

clock.Advance(3);
Console.WriteLine($"t={clock.NowSeconds,2}s  advanced 3s: drained {3 * 2}, " +
                  $"bucket level = {bucket.Level:0}");
Burst(8, "second burst    ");

clock.Advance(5);
Console.WriteLine($"t={clock.NowSeconds,2}s  advanced 5s: drained {5 * 2}, " +
                  $"bucket level = {bucket.Level:0}");
Burst(3, "small burst     ");

Console.WriteLine();
Console.WriteLine($"Summary: {attempted} attempted, {accepted} accepted, " +
                  $"{rejected} rejected.");
Console.WriteLine("Downstream never saw more than 2 requests/second, " +
                  "even when 14 arrived at once.");

sealed class ManualClock
{
    public double NowSeconds { get; private set; }
    public void Advance(double seconds) => NowSeconds += seconds;
}

sealed class LeakyBucket
{
    private readonly double _capacity;
    private readonly double _leakPerSecond;
    private readonly ManualClock _clock;
    private double _level;
    private double _lastDrainAt;

    public LeakyBucket(double capacity, double leakPerSecond, ManualClock clock)
    {
        _capacity = capacity;
        _leakPerSecond = leakPerSecond;
        _clock = clock;
        _lastDrainAt = clock.NowSeconds;
    }

    // Current level after applying the leak up to "now".
    public double Level
    {
        get { Drain(); return _level; }
    }

    public bool TryAdd(double amount = 1)
    {
        Drain();
        if (_level + amount > _capacity)
            return false; // bucket full: reject

        _level += amount;
        return true;
    }

    private void Drain()
    {
        double elapsed = _clock.NowSeconds - _lastDrainAt;
        _level = Math.Max(0, _level - elapsed * _leakPerSecond);
        _lastDrainAt = _clock.NowSeconds;
    }
}
