// Bloom filter with double hashing.
//
// A Bloom filter is a space-efficient probabilistic set: it can answer
// "definitely not present" or "probably present", never the reverse.
// Items are stored as bits set by k hash functions. Membership checks
// re-hash the item and verify that all k bits are set.
//
// Double hashing derives k positions from just two hash values:
//     position(i) = (h1 + i * h2) mod m
// The two hashes here are FNV-1a variants with different offset bases,
// which are deterministic across runs and processes (unlike
// string.GetHashCode, which .NET randomizes per process).

using System;
using System.Collections;
using System.Text;

public sealed class BloomFilter
{
    private readonly BitArray _bits;
    private readonly int _hashCount;

    public BloomFilter(int bitCount, int hashCount)
    {
        if (bitCount <= 0) throw new ArgumentOutOfRangeException(nameof(bitCount));
        if (hashCount <= 0) throw new ArgumentOutOfRangeException(nameof(hashCount));
        _bits = new BitArray(bitCount);
        _hashCount = hashCount;
    }

    public int BitCount => _bits.Length;

    public void Add(string item)
    {
        foreach (int position in Positions(item))
            _bits[position] = true;
    }

    public bool MightContain(string item)
    {
        foreach (int position in Positions(item))
        {
            if (!_bits[position])
                return false; // definitely absent
        }
        return true; // probably present (false positives are possible)
    }

    private int[] Positions(string item)
    {
        uint h1 = Fnv1a(item, 2166136261u); // standard FNV offset basis
        uint h2 = Fnv1a(item, 373587883u);  // different basis for second hash
        if (h2 == 0) h2 = 1; // avoid all positions collapsing to h1

        var positions = new int[_hashCount];
        for (int i = 0; i < _hashCount; i++)
        {
            // long arithmetic avoids overflow before the modulo.
            positions[i] = (int)((h1 + (long)i * h2) % _bits.Length);
        }
        return positions;
    }

    // FNV-1a 32-bit hash over the UTF-8 bytes of the string.
    private static uint Fnv1a(string value, uint offsetBasis)
    {
        const uint prime = 16777619u;
        uint hash = offsetBasis;
        foreach (byte b in Encoding.UTF8.GetBytes(value))
        {
            hash ^= b;
            hash *= prime;
        }
        return hash;
    }
}

public static class Program
{
    public static void Main()
    {
        // 1024 bits and 7 hash functions for a handful of words keeps the
        // false-positive probability vanishingly small.
        var filter = new BloomFilter(bitCount: 1024, hashCount: 7);

        string[] inserted = { "apple", "banana", "cherry", "dotnet", "csharp", "bloom" };
        foreach (string word in inserted)
            filter.Add(word);

        Console.WriteLine("Inserted words (all should print True):");
        foreach (string word in inserted)
            Console.WriteLine($"  MightContain(\"{word}\") = {filter.MightContain(word)}");

        string[] absent = { "grape", "python", "java", "orange", "filter", "hash" };
        Console.WriteLine("Absent words (all should print False):");
        foreach (string word in absent)
            Console.WriteLine($"  MightContain(\"{word}\") = {filter.MightContain(word)}");
    }
}
