// Miller-Rabin demo: deterministic primality testing for 32-bit integers.
//
// Write n - 1 = 2^s * d with d odd. For a prime n, the sequence
// a^d, a^(2d), a^(4d), ... (mod n) must hit 1 first or n - 1 at some
// step. A composite n fails this for at least 3/4 of all bases, and
// the bases { 2, 7, 61 } are proven deterministic for every n < 2^32.
//
// Worked values (hand-checked):
//   primes:     2, 3, 5, 7, 11, 13, 97, 2147483647 (2^31 - 1, Mersenne)
//   composites: 0, 1, 91 (7 x 13), 561 (Carmichael, caught by base 2),
//               2047 (23 x 89, strong pseudoprime to base 2),
//               2147483646
//
// Run with: dotnet run   (single file, top-level statements, .NET 8)

var cases = new (ulong n, bool expected)[]
{
    (2, true), (3, true), (5, true), (7, true), (11, true), (13, true),
    (97, true), (2147483647, true), // 2^31 - 1, Mersenne prime
    (0, false), (1, false), (91, false), (561, false), (2047, false),
    (2147483646, false),
};

Console.WriteLine("=== Miller-Rabin primality test (bases 2, 7, 61) ===");
Console.WriteLine();

foreach (var (n, expected) in cases)
{
    bool actual = IsPrime(n);
    string verdict = actual == expected ? "MATCH" : "MISMATCH";
    Console.WriteLine($"{n,12}: prime = {actual,-5} (expected {expected,-5})  -> {verdict}");
}

Console.WriteLine();
Console.WriteLine("Hand-checks: 561 is a Carmichael number (Fermat passes it, Miller-Rabin");
Console.WriteLine("catches it); 2047 is a strong pseudoprime to base 2 but not to base 7/61.");

// --- Miller-Rabin ----------------------------------------------------------

// Deterministic for n < 2^32 with bases { 2, 7, 61 }.
static bool IsPrime(ulong n)
{
    if (n < 2) return false;

    // Cheap trial division by small primes first.
    foreach (ulong p in new ulong[] { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37 })
    {
        if (n % p == 0) return n == p;
    }

    // Factor n - 1 into 2^s * d with d odd.
    ulong d = n - 1;
    int s = 0;
    while ((d & 1) == 0) { d >>= 1; s++; }

    foreach (ulong a in new ulong[] { 2, 7, 61 })
    {
        if (a % n == 0) continue;
        ulong x = ModPow(a, d, n);
        if (x == 1 || x == n - 1) continue;

        bool composite = true;
        for (int r = 1; r < s; r++)
        {
            x = MulMod(x, x, n);
            if (x == n - 1) { composite = false; break; }
        }
        if (composite) return false;
    }
    return true;
}

static ulong ModPow(ulong b, ulong e, ulong m)
{
    ulong result = 1 % m;
    b %= m;
    while (e > 0)
    {
        if ((e & 1) == 1) result = MulMod(result, b, m);
        b = MulMod(b, b, m);
        e >>= 1;
    }
    return result;
}

// Safe while m < 2^32: (m - 1)^2 < 2^64, so the product fits in ulong.
static ulong MulMod(ulong a, ulong b, ulong m) => (a * b) % m;
