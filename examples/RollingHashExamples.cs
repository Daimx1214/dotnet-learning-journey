// RollingHashExamples.cs — polynomial rolling hash and Rabin-Karp substring search.
//
// The hash treats a string as digits in base 31 (a = 1, ..., z = 26),
// evaluated modulo 1,000,000,007 with Horner's rule. Prefix hashes give the
// hash of any substring in O(1), and Rabin-Karp rolls a window across the
// text comparing hashes, verifying characters only on a hash match.
//
// Expected output (verified by hand and recomputed in Python):
//   H("cad") = 2918, match in "abracadabra" at index 4
//   H("ana") = 1396, matches in "banana" at indices 1 and 3
//   H("abracadabra") = 771241519

const long Mod = 1_000_000_007;
const long Base = 31;

static long CharValue(char c) => c - 'a' + 1; // a = 1, ..., z = 26

static long Hash(string s)
{
    long h = 0;
    foreach (char c in s)
        h = (h * Base + CharValue(c)) % Mod;
    return h;
}

// Prefix hashes: prefix[i] = hash of s[0..i-1]; prefix[0] = 0.
static long[] PrefixHashes(string s)
{
    var prefix = new long[s.Length + 1];
    for (int i = 0; i < s.Length; i++)
        prefix[i + 1] = (prefix[i] * Base + CharValue(s[i])) % Mod;
    return prefix;
}

static long[] Powers(int n)
{
    var pow = new long[n + 1];
    pow[0] = 1;
    for (int i = 1; i <= n; i++)
        pow[i] = pow[i - 1] * Base % Mod;
    return pow;
}

// Hash of s[l..r-1] in O(1). C# % keeps the sign of the dividend, so fix negatives.
static long SubstringHash(long[] prefix, long[] pow, int l, int r)
{
    long h = (prefix[r] - prefix[l] * pow[r - l]) % Mod;
    return h < 0 ? h + Mod : h;
}

// Rabin-Karp: all start indices where 'pattern' occurs in 'text'.
static List<int> RabinKarp(string text, string pattern)
{
    var matches = new List<int>();
    int m = pattern.Length, n = text.Length;
    if (m == 0 || m > n) return matches;

    long patternHash = Hash(pattern);
    var prefix = PrefixHashes(text);
    var pow = Powers(n);

    for (int i = 0; i <= n - m; i++)
    {
        // Hash match is only a candidate: verify the characters.
        if (SubstringHash(prefix, pow, i, i + m) == patternHash
            && text.AsSpan(i, m).SequenceEqual(pattern))
        {
            matches.Add(i);
        }
    }
    return matches;
}

// --- Worked example 1: "cad" in "abracadabra" ---
string text1 = "abracadabra";
string pattern1 = "cad";
Console.WriteLine($"H(\"{pattern1}\") = {Hash(pattern1)}");
Console.WriteLine($"H(\"{text1}\") = {Hash(text1)}");
Console.Write("Window hashes: ");
for (int i = 0; i <= text1.Length - pattern1.Length; i++)
    Console.Write($"{text1[i..(i + pattern1.Length)]}={SubstringHash(PrefixHashes(text1), Powers(text1.Length), i, i + pattern1.Length)} ");
Console.WriteLine();
Console.WriteLine($"Matches of \"{pattern1}\" in \"{text1}\": {string.Join(", ", RabinKarp(text1, pattern1))}");

// --- Worked example 2: "ana" in "banana" ---
string text2 = "banana";
string pattern2 = "ana";
Console.WriteLine($"H(\"{pattern2}\") = {Hash(pattern2)}");
Console.WriteLine($"Matches of \"{pattern2}\" in \"{text2}\": {string.Join(", ", RabinKarp(text2, pattern2))}");

// --- The rolling step, shown directly ---
// From window "aca" (hash 1055) to "cad": drop 'a' (value 1, weight 31^2 = 961),
// shift by the base, add 'd' (value 4).
long rolled = ((1055 - 1 * 31 * 31) * Base + 4) % Mod;
Console.WriteLine($"Roll \"aca\" -> \"cad\": {rolled} (direct hash of \"cad\" is {Hash("cad")})");
