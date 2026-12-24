# Hamming Codes

Hamming codes are error-correcting codes that add a few parity bits to a data
word so the receiver can detect and fix a single flipped bit. The classic
Hamming(7,4) code stores 4 data bits in a 7-bit codeword with 3 parity bits,
achieving minimum Hamming distance 3 between valid codewords, which is
exactly what single-error correction requires. Richard Hamming invented the
scheme in 1950 after tiring of his programs crashing on relay-computer bit
errors over weekends when no operator was present to restart them.

## How It Works

Number the codeword positions 1 to 7. Positions that are powers of two
(1, 2, 4) hold parity bits; the rest (3, 5, 6, 7) hold data. Parity bit 1
covers positions whose index has bit 0 set (1, 3, 5, 7), parity bit 2 covers
bit 1 (2, 3, 6, 7), and parity bit 4 covers bit 2 (4, 5, 6, 7). Each parity
bit is chosen for even parity over its group. On receipt, recomputing the
three parity checks gives a 3-bit syndrome; because every position belongs to
a unique combination of checks, the syndrome read as a binary number is
exactly the index of the flipped bit, or zero if nothing flipped.

## Worked Example

Encode data bits 1 0 1 1 into positions 3, 5, 6, 7:

- p1 covers 3, 5, 7 = 1, 0, 1, so p1 = 0 for even parity.
- p2 covers 3, 6, 7 = 1, 1, 1, so p2 = 1.
- p4 covers 5, 6, 7 = 0, 1, 1, so p4 = 0.

Codeword (positions 1-7): 0 1 1 0 0 1 1. Now suppose position 5 flips in
transit, giving 0 1 1 0 1 1 1. The receiver checks: group 1 (1,3,5,7 =
0,1,1,1) has odd parity, fail; group 2 (2,3,6,7 = 1,1,1,1) even, pass;
group 4 (4,5,6,7 = 0,1,1,1) odd, fail. Syndrome bits (s4 s2 s1) = 101 = 5,
pointing straight at position 5. Flipping it back restores 0 1 1 0 0 1 1 and
the data 1 0 1 1.

```csharp
static int Encode74(int data) // data: 4 bits d3 d2 d1 d0 -> 7-bit codeword
{
    int[] c = new int[8]; // 1-indexed positions
    c[3] = (data >> 3) & 1; c[5] = (data >> 2) & 1;
    c[6] = (data >> 1) & 1; c[7] = data & 1;
    c[1] = c[3] ^ c[5] ^ c[7];
    c[2] = c[3] ^ c[6] ^ c[7];
    c[4] = c[5] ^ c[6] ^ c[7];
    int word = 0;
    for (int i = 1; i <= 7; i++) word = (word << 1) | c[i];
    return word; // Encode74(0b1011) == 0b0110011
}

static int Correct74(int received) // returns corrected 7-bit codeword
{
    int[] c = new int[8];
    for (int i = 7; i >= 1; i--) { c[i] = received & 1; received >>= 1; }
    int s1 = c[1] ^ c[3] ^ c[5] ^ c[7];
    int s2 = c[2] ^ c[3] ^ c[6] ^ c[7];
    int s4 = c[4] ^ c[5] ^ c[6] ^ c[7];
    int errorPos = s1 + 2 * s2 + 4 * s4;
    if (errorPos != 0) c[errorPos] ^= 1;
    int word = 0;
    for (int i = 1; i <= 7; i++) word = (word << 1) | c[i];
    return word;
}
```

## Complexity and Pitfalls

Encoding and decoding are O(n) with tiny constants, and the general
Hamming(2^r - 1, 2^r - 1 - r) family needs only r parity bits for a block of
2^r - 1 bits, so overhead shrinks as blocks grow. The catch: two flipped bits
produce a syndrome pointing at a third, innocent position, so the decoder
"corrects" wrongly and silently corrupts data. Adding one overall parity bit
(SECDED, as used in ECC memory) extends distance to 4, allowing single-error
correction plus double-error detection. For burst errors or noisy channels,
stronger codes such as Reed-Solomon or LDPC are needed.

## Key Takeaways

- Hamming(7,4): 4 data bits + 3 parity bits at positions 1, 2, 4, minimum
  distance 3, correcting any single-bit error.
- The syndrome, read as a binary number, is the index of the flipped bit;
  data 1011 encoded to 0110011 and a flip at position 5 gave syndrome 101.
- Two errors are miscorrected, so real systems add an overall parity bit
  (SECDED) or use stronger codes.
