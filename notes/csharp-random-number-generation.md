# Random Number Generation in C#

Three different APIs generate random numbers in .NET, and picking the
wrong one is a real bug: a game that replays the same shuffle, a token
that an attacker can predict, or a parallel loop that throws. The rule is
simple — **non-cryptographic randomness** for simulations and games,
**cryptographic randomness** for anything security-related — but the details
of seeding and thread safety are where people get caught.

## Random: The Everyday Generator

`Random` produces pseudo-random numbers from a seed. Same seed, same
sequence — which is a feature for reproducible tests and a bug everywhere
else.

```csharp
var rng = new Random();

// Uniform integers: [0, 100), [5, 10), and a double in [0, 1)
int a = rng.Next(100);
int b = rng.Next(5, 10);
double d = rng.NextDouble();

// Shuffle (Fisher–Yates) — the correct way, no LINQ OrderBy(Guid) hack
int[] deck = Enumerable.Range(1, 52).ToArray();
for (int i = deck.Length - 1; i > 0; i--)
{
    int j = rng.Next(i + 1);
    (deck[i], deck[j]) = (deck[j], deck[i]);
}
```

Two traps with `new Random()`:

1. **The default seed is time-based.** Creating many `Random` instances in
   a tight loop used to give them all the *same* seed (same millisecond
   tick), producing identical sequences. Modern .NET seeds from a
   thread-static random source, so this is much rarer now — but creating
   one instance and reusing it is still the correct pattern.
2. **`Random` is not thread-safe.** Sharing one instance across threads can
   corrupt its internal state and return long runs of zeros. In .NET 6+,
   use `Random.Shared` instead.

## Random.Shared: The Thread-Safe Default

`Random.Shared` is a single thread-safe instance, safe to use from any
thread, and the right default for almost all non-crypto randomness.

```csharp
// Safe from any thread, no instance to manage
int roll = Random.Shared.Next(1, 7);          // a die: 1..6
int index = Random.Shared.Next(items.Count);  // pick a random element
```

It cannot be seeded, so it is useless for reproducible simulations. For
those, create one `Random` per thread (or per task) with a distinct seed,
and keep it local to that thread.

```csharp
// Reproducible per-thread generator: seed derived from a base seed
var threadRng = new ThreadLocal<Random>(() =>
    new Random(Interlocked.Increment(ref seedCounter) + baseSeed));
```

## Seeding: Reproducibility on Purpose

A fixed seed makes a sequence deterministic. That is exactly what you want
for a unit test that asserts on a shuffle, a procedural level generator you
need to debug, or a simulation whose results must be repeatable.

```csharp
var seeded = new Random(42);
int first  = seeded.Next(1000);  // always the same value for seed 42
int second = seeded.Next(1000);  // always the same second value

var seededAgain = new Random(42);
Console.WriteLine(seededAgain.Next(1000) == first); // True
```

Never seed from something an attacker can guess — `DateTime.Now.Ticks`,
a process id, or a small counter — when the output feeds security
decisions. And never seed two generators with the same value and expect
independent streams: two `Random(42)` instances produce identical
sequences, which breaks "random" assignment in A/B tests and lotteries.

## RandomNumberGenerator: When It Must Be Unpredictable

`System.Security.Cryptography.RandomNumberGenerator` draws from the OS
entropy source. It is slower than `Random`, but its output cannot be
predicted from earlier output — the property that matters for tokens,
passwords, salts, and keys.

```csharp
using System.Security.Cryptography;

// A random 32-byte token, Base64 for transport
byte[] tokenBytes = RandomNumberGenerator.GetBytes(32);
string token = Convert.ToBase64String(tokenBytes); // 44 chars, ends with "="

// Uniform integer in [0, 100) — no modulo bias, unlike % 100
int secureRoll = RandomNumberGenerator.GetInt32(100);

// Fill an existing buffer (avoids an allocation)
byte[] salt = new byte[16];
RandomNumberGenerator.Fill(salt);
```

The static methods (`GetBytes`, `GetInt32`, `Fill`) are the modern API —
do not create `RandomNumberGenerator.Create()` instances unless you need
the disposable pattern for some reason. And never use `Random` (or
`Guid.NewGuid()` — it is unique, not random) for security tokens: a
`Random`-based token can be brute-forced once the seed is guessed, because
the whole sequence is determined by it.

## Crypto vs Non-Crypto: The Decision Table

| Need | Use | Why |
|---|---|---|
| Dice, shuffles, sampling, simulations | `Random` / `Random.Shared` | Fast, good enough distribution |
| Reproducible test/simulation | `new Random(fixedSeed)` | Deterministic sequence |
| Passwords, tokens, salts, keys, OTPs | `RandomNumberGenerator` | Unpredictable output |
| Unique ids | `Guid.NewGuid()` | Uniqueness, not randomness |
| Random choice from a list | `Random.Shared.Next(list.Count)` | Simple and uniform |

One more subtlety: `Random.Next(min, max)` is uniform over its range, but
`rng.Next() % n` is **not** perfectly uniform when `n` does not divide the
generator's range evenly (modulo bias). For small `n` the bias is
negligible; for security-sensitive ranges use `GetInt32`, which is
bias-free by construction.

## Worked Example: How Uniform Is a Die?

Roll a fair six-sided die 6,000 times with `Random.Shared.Next(1, 7)`.
Each face has probability 1/6, so the *expected* count per face is
6,000 / 6 = **1,000**. Real runs land near that: a typical result is
something like 980, 1,015, 1,002, 990, 1,008, 1,005 — each within a few
percent of 1,000. The standard deviation for one face is
√(6,000 · 1/6 · 5/6) = √833.3 ≈ 28.9, so counts routinely sit within
±60 of 1,000 and a count outside 900–1,100 would be suspicious. If your
own test shows one face at 1,400, the generator (or your code) is biased —
with a correct `Next(1, 7)` call it essentially never happens by chance.

## Key Takeaways

- `Random` is fast pseudo-randomness; `Random.Shared` is the thread-safe
  instance to reach for by default in .NET 6+.
- A fixed seed makes the sequence reproducible — great for tests,
  useless (and dangerous) for security.
- Never share one `Random` instance across threads; it is not
  thread-safe and can degrade to returning zeros.
- Anything security-related (tokens, salts, keys, OTPs) must use
  `RandomNumberGenerator`; `Random` output is predictable from its seed.
- `RandomNumberGenerator.GetInt32` is bias-free; `Random.Next() % n`
  has a small modulo bias.
- `Guid.NewGuid()` guarantees uniqueness, not randomness — do not use it
  as a security token.
