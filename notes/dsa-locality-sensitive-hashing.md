# Locality-Sensitive Hashing (LSH)

Exact nearest-neighbour search over millions of items is too slow if every
pair must be compared. Locality-sensitive hashing flips the goal of a normal
hash function: instead of spreading items uniformly, an LSH family maps
*similar* items to the same bucket with high probability and dissimilar
items with low probability. Candidate pairs are then only those that collide
in a bucket, and each candidate is verified exactly.

## LSH Families

The right family depends on the similarity measure:

- **MinHash** for Jaccard similarity of sets (documents as word shingles).
  The probability two sets share a MinHash value equals their Jaccard
  similarity.
- **Random hyperplane (SimHash)** for cosine similarity of vectors: hash by
  the sign of dot products with random vectors.
- **p-stable distributions** for Euclidean distance.

In each case, P(hash collision) is a monotone function of similarity — that
monotonicity is what makes the trick work.

## Banding MinHash Signatures

A MinHash signature is a vector of, say, 100 hash values. Split it into
`b` bands of `r` rows each (b × r = signature length). Two items become
candidates if they agree on *all rows of at least one band*. For items with
Jaccard similarity `s`:

```
P(candidate) = 1 - (1 - s^r)^b
```

Worked example: b = 20 bands, r = 5 rows. The similarity at which items are
roughly as likely as not to become candidates — the threshold — is
approximately:

```
threshold ≈ (1/b)^(1/r) = (1/20)^(1/5) ≈ 0.549
```

Checking the curve around it:

| Similarity s | P(candidate) = 1 - (1 - s^5)^20 |
|---|---|
| 0.3 | ≈ 0.047 |
| 0.5 | ≈ 0.470 |
| 0.6 | ≈ 0.802 |
| 0.8 | ≈ 0.9996 |

## The S-Curve

Plotting P(candidate) against s gives an S-shaped curve: near zero for low
similarity, rising steeply around the threshold, near one above it. Tuning
`b` and `r` moves and sharpens the curve — more rows per band (`r` up)
raises the threshold and makes the transition sharper; more bands (`b` up)
lowers it. You choose the pair that puts the steep part at the similarity
you care about.

## Candidates Then Verify

LSH is a filter, not an answer. It produces candidate pairs cheaply —
false positives are fine because each candidate is checked with the exact
similarity computation. False negatives are the real cost: a similar pair
that never collides in any band is missed, which is why parameters are tuned
so P(candidate) is close to 1 above the target similarity. Typical uses:
near-duplicate document detection, plagiarism checks, recommendation
candidate generation, and image deduplication.

## Key Takeaways

- LSH hashes similar items together with probability tied to their similarity.
- Banding a MinHash signature into b bands of r rows gives
  P(candidate) = 1 - (1 - s^r)^b, an S-curve around threshold (1/b)^(1/r).
- For b = 20, r = 5 the threshold is ≈ 0.549; similarity 0.8 collides with
  probability ≈ 0.9996, similarity 0.3 only ≈ 0.047.
- Always verify candidates exactly; LSH trades a few false negatives for a
  massive reduction in comparisons.
