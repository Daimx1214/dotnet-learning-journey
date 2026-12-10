# Burrows-Wheeler Transform (BWT)

The Burrows-Wheeler Transform rearranges a string so that equal
characters cluster together, making it far more compressible by
run-length encoding or move-to-front coding. It is the core of
bzip2. Remarkably, the transform is fully reversible.

## Construction

Append a unique end marker `$` (smaller than every other character),
write all rotations, sort them, and read the last column.

## Worked example: BWT of `banana$`

All 7 rotations, sorted lexicographically (`$` sorts first):

```text
$banana
a$banan
ana$ban
anana$b
banana$
na$bana
nana$ba
```

Reading the last character of each row, top to bottom:

```text
a n n b $ a a
```

So **BWT("banana$") = "annb$aa"**. The two `n`s and the trailing
`aa` show the clustering effect: characters that preceded similar
contexts end up adjacent.

## Why it compresses

The last column groups characters by the context that follows them.
In natural text, the same preceding character often repeats in runs,
so run-length encoding and entropy coders shrink the result well,
even though the BWT itself changes no character counts.

## Inverting the transform

Given only `annb$aa`, rebuild the original:

1. The first column is the sorted last column: `$aaabnn`.
2. Pair each character of the last column with the same row of the
   first column to recover length-2 fragments, sort, and repeat.
3. After 7 rounds the row ending in `$` is the original: `banana$`.

A faster inverse uses the LF-mapping: the k-th occurrence of a
character in the last column corresponds to the k-th occurrence in
the first column, letting you walk backwards through the string in
O(n) time.

## Connection to suffix arrays

Sorting rotations of `s$` gives the same order as sorting the
suffixes of `s$`, so the BWT can be built from a suffix array:
`BWT[i] = s[(SA[i] - 1) mod n]`. Modern construction is O(n) or
O(n log n), never the naive O(n^2 log n) rotation sort.

## Searching with the FM-index

The BWT plus occurrence ranks forms the FM-index, which counts how
many times a pattern occurs in O(|pattern|) time without scanning
the text. This is how genome aligners (BWA, Bowtie) search billions
of bases quickly.

## Pitfalls

- The sentinel must be unique and sort before everything; without it
  the transform is not uniquely invertible.
- Sorting rotations naively is O(n^2 log n) time and memory; use a
  suffix array for real inputs.
- BWT alone does not compress; it only reorders. Pair it with MTF/RLE
  and an entropy coder.
- Repeated patterns still work, but ties in rotation order must be
  broken consistently for the inverse to hold.

## Key Takeaways

- BWT sorts rotations and emits the last column: `banana$ -> annb$aa`.
- It clusters equal characters, enabling strong compression.
- The transform is reversible via LF-mapping in O(n).
- BWT + ranks = FM-index, the basis of fast substring search.
