# Hashing Passwords with PBKDF2 in .NET

Passwords must never be stored reversibly, and a single fast hash (SHA-256)
is far too cheap for an attacker with a GPU. PBKDF2 slows guessing down by
running HMAC many times over the password plus a unique random salt. .NET
exposes it through `Rfc2898DeriveBytes` in `System.Security.Cryptography`.

## The Modern Static API

Older code used the `Rfc2898DeriveBytes` constructor; since .NET Core 3.0 /
.NET Standard 2.1 there is a one-shot static method. The static form is
what new code should use:

```csharp
using System.Security.Cryptography;

const int Iterations = 600_000;          // OWASP guidance for HMAC-SHA256
byte[] salt = RandomNumberGenerator.GetBytes(16);   // >= 16 bytes, unique
byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
    password: "correct horse battery staple",
    salt: salt,
    iterations: Iterations,
    hashAlgorithm: HashAlgorithmName.SHA256,
    outputLength: 32);                   // 256-bit derived key
```

## What to Store

Store everything verification needs, none of it secret: the salt, the
iteration count, the algorithm, and the hash — typically base64-encoded in
one string so parameters can be upgraded later:

```csharp
string stored = $"pbkdf2-sha256${Iterations}$" +
                $"{Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
```

Keeping the iteration count per record lets you raise it over time and
rehash transparently on the next successful login.

## Verifying

```csharp
static bool Verify(string password, byte[] salt, int iterations, byte[] expected)
{
    byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
        password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
    return CryptographicOperations.FixedTimeEquals(actual, expected);
}
```

`FixedTimeEquals` compares in constant time, so an attacker cannot learn
how many leading bytes matched from response timing. Never use `==` or
`SequenceEqual` on hashes.

## Worked Example (Verified)

With password `correct horse battery staple`, salt bytes `00 01 02 ... 0F`
(base64 `AAECAwQFBgcICQoLDA0ODw==`), 600,000 iterations of HMAC-SHA256, and
a 32-byte output, PBKDF2 produces (computed independently with Python's
`hashlib.pbkdf2_hmac`):

```text
ef177144eec9420cbc1093d2a8b344a92bc506d0d4ec9c028dd19f8324d8c1e6
```

In production the salt must be random per user — the fixed salt here exists
only so the example is reproducible.

## Choosing Parameters

- OWASP currently recommends **600,000 iterations** for PBKDF2-HMAC-SHA256
  (1,300,000 for SHA-1, 210,000 for SHA-512). Tune so one verification takes
  roughly 250–500 ms on your hardware, and revisit yearly.
- Salt: at least 16 random bytes from `RandomNumberGenerator`, never reused
  across users, never derived from the username.
- Output: 32 bytes is plenty.

## Pitfalls

- **Rolling your own when a framework exists.** ASP.NET Core Identity's
  `PasswordHasher<TUser>` already wraps PBKDF2 with versioned formats and
  upgrade logic — prefer it. Where available, memory-hard Argon2id or
  bcrypt resist GPU attacks better than PBKDF2.
- **Too few iterations** copied from an old tutorial (1,000 was common in
  2010; it is nothing today).
- **Timing-unsafe comparison** or early-exit string equality on the hash.
- **Encrypting instead of hashing** — if you can recover the password, so
  can whoever steals the key.

## Key Takeaways

- PBKDF2 = password + unique random salt (≥16 bytes) + many HMAC rounds;
  600,000 iterations for SHA-256 per OWASP.
- Store algorithm, iterations, salt, and hash together; verify with
  `CryptographicOperations.FixedTimeEquals`.
- Prefer Identity's `PasswordHasher` or Argon2id/bcrypt when available;
  hand-rolled PBKDF2 is the fallback, done exactly as above.
