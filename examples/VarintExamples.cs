// VarintExamples.cs
// Unsigned LEB128 varint encoding (as used by Protocol Buffers) plus
// zigzag encoding for signed values. Single file, no external packages.
//
// LEB128: emit 7 bits of the value per byte, least-significant group
// first; set the high bit (0x80) on every byte except the last.
// Zigzag: maps signed to unsigned so small magnitudes stay small:
//   0 -> 0, -1 -> 1, 1 -> 2, -2 -> 3, 2 -> 4, ...

using System;
using System.Collections.Generic;

static byte[] EncodeUVarint(ulong value)
{
    var bytes = new List<byte>();
    do
    {
        byte b = (byte)(value & 0x7F);
        value >>= 7;
        if (value != 0)
            b |= 0x80; // continuation bit: more bytes follow
        bytes.Add(b);
    } while (value != 0);
    return bytes.ToArray();
}

static ulong DecodeUVarint(byte[] bytes)
{
    ulong result = 0;
    int shift = 0;
    foreach (byte b in bytes)
    {
        result |= (ulong)(b & 0x7F) << shift;
        if ((b & 0x80) == 0)
            return result; // high bit clear: last byte
        shift += 7;
    }
    throw new FormatException("Truncated varint: continuation bit set on last byte.");
}

static ulong ZigzagEncode(long value) => (ulong)((value << 1) ^ (value >> 63));

static long ZigzagDecode(ulong value) => (long)(value >> 1) ^ -(long)(value & 1);

static string Hex(byte[] bytes) =>
    "[" + string.Join(" ", Array.ConvertAll(bytes, b => b.ToString("X2"))) + "]";

Console.WriteLine("Unsigned LEB128 encoding:");
foreach (ulong v in new ulong[] { 0, 127, 128, 300, 16384 })
{
    byte[] encoded = EncodeUVarint(v);
    Console.WriteLine($"  {v} -> {Hex(encoded)}");
}

Console.WriteLine("Round-trip checks (encode then decode):");
foreach (ulong v in new ulong[] { 0, 1, 127, 128, 300, 16384, 1_000_000, ulong.MaxValue })
{
    ulong back = DecodeUVarint(EncodeUVarint(v));
    Console.WriteLine($"  {v} -> {Hex(EncodeUVarint(v))} -> {back}  {(back == v ? "OK" : "MISMATCH")}");
}

Console.WriteLine("Zigzag encoding (signed -> unsigned):");
foreach (long v in new long[] { -1, 1, -2, 63, -64 })
{
    ulong encoded = ZigzagEncode(v);
    Console.WriteLine($"  {v} -> {encoded}  (varint {Hex(EncodeUVarint(encoded))}, decode back: {ZigzagDecode(encoded)})");
}
