# MinHash for Estimating Jaccard Similarity

Comparing two large sets exactly — say, the word shingles of two documents — means intersecting them, which is expensive at scale. MinHash compresses each set into a small signature of hash minima, and the signatures alone give a good estimate of how similar the sets are.

## Jaccard Similarity

The Jaccard similarity of sets A and B is:

```text
J(A, B) = |A ∩ B| / |A ∪ B|
```

It ranges from 0 (nothing in common) to 1 (identical sets). It is the standard similarity measure for sets, used in near-duplicate detection, recommendation, and plagiarism checks.

## The MinHash Idea

Take a random hash function h and compute the minimum hash value over each set: minhash(A) = min { h(x) for x in A }. The key fact is:

```text
P(minhash(A) = minhash(B)) = J(A, B)
```

Why? Look at the element of A ∪ B with the smallest hash value. Both minima are equal exactly when that element lies in both sets, i.e. in A ∩ B. Since the hash order is random, the smallest element is equally likely to be any element of the union, so the probability is |A ∩ B| / |A ∪ B|.

One hash gives one yes/no sample, which is far too noisy. So use k independent hash functions, producing a signature of k minima per set. The fraction of positions where the signatures agree estimates J, and the estimate sharpens as k grows (error shrinks roughly like 1/√k; k = 128 or 256 is common).

## Worked Example

Let A = {1, 2, 3, 5} and B = {2, 3, 4, 5}. The intersection is {2, 3, 5} (size 3) and the union is {1, 2, 3, 4, 5} (size 5), so the exact Jaccard similarity is 3/5 = **0.6**.

Use four simple hash functions h(x) = (a·x + b) mod 7:

| Hash | h(1) | h(2) | h(3) | h(4) | h(5) | min over A | min over B | Equal? |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| (x) mod 7 | 1 | 2 | 3 | 4 | 5 | 1 | 2 | No |
| (2x + 1) mod 7 | 3 | 5 | 0 | 2 | 4 | 0 | 0 | Yes |
| (3x + 2) mod 7 | 5 | 1 | 4 | 0 | 3 | 1 | 0 | No |
| (5x + 3) mod 7 | 1 | 6 | 4 | 2 | 0 | 0 | 0 | Yes |

The signatures are A = [1, 0, 1, 0] and B = [2, 0, 0, 0]. They agree in 2 of 4 positions, so the MinHash estimate is 2/4 = **0.5**, reasonably close to the exact 0.6 given only four hashes. (These numbers were verified with a short Python script; with real data you would use a proper hash like a seeded 64-bit hash instead of mod-7 arithmetic.)

```csharp
// Signature: k minima, one per hash function.
static ulong[] MinHash(IEnumerable<string> items, int k)
{
    var signature = new ulong[k];
    Array.Fill(signature, ulong.MaxValue);
    foreach (var item in items)
        for (int i = 0; i < k; i++)
            signature[i] = Math.Min(signature[i], Hash(item, seed: i));
    return signature;
}
```

## Key Takeaways

- Jaccard similarity is |A ∩ B| / |A ∪ B|; MinHash estimates it without intersecting the sets.
- For a random hash, P(minhash(A) = minhash(B)) equals the Jaccard similarity exactly.
- A signature of k minima turns that probability into an estimate: fraction of matching positions.
- More hashes mean a sharper estimate; 128–256 is a practical range for large-scale duplicate detection.
