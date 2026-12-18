// Circuit breaker state machine with a manual (fake) clock.
//
// A circuit breaker protects a struggling dependency: after a run of
// consecutive failures it "opens" and rejects calls immediately
// (fail-fast) instead of piling on more load. After a break duration
// it goes "half-open" and lets one trial call through: success closes
// the circuit, failure opens it again.
//
// Here: open after 3 consecutive failures, stay open for 30 seconds.
// The clock is advanced by hand, so the output is deterministic.

using System;

// A clock the program controls explicitly, instead of DateTime.UtcNow.
sealed class ManualClock
{
    public double NowSeconds { get; private set; }

    public void Advance(double seconds) => NowSeconds += seconds;
}

enum CircuitState { Closed, Open, HalfOpen }

sealed class CircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly double _breakDurationSeconds;
    private readonly ManualClock _clock;

    private int _consecutiveFailures;
    private double _openedAtSeconds;

    public CircuitState State { get; private set; } = CircuitState.Closed;

    public CircuitBreaker(int failureThreshold, double breakDurationSeconds,
                          ManualClock clock)
    {
        _failureThreshold = failureThreshold;
        _breakDurationSeconds = breakDurationSeconds;
        _clock = clock;
    }

    // Runs the action if the circuit allows it. Returns true when the
    // call was attempted and succeeded, false when it failed OR was
    // rejected without running (see the printed reason).
    public bool Execute(string label, Func<bool> action)
    {
        if (State == CircuitState.Open)
        {
            double waited = _clock.NowSeconds - _openedAtSeconds;
            if (waited >= _breakDurationSeconds)
            {
                State = CircuitState.HalfOpen;
                Console.WriteLine(
                    $"  (break duration over after {waited:0}s: half-open, " +
                    "one trial call allowed)");
            }
            else
            {
                Console.WriteLine(
                    $"{label}: rejected, circuit open " +
                    $"({waited:0}s of {_breakDurationSeconds:0}s break elapsed)");
                return false;
            }
        }

        bool ok = action();
        if (ok)
        {
            _consecutiveFailures = 0;
            State = CircuitState.Closed;
            Console.WriteLine($"{label}: success, circuit closed");
        }
        else
        {
            _consecutiveFailures++;
            if (State == CircuitState.HalfOpen ||
                _consecutiveFailures >= _failureThreshold)
            {
                State = CircuitState.Open;
                _openedAtSeconds = _clock.NowSeconds;
                Console.WriteLine(
                    $"{label}: failure #{_consecutiveFailures}, " +
                    "circuit OPEN (fail-fast from now on)");
            }
            else
            {
                Console.WriteLine(
                    $"{label}: failure #{_consecutiveFailures} " +
                    $"(opens at {_failureThreshold})");
            }
        }
        return ok;
    }
}

class Program
{
    static void Main()
    {
        var clock = new ManualClock();
        var breaker = new CircuitBreaker(
            failureThreshold: 3, breakDurationSeconds: 30, clock);

        Console.WriteLine("Dependency is down, calls keep failing:");
        breaker.Execute("Call 1", () => false);
        breaker.Execute("Call 2", () => false);
        breaker.Execute("Call 3", () => false); // third failure opens it

        Console.WriteLine("While open, calls fail fast without running:");
        breaker.Execute("Call 4", () => true);  // would succeed, still rejected

        Console.WriteLine("Advancing clock by 10 seconds (still in break)...");
        clock.Advance(10);
        breaker.Execute("Call 5", () => true);

        Console.WriteLine("Advancing clock by 25 more seconds (35s total)...");
        clock.Advance(25);

        Console.WriteLine("Half-open trial call, dependency still down:");
        breaker.Execute("Call 6", () => false); // failure re-opens it

        Console.WriteLine("Advancing clock by 30 seconds...");
        clock.Advance(30);

        Console.WriteLine("Half-open trial call, dependency recovered:");
        breaker.Execute("Call 7", () => true);  // success closes it

        Console.WriteLine("Normal traffic resumes:");
        breaker.Execute("Call 8", () => true);

        Console.WriteLine($"Final state: {breaker.State}");
    }
}
