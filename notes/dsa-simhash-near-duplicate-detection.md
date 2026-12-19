# SimHash for Near-Duplicate Detection

Exact hashing answers "are these two documents identical?" SimHash answers a fuzzier question: "are these two documents nearly the same?" It produces a fixed-size fingerprint (commonly 64 bits) with the property that similar documents get fingerprints differing in only a few bits, so similarity becomes a Hamming distance check. Search engines use it to spot near-duplicate web pages without comparing full text.

## How the Fingerprint Is Built

1. Split the document into tokens (words, or word shingles) and give each token a weight, for example its frequency or a TF-IDF score.
2. Hash each token to a fixed number of bits with an ordinary hash function. This hash is deliberately avalanche-y: different tokens get unrelated bit patterns.
3. Keep a vector of counters, one per bit position, starting at zero. For each token, for each bit position: add the weight if the token's hash has a 1 there, subtract the weight if it has a 0.
4. The fingerprint bit is 1 where the final counter is positive, 0 otherwise.

The intuition: tokens shared by two documents push the counters in the same directions, so the sign pattern ends up mostly the same. A token that differs only flips counters that were already close to zero.

## Worked Example (16-Bit Fingerprints)

Using the first 16 bits of each token's MD5 hash, with weights shown:

| Token | Weight | Hash bits |
| --- | --- | --- |
| dotnet | 3 | 1000010111000110 |
| aspnet | 3 | 0110110111001101 |
| api | 2 | 1000101001011101 |
| server | 2 | 1100111100011110 |
| database | 1 | 0001000111100000 |

Document A = {dotnet, aspnet, api, server, database}. Summing +weight/−weight per bit position gives the counter vector:

```
[3, -1, -5, -9, 3, 5, -3, 7, 3, 7, -9, -3, 3, 9, -1, -1]
```

Taking the sign of each counter gives A's fingerprint: `1000110111001100`.

Document B is the same except `database` (weight 1) is replaced by `cache` (weight 1, hash `0000111111101010`). Its fingerprint is `1000110111001110` — a Hamming distance of **1 bit** from A. Document C, about cooking ({cooking, recipe, kitchen, food, baking} with the same weights), fingerprints to `0110001100011010`, a Hamming distance of **11 bits** from A. Small edit, small distance; unrelated content, distance near half the bits, as expected for unrelated fingerprints.

## Finding Near-Duplicates at Scale

Comparing one fingerprint against billions of stored ones still needs an index. A common trick: split the 64-bit fingerprint into, say, 4 blocks of 16 bits. If two fingerprints differ in at most 3 bits, at least one whole block must be identical (pigeonhole principle), so you only compare against documents sharing a block value, then verify the exact Hamming distance. This turns near-duplicate lookup into a few hash-table probes.

## SimHash vs MinHash vs Exact Hashing

| Technique | Similarity it estimates | Output |
| --- | --- | --- |
| Exact hash (SHA-256) | Identity only; one changed byte, unrelated hash | One digest |
| SimHash | Weighted token overlap (cosine-like similarity) | One fixed-size fingerprint |
| MinHash | Jaccard similarity of sets | Many minimum hash values (a signature) |

MinHash keeps the minimum hash value under many permutations; the fraction of matching minima estimates Jaccard similarity, which suits set-overlap problems like duplicate detection over shingle sets. SimHash compresses everything into one fingerprint and respects token weights, which suits "same page, slightly edited" detection. Neither replaces exact hashing when you need certainty — they are candidate generators, and a final exact comparison confirms the match.

## Practical Notes

- Tokenisation matters more than the algorithm: strip boilerplate, normalise case and whitespace, or navigation menus will dominate the fingerprint.
- Weights should reflect importance; raw counts let repeated filler words drown out the meaningful tokens.
- The distance threshold is empirical. For 64-bit fingerprints, distances of 3 or less are a common near-duplicate cutoff, but tune it on your own corpus.

## Key Takeaways

- SimHash maps a document to a fingerprint where similar documents differ in few bits; Hamming distance measures similarity.
- Construction: hash each weighted token, add/subtract weights per bit position, keep the sign bits.
- Splitting the fingerprint into blocks makes near-duplicate lookup fast via exact block matches.
- MinHash estimates Jaccard similarity of sets; exact hashing detects identity only — pick per problem.
