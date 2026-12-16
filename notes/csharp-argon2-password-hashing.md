# Argon2 Password Hashing in .NET

Passwords must never be stored reversibly, and a fast hash like SHA-256 is
almost as bad: GPUs can try billions of SHA-256 guesses per second. Password
hashing functions are deliberately slow and, in Argon2's case, deliberately
memory-hungry, so mass cracking becomes expensive in both time and hardware.
Argon2 won the Password Hashing Competition in 2015 and is the first choice
in current OWASP guidance.

## The Three Variants

- **Argon2d** accesses memory in a data-dependent way; fastest against GPUs
  but vulnerable to side-channel timing attacks.
- **Argon2i** accesses memory independently of the data; side-channel safe
  but weaker against GPU cracking.
- **Argon2id** mixes both: data-independent for the first half of the first
  pass, then data-dependent. This is the variant to use for passwords.

## Parameters That Matter

Argon2id is tuned with three knobs: memory cost, time cost (iterations), and
parallelism (lanes/threads). OWASP's baseline recommendation is memory
19 MiB (19,456 KiB), iterations 2, parallelism 1. A stronger common profile
is 64 MiB memory, 3 iterations, parallelism 4. The right values are the
largest your login latency budget allows — hashing should take roughly
250–500 ms on your server, which is invisible to a human but brutal at scale:
an attacker with 1,000 guesses per core-second against SHA-256 drops to
about 2–4 guesses per core-second here, and each guess also needs its own
19–64 MiB of RAM, which GPUs cannot fake cheaply.

## Using Argon2 from C#

.NET has no built-in Argon2 implementation. The standard package is
`Konscious.Security.Cryptography.Argon2` from NuGet:

```csharp
using Konscious.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;

static byte[] HashPassword(string password, byte[] salt)
{
    using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
    {
        Salt = salt,
        DegreeOfParallelism = 4,
        MemorySize = 64 * 1024, // KiB, so 64 MiB
        Iterations = 3
    };
    return argon2.GetBytes(32); // 32-byte derived hash
}

byte[] salt = RandomNumberGenerator.GetBytes(16); // unique per user
byte[] hash = HashPassword(password, salt);
```

Store the salt, parameters, and hash together (the PHC string format
`$argon2id$v=19$m=65536,t=3,p=4$...` encodes all of it) so verification can
recompute with the same settings and future upgrades stay possible.

## Verifying a Login

```csharp
static bool Verify(string password, byte[] salt, byte[] expectedHash)
{
    byte[] actual = HashPassword(password, salt);
    return CryptographicOperations.FixedTimeEquals(actual, expectedHash);
}
```

Fixed-time comparison prevents leaking how many leading bytes matched.

## Argon2 vs PBKDF2 vs bcrypt

- **PBKDF2** is built into .NET (`Rfc2898DeriveBytes`) and FIPS-approved, but
  it is only CPU-hard, not memory-hard, so GPUs crack it far more cheaply.
  OWASP asks for 600,000 iterations of PBKDF2-HMAC-SHA256 if you must use it.
- **bcrypt** is battle-tested and memory-hard-ish (about 4 KiB), but caps
  passwords at 72 bytes and has no tunable memory cost.
- **Argon2id** offers tunable memory, time, and parallelism, which is why it
  is preferred for new systems when a vetted library is available.

If you use ASP.NET Core Identity, its default hasher is PBKDF2; swapping in
Argon2id means implementing a custom `IPasswordHasher<TUser>`.

## Common Pitfalls

- Rolling your own Argon2 or using an unmaintained package; use the
  well-known Konscious implementation and keep it updated.
- Reusing one salt for all users, which re-enables rainbow-table attacks.
- Setting memory/iterations so low that hashing takes under 10 ms.
- Forgetting to store parameters with the hash, making verification and
  future parameter upgrades impossible.
- Truncating the output below 16 bytes; 32 bytes is a good default.

## Key Takeaways

- Use Argon2id for new password storage; it is memory-hard and GPU-resistant.
- .NET has no built-in Argon2 — use `Konscious.Security.Cryptography.Argon2`.
- OWASP baseline: 19 MiB memory, 2 iterations, parallelism 1; tune upward
  to your latency budget (about 250–500 ms per hash).
- Unique 16-byte random salt per password, stored with the parameters.
- PBKDF2 (600k iterations) is the fallback when FIPS compliance is required.
