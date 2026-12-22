// RunLengthEncodingExamples.cs
// Run-length encoding (RLE): replace each maximal run of the same value
// with a (value, count) pair. Single file, no external packages.
//
// String form: a list of (char, count) pairs, e.g. "AAAABBB" -> A4 B3.
// Byte form: a flat byte array of (count, value) pairs, where count is
// one byte (1-255); longer runs are split into several pairs, so a run
// of 300 identical bytes becomes (255, v) followed by (45, v).
// RLE only shrinks data with long runs; alternating data grows instead.

using System;
using System.Collections.Generic;
using System.Text;

static List<(char Value, int Count)> EncodeString(string text)
{
    var runs = new List<(char Value, int Count)>();
    foreach (char c in text)
    {
        if (runs.Count > 0 && runs[^1].Value == c)
            runs[^1] = (c, runs[^1].Count + 1);
        else
            runs.Add((c, 1));
    }
    return runs;
}

static string DecodeString(List<(char Value, int Count)> runs)
{
    var sb = new StringBuilder();
    foreach (var (value, count) in runs)
        sb.Append(value, count);
    return sb.ToString();
}

static byte[] EncodeBytes(byte[] data)
{
    var encoded = new List<byte>();
    int i = 0;
    while (i < data.Length)
    {
        byte value = data[i];
        int run = 1;
        while (i + run < data.Length && data[i + run] == value && run < 255)
            run++;
        encoded.Add((byte)run); // count first, then the repeated value
        encoded.Add(value);
        i += run;
    }
    return encoded.ToArray();
}

static byte[] DecodeBytes(byte[] encoded)
{
    if (encoded.Length % 2 != 0)
        throw new FormatException("Encoded data must be (count, value) pairs.");
    var decoded = new List<byte>();
    for (int i = 0; i < encoded.Length; i += 2)
        for (int j = 0; j < encoded[i]; j++)
            decoded.Add(encoded[i + 1]);
    return decoded.ToArray();
}

static string FormatRuns(List<(char Value, int Count)> runs) =>
    string.Join(" ", runs.ConvertAll(r => $"{r.Value}{r.Count}"));

static string FormatBytes(byte[] bytes) =>
    "[" + string.Join(" ", Array.ConvertAll(bytes, b => b.ToString())) + "]";

Console.WriteLine("String run-length encoding:");
foreach (string s in new[] { "AAAABBBCCDAA", "WWWWWWWWWWWWBWWWWWWWWWWWWBBB", "ABCDEF" })
{
    var runs = EncodeString(s);
    string back = DecodeString(runs);
    Console.WriteLine($"  \"{s}\" ({s.Length} chars) -> {FormatRuns(runs)} ({runs.Count} runs) -> \"{back}\"  {(back == s ? "OK" : "MISMATCH")}");
}

Console.WriteLine("Byte run-length encoding (count, value) pairs:");
byte[] sample = { 0, 0, 0, 255, 255, 7 };
byte[] encodedSample = EncodeBytes(sample);
Console.WriteLine($"  {FormatBytes(sample)} -> {FormatBytes(encodedSample)}");

Console.WriteLine("Long run split at the 255 count limit:");
byte[] longRun = new byte[300];
Array.Fill(longRun, (byte)65);
byte[] encodedLong = EncodeBytes(longRun);
Console.WriteLine($"  300 x 65 -> {FormatBytes(encodedLong)}");

Console.WriteLine("Round-trip checks (encode then decode):");
foreach (byte[] data in new[] { sample, longRun, Array.Empty<byte>(), new byte[] { 1, 2, 3, 4 } })
{
    byte[] back = DecodeBytes(EncodeBytes(data));
    bool ok = back.Length == data.Length;
    for (int i = 0; ok && i < data.Length; i++)
        ok = back[i] == data[i];
    Console.WriteLine($"  {data.Length} bytes -> {EncodeBytes(data).Length} encoded bytes -> {back.Length} bytes  {(ok ? "OK" : "MISMATCH")}");
}
