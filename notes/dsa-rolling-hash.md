# Rolling Hash (DSA)

A rolling hash turns a string into a number in a way that lets the hash of a *sliding window* be updated in O(1) time when the window moves one step. That single property powers Rabin–Karp string matching, finding repeated substrings, and comparing substrings in constant time after O(n) preprocessing. The idea is a polynomial: treat the string as digits in base `b`, evaluated modulo `m`.

## The Polynomial Hash

For a string `s` of length `n`, with character values `v(c)` (for lowercase letters, `a = 1, ..., z = 26`):

```text
H(s) = (v(s[0])·b^(n-1) + v(s[1])·b^(n-2) + ... + v(s[n-1])) mod m
```

Equivalently, it is Horner's rule evaluated left to right: start at 0, and for each character do `h = (h · b + v(c)) mod m`. This form is the one to implement — it never needs powers of `b` up front, and every intermediate value stays below `m · b`, so 64-bit arithmetic is plenty for a modulus near 10⁹.

```csharp
public static class RollingHash
{
    public const long Mod = 1_000_000_007; // A large prime.
    public const long Base = 31;           // Larger than the alphabet (26).

    private static long CharValue(char c) => c - 'a' + 1; // a = 1, ..., z = 26

    // Hash of a whole string, Horner's rule.
    public static long Hash(string s)
    {
        long h = 0;
        foreach (char c in s)
            h = (h * Base + CharValue(c)) % Mod;
        return h;
    }

    // Prefix hashes: prefix[i] = hash of s[0..i-1]. prefix[0] = 0.
    public static long[] PrefixHashes(string s)
    {
        var prefix = new long[s.Length + 1];
        for (int i = 0; i < s.Length; i++)
            prefix[i + 1] = (prefix[i] * Base + CharValue(s[i])) % Mod;
        return prefix;
    }

    // Powers of the base, for extracting substring hashes.
    public static long[] Powers(int n)
    {
        var pow = new long[n + 1];
        pow[0] = 1;
        for (int i = 1; i <= n; i++)
            pow[i] = pow[i - 1] * Base % Mod;
        return pow;
    }

    // Hash of s[l..r-1] in O(1), from the prefix hashes.
    public static long SubstringHash(long[] prefix, long[] pow, int l, int r)
    {
        long h = (prefix[r] - prefix[l] * pow[r - l]) % Mod;
        return h < 0 ? h + Mod : h; // C# % keeps the sign of the dividend.
    }
}
```

## Rolling the Window in O(1)

The hash of the window `s[i+1..i+m]` follows from the hash of `s[i..i+m-1]` without rescanning: subtract the outgoing character's contribution, shift, and add the incoming character.

```text
H_next = ((H − v(s[i]) · b^(m-1)) · b + v(s[i+m])) mod m
```

The prefix-hash version above does the same thing more generally: any substring hash in O(1), which is what you want when many substring comparisons are needed (for example, binary-searching the longest repeated substring, or checking whether two substrings are equal while building a suffix array). Precompute the prefix hashes and the powers once in O(n); every query after that is O(1).

## Worked Example: Hashing "abracadabra"

Take base 31, modulus 1,000,000,007, and `a = 1, ..., z = 26`. Hashing the pattern `"cad"` left to right: start at `c = 3`, then `3 · 31 + 1 = 94` (`a = 1`), then `94 · 31 + 4 = 2918` (`d = 4`). So `H("cad") = 2918`.

Rolling a length-3 window across `"abracadabra"` gives these hashes:

```text
index 0 "abr" = 1041    index 4 "cad" = 2918   <-- match
index 1 "bra" = 2481    index 5 "ada" = 1086
index 2 "rac" = 17332   index 6 "dab" = 3877
index 3 "aca" = 1055    index 7 "abr" = 1041
                        index 8 "bra" = 2481
```

The roll from `"aca"` (1055) to `"cad"` checks out by hand: 31² = 961, so ((1055 − 1 · 961) · 31 + 4) = (94 · 31 + 4) = 2918 — exactly the direct hash of `"cad"`. The whole string hashes to `H("abracadabra") = 771241519`. A second check: in `"banana"`, `H("ana") = 1396`, and the length-3 windows are `"ban" = 1967`, `"ana" = 1396`, `"nan" = 13499`, `"ana" = 1396` — matches at indices 1 and 3, which is correct by inspection. (All of these numbers were recomputed independently with Python before being written here.)

## Choosing the Base and the Modulus

