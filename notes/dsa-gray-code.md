# Gray Code

A Gray code is an ordering of all `2^n` binary strings of length `n` such that consecutive strings differ in exactly one bit. It shows up in rotary encoders (where only one sensor changes at a time, avoiding spurious readings), in generating subsets with minimal updates, and in puzzle/state-space problems where each step flips a single element.

## Construction

The reflected construction builds the `n`-bit code from the `(n-1)`-bit code: prefix `0` to the list in order, then prefix `1` to the list in reverse order. The boundary works because the last string of the first half and the first of the second half differ only in the new leading bit. Algebraically, the `i`-th codeword (0-indexed) is simply `g(i) = i XOR (i >> 1)`. The inverse — recovering `i` from `g` — is a prefix XOR of the bits of `g`, computable by repeated xor-shifts.

## Worked Example

For `n = 3`, applying `i XOR (i >> 1)` for `i = 0..7` gives:

`000, 001, 011, 010, 110, 111, 101, 100`

Check the transitions: `000 -> 001` flips bit 0, `001 -> 011` flips bit 1, `011 -> 010` flips bit 0, `010 -> 110` flips bit 2, and so on — always exactly one bit, and the code is cyclic since `100 -> 000` also flips one bit. I verified this sequence by direct computation. As subsets of `{a, b, c}` (bit 2 = a, bit 1 = b, bit 0 = c), the walk is `{}`, `{c}`, `{b,c}`, `{b}`, `{a,b}`, `{a,b,c}`, `{a,c}`, `{a}` — each step adds or removes a single element, which is exactly what you want when maintaining a running sum over subsets incrementally.

## C# Sketch

```csharp
int GrayEncode(int i) => i ^ (i >> 1);

int GrayDecode(int g)
{
    int i = g;
    i ^= i >> 16;
    i ^= i >> 8;
    i ^= i >> 4;
    i ^= i >> 2;
    i ^= i >> 1;
    return i;
}

// Enumerate subsets of an n-element set, updating a running sum
// by adding/removing the single changed element each step.
long SubsetSumsDemo(int[] a)
{
    int n = a.Length;
    long sum = 0;
    int prev = 0;
    for (int i = 1; i < (1 << n); i++)
    {
        int cur = GrayEncode(i);
        int changed = BitOperations.TrailingZeroCount(cur ^ prev);
        if ((cur & (1 << changed)) != 0) sum += a[changed];
        else sum -= a[changed];
        prev = cur;
        // use sum here
    }
    return sum;
}
```

`BitOperations` lives in `System.Numerics`; `TrailingZeroCount` finds the flipped bit in one instruction.

## Complexity and Pitfalls

Generating each codeword is `O(1)`, so enumerating all subsets is `O(2^n)` total with `O(1)` update per subset instead of `O(n)`. Pitfalls: Gray order is not sorted order, so do not assume monotonicity of the numeric values; the encode formula uses the index `i`, and decoding must apply the xor-shifts in decreasing order (or loop `for (int s = 1; s < 32; s <<= 1) i ^= i >> s`); and for `n >= 31` the `1 << n` loop bound overflows `int`, so switch to `long` counters.

## Key Takeaways

- The `i`-th Gray codeword is `i XOR (i >> 1)`; consecutive codewords differ in one bit.
- Decoding is a prefix XOR, done with a cascade of xor-shifts.
- Gray order lets subset enumeration maintain aggregates with `O(1)` updates per subset.
- The code is cyclic: the last and first codewords also differ in one bit.
