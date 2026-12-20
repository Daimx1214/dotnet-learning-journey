// CRC32Examples.cs
// Table-driven CRC-32 (the IEEE variant used by ZIP, PNG, and Ethernet):
// reflected polynomial 0xEDB88320, initial value 0xFFFFFFFF, final XOR
// 0xFFFFFFFF. The standard check value for the ASCII string "123456789"
// is 0xCBF43926, which this demo verifies.

using System.Text;

static uint[] BuildTable()
{
    const uint polynomial = 0xEDB88320u;
    var table = new uint[256];

    for (uint i = 0; i < table.Length; i++)
    {
        uint crc = i;
        for (int bit = 0; bit < 8; bit++)
        {
            // Reflected algorithm: process the low bit first.
            crc = (crc & 1) != 0
                ? (crc >> 1) ^ polynomial
                : crc >> 1;
        }
        table[i] = crc;
    }

    return table;
}

uint[] table = BuildTable();

uint Crc32(ReadOnlySpan<byte> data)
{
    uint crc = 0xFFFFFFFFu; // initial value
    foreach (byte b in data)
    {
        crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
    }
    return crc ^ 0xFFFFFFFFu; // final XOR
}

uint check = Crc32(Encoding.ASCII.GetBytes("123456789"));
Console.WriteLine($"CRC32(\"123456789\") = {check:X8} (expected CBF43926)");

uint empty = Crc32(ReadOnlySpan<byte>.Empty);
Console.WriteLine($"CRC32(\"\") = {empty:X8} (expected 00000000)");

uint hello = Crc32(Encoding.ASCII.GetBytes("hello"));
Console.WriteLine($"CRC32(\"hello\") = {hello:X8}");

// Corruption check: flip one byte and the checksum must change.
byte[] message = Encoding.ASCII.GetBytes("Transfer 100 coins");
uint original = Crc32(message);

message[9] ^= 0x01; // flip a single bit: '1' (0x31) becomes '0' (0x30)
uint corrupted = Crc32(message);

Console.WriteLine($"Original message CRC32  = {original:X8}");
Console.WriteLine($"Corrupted message CRC32 = {corrupted:X8}");
Console.WriteLine(original != corrupted
    ? "Corruption detected: checksums differ."
    : "ERROR: checksums match despite corruption.");
