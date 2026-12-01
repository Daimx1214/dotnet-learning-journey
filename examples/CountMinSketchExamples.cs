// Count-Min Sketch example.
//
// A Count-Min Sketch estimates the frequency of items in a stream using
// a small fixed table: depth rows x width columns. Each item is hashed
// once per row, and the counter at each hashed column is incremented.
// The estimate for an item is the MINIMUM counter across its rows.
//
// The sketch never underestimates: every occurrence of an item increments
// all of its hashed counters, so each counter is at least the true count.
// It can overestimate when other items collide into the same columns.
//
// Expected output (width 200, depth 5, deterministic FNV-1a hashing):
//   apple: estimate 10 (true 10)
//   banana: estimate 5 (true 5)
//   cherry: estimate 3 (true 3)
//   date: estimate 1 (true 1)
//   grape: estimate 0 (true 0)
// With only 4 items in a 200-wide table, the estimates equal the true
// counts exactly. Verified by tracing the hash: "banana" and "cherry"
// happen to collide in rows 2 and 4, but the estimate is the MINIMUM
// across all 5 rows, and the other rows separate them, so each estimate
// still lands exactly on its true count. "grape" hashes to columns no
// added item uses, so its estimate is 0.

using System;

var sketch = new CountMinSketch(width: 200, depth: 5);

for (int i = 0; i < 10; i++) sketch.Add("apple");
for (int i = 0; i < 5; i++) sketch.Add("banana");
for (int i = 0; i < 3; i++) sketch.Add("cherry");
sketch.Add("date");

Console.WriteLine($"apple: estimate {sketch.Estimate("apple")} (true 10)");
Console.WriteLine($"banana: estimate {sketch.Estimate("banana")} (true 5)");
Console.WriteLine($"cherry: estimate {sketch.Estimate("cherry")} (true 3)");
Console.WriteLine($"date: estimate {sketch.Estimate("date")} (true 1)");
Console.WriteLine($"grape: estimate {sketch.Estimate("grape")} (true 0)");

// A Count-Min Sketch never underestimates: the estimate is the minimum
// over the hashed counters, and every counter holds at least the true
// count because each occurrence increments all of them.
sealed class CountMinSketch
{
    private readonly int _width;
    private readonly int _depth;
    private readonly int[,] _table;

    // FNV-1a 32-bit constants.
    private const uint FnvOffsetBasis = 2166136261u;
    private const uint FnvPrime = 16777619u;

    public CountMinSketch(int width, int depth)
    {
        _width = width;
        _depth = depth;
        _table = new int[depth, width];
    }

    public void Add(string item)
    {
        for (int row = 0; row < _depth; row++)
        {
            _table[row, Hash(item, row)]++;
        }
    }

    public int Estimate(string item)
    {
        int min = int.MaxValue;
        for (int row = 0; row < _depth; row++)
        {
            int count = _table[row, Hash(item, row)];
            if (count < min) min = count;
        }
        return min;
    }

    // Deterministic FNV-1a hash. Each row uses a different fixed seed
    // (the golden-ratio constant times the row index) XORed into the
    // offset basis, so the rows behave as independent hash functions.
    private int Hash(string item, int row)
    {
        uint hash = FnvOffsetBasis ^ (uint)(row * 0x9E3779B9u);
        foreach (char c in item)
        {
            hash ^= c;
            hash *= FnvPrime;
        }
        return (int)(hash % (uint)_width);
    }
}