The base must be larger than the alphabet size, so that different strings map to different polynomials before the modulus is applied: 31 is the classic choice for lowercase letters (alphabet 26), and 9113823-style large bases are pointless — what matters is that the base and modulus interact well. The modulus should be a large prime: 1,000,000,007 and 998,244,353 are the standard picks, because a prime modulus spreads the polynomial values evenly and keeps the collision probability near 1/m for random strings. A power-of-two modulus (natural 64-bit overflow, where the modulus is 2⁶⁴ and overflow does the reduction) is faster — no division at all — and is fine for non-adversarial use, but it is weaker against crafted inputs because the low bits of the hash depend only on the last few characters.

## Collisions and Double Hashing

A hash is not a fingerprint: two different strings can share a hash. The probability that two random strings collide under a modulus near 10⁹ is about 1 in 10⁹ per pair — small, but a problem that compares millions of substring pairs (birthday paradox) will see collisions in practice. The defences, in order of strength:

- **Verify on match.** In Rabin–Karp, a hash match is only a candidate — compare the characters before reporting it. This makes collisions harmless (they cost a wasted comparison) rather than wrong.
- **Double hashing.** Keep two independent hashes (different base and modulus, or two different primes) and accept a candidate only when both agree. Two 10⁹-scale moduli make a spurious match about 1 in 10¹⁸ — negligible.
- **64-bit overflow hash.** The modulus is 2⁶⁴, so overflow is the reduction; collisions are 1 in 2⁶⁴ per pair and there is no division. Good enough for most competitive-programming use, but not for adversarial input.

Never use a rolling hash as a security mechanism: polynomial hashes are trivially invertible, and an attacker who knows the base and modulus can construct colliding strings at will.

## Rabin–Karp in One Paragraph

Rabin–Karp is the rolling hash applied to pattern matching: hash the pattern, then roll a window of the same length across the text, comparing hashes at each step and verifying characters only on a hash match. Average time is O(n + m); worst case is O(n · m) if collisions force a verification at every window. It earns its place when one text is searched for many patterns — hash the text's windows once and compare against many pattern hashes — or when the rolling-hash idea is the point, as a stepping stone to substring hashing. For a single pattern, KMP guarantees O(n + m) worst-case with no collision risk, and .NET's `string.IndexOf` is heavily optimized and usually faster.

## The Birthday Paradox, Quantified

A modulus near 10⁹ sounds safe — one collision per billion pairs — but pairs grow quadratically. With n substring hashes, there are n·(n−1)/2 pairs, so the chance of *any* collision reaches 50% at roughly √(2 · m · ln 2) hashes. For m = 1,000,000,007 that is about 37,000 hashes: a text with 37,000 windows of the same length is already a coin flip for a collision somewhere. That is why double hashing matters for problems that compare many substrings (longest repeated substring, suffix-array construction), while a single hash is fine for one Rabin–Karp scan of a modest text, where only n − m + 1 comparisons happen and each is verified by character comparison anyway.

## Where Rolling Hashes Show Up

Beyond Rabin–Karp, the same O(1) substring hash answers "are these two substrings equal?" anywhere: finding the longest repeated substring by binary searching on length, checking palindromes by comparing a substring with its reversed hash, deduplicating chunks in content-addressed storage (the same idea behind `rsync`'s rolling checksum), and building suffix arrays and LCP arrays faster. The pattern is always the same — pay O(n) once for prefix hashes, then answer substring questions in O(1).

## Key Takeaways

- A polynomial rolling hash evaluates a string as digits in base `b` modulo `m`; Horner's rule computes it left to right with no powers needed.
- Prefix hashes plus precomputed powers give the hash of any substring in O(1), and rolling a window one step costs O(1).
- Verified by hand (and recomputed in Python): with base 31 and modulus 1,000,000,007, `H("cad") = 2918`, the roll from `"aca"` (1055) to `"cad"` gives 2918, and `"ana"` occurs in `"banana"` at indices 1 and 3.
- Choose a base larger than the alphabet and a large prime modulus; 31 and 1,000,000,007 are the standard pair for lowercase text.
- Hash collisions produce false candidates, never wrong answers — but only if you verify matching windows character by character.
- Double hashing (two independent moduli) makes spurious matches negligible; a 64-bit overflow hash is the fast alternative for non-adversarial input.
- Prefer KMP or `string.IndexOf` for a single pattern; reach for rolling hashes when comparing many substrings or searching for many patterns.
