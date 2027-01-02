# Phi Accrual Failure Detector

Fixed timeouts force a bad trade-off: too short and healthy nodes are declared dead during a hiccup, too long and real failures are detected slowly. The phi accrual failure detector, used in systems such as Cassandra and Akka, instead outputs a suspicion level, phi, based on the history of heartbeat arrival times. The application chooses the phi threshold that matches its tolerance.

## How It Works

- Each node records the intervals between heartbeats from a peer.
- From that history it estimates the mean and standard deviation of arrival intervals.
- When a heartbeat is late by time `t`, it computes the probability that a heartbeat would arrive later than `t` under that distribution.
- Phi is `-log10` of that probability, so phi grows as the silence becomes more unusual.
- A phi of 1 means roughly a 10% chance this delay happens by accident; phi 2 means about 1%; phi 3 about 0.1%.
- The detector adapts automatically: on a jittery network the standard deviation is large, so the same delay yields a lower phi.
- Operators pick a threshold, commonly around 8 in Cassandra, balancing false positives against detection speed.

## Worked Example

Heartbeats arrive every 1,000 ms on average, with standard deviation 200 ms. Using a normal distribution approximation:

- At `t = 1,000` ms (z = 0.0): probability of a later arrival is 0.500000, so phi is 0.30. Nothing suspicious.
- At `t = 1,400` ms (z = 2.0): probability is 0.022750, so phi is 1.64.
- At `t = 1,600` ms (z = 3.0): probability is 0.001350, so phi is 2.87.
- At `t = 1,800` ms (z = 4.0): probability is 0.000032, so phi is 4.50.
- At `t = 2,000` ms (z = 5.0): phi reaches 6.54.

With a threshold of phi = 3, the node is suspected after roughly 1,600 ms of silence, a decision derived from observed behaviour rather than a guessed constant.

## Code Sketch

```csharp
public static double Phi(double elapsedMs, double meanMs, double stdDevMs)
{
    double z = (elapsedMs - meanMs) / stdDevMs;
    double pLater = 1.0 - NormalCdf(z);       // P(interval > elapsed)
    return -Math.Log10(Math.Max(pLater, 1e-12));
}

private static double NormalCdf(double z) =>
    0.5 * (1.0 + Erf(z / Math.Sqrt(2.0)));

// Phi(1600, 1000, 200) is about 2.87; Phi(2000, 1000, 200) is about 6.54.
```

- The normal model is an approximation; real heartbeat distributions have heavier tails.
- A minimum standard deviation is usually enforced so a very regular peer does not trigger instant suspicion.
- Phi says "unusual silence", not "dead": a paused process looks identical to a crashed one.

## Key Takeaways

- Phi accrual replaces a binary alive/dead timeout with a graded suspicion level.
- It adapts to each peer's actual heartbeat pattern, reducing false positives on jittery networks.
- The threshold is a policy choice: higher phi means fewer false alarms but slower detection.
