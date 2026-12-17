// Token bucket rate limiter with a manual (fake) clock.
//
// A token bucket allows short bursts up to its capacity, then limits
// the sustained rate to the refill rate. Here: capacity 5 tokens,
// refilling 1 token per second. The clock is advanced by hand, so
// the output is fully deterministic (no real waiting, no randomness).

using System;

// A clock the program controls explicitly, instead of DateTime.UtcNow.
sealed class ManualClock
{
    public double NowSeconds { get; private set; }

    public void Advance(double seconds) => NowSeconds += seconds;
}

sealed class TokenBucket
{
    private readonly int _capacity;
    private readonly double _refillPerSecond;
    private readonly ManualClock _clock;

    private double _tokens;          // fractional tokens accumulate
    private double _lastRefillTime;  // clock time of the last refill

    public TokenBucket(int capacity, double refillPerSecond, ManualClock clock)
    {
        _capacity = capacity;
        _refillPerSecond = refillPerSecond;
        _clock = clock;
        _tokens = capacity;              // start full, so a burst is allowed
        _lastRefillTime = clock.NowSeconds;
    }

    // Add tokens earned since the last check, capped at capacity.
    private void Refill()
    {
        double elapsed = _clock.NowSeconds - _lastRefillTime;
        _tokens = Math.Min(_capacity, _tokens + elapsed * _refillPerSecond);
        _lastRefillTime = _clock.NowSeconds;
    }

    // Returns true (and spends one token) if a request may proceed.
    public bool TryAcquire()
    {
        Refill();
        if (_tokens >= 1.0)
        {
            _tokens -= 1.0;
            return true;
        }
        return false;
    }

    public double AvailableTokens
    {
        get { Refill(); return _tokens; }
    }
}

class Program
{
    static void Main()
    {
        var clock = new ManualClock();
        var bucket = new TokenBucket(capacity: 5, refillPerSecond: 1.0, clock);

        int allowed = 0, rejected = 0;

        void Request(string label)
        {
            bool ok = bucket.TryAcquire();
            if (ok) allowed++; else rejected++;
            Console.WriteLine(
                $"{label}: {(ok ? "allowed" : "rejected")} " +
                $"(tokens left: {bucket.AvailableTokens:0})");
        }

        Console.WriteLine("Burst of 7 requests at t=0s (capacity 5):");
        for (int i = 1; i <= 7; i++)
            Request($"  Request {i}");

        Console.WriteLine("Advancing clock by 3 seconds (refills 3 tokens)...");
        clock.Advance(3);

        Console.WriteLine("4 more requests at t=3s:");
        for (int i = 8; i <= 11; i++)
            Request($"  Request {i}");

        Console.WriteLine(
            $"Summary: {allowed} allowed, {rejected} rejected " +
            $"out of {allowed + rejected} requests.");
    }
}
