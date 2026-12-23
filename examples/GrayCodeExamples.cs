// GrayCodeExamples.cs
// Binary reflected Gray code: an ordering of binary numbers where
// consecutive values differ in exactly one bit. That single-bit step is
// why Gray codes show up in rotary encoders and position sensors: a
// reading caught mid-transition is off by at most one step instead of
// jumping wildly. Single file, no external packages.
//
// Encode:  gray = n ^ (n >> 1)
// Decode:  xor the Gray value with itself shifted right repeatedly,
//          because each original bit is the parity of the Gray bits
//          at and above its position.

using System;
using System.Collections.Generic;

static int ToGray(int n) => n ^ (n >> 1);

static int FromGray(int gray)
{
    int n = gray;
    for (int shift = 1; shift < 32; shift <<= 1)
        n ^= n >> shift;
    return n;
}

static string Bits(int value, int width) =>
    Convert.ToString(value, 2).PadLeft(width, '0');

static int PopCount(int value)
{
    int count = 0;
    while (value != 0)
    {
        count += value & 1;
        value >>= 1;
    }
    return count;
}

// All n-bit Gray codes in order, built by reflection: take the
// (n-1)-bit sequence, prefix 0; then the reversed sequence, prefix 1.
static List<int> GraySequence(int bits)
{
    var sequence = new List<int> { 0, 1 };
    for (int width = 2; width <= bits; width++)
    {
        int highBit = 1 << (width - 1);
        for (int i = sequence.Count - 1; i >= 0; i--)
            sequence.Add(sequence[i] | highBit);
    }
    return sequence;
}

// ---- Demo ---------------------------------------------------------------

Console.WriteLine("Decimal  Binary  Gray");
for (int n = 0; n < 8; n++)
    Console.WriteLine($"{n,7}  {Bits(n, 3)}     {Bits(ToGray(n), 3)}");

// Consecutive Gray codes differ in exactly one bit, including the
// wrap from the last value back to zero (the code is cyclic).
var sequence = GraySequence(4);
bool oneBitSteps = true;
for (int i = 0; i < sequence.Count; i++)
{
    int next = sequence[(i + 1) % sequence.Count];
    if (PopCount(sequence[i] ^ next) != 1)
        oneBitSteps = false;
}
Console.WriteLine($"4-bit sequence: {string.Join(", ", sequence.ConvertAll(v => Bits(v, 4)))}");
Console.WriteLine($"Every step flips exactly one bit (incl. wrap): {oneBitSteps}");

// Round-trip check over a wider range.
bool roundTrip = true;
for (int n = 0; n < 100000; n++)
    if (FromGray(ToGray(n)) != n)
        roundTrip = false;
Console.WriteLine($"FromGray(ToGray(n)) == n for n in [0, 100000): {roundTrip}");
Console.WriteLine($"ToGray(13) = {ToGray(13)} ({Bits(ToGray(13), 4)}), FromGray(10) = {FromGray(10)}");
