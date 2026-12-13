# Fisher-Yates (Knuth) Shuffle

Fisher-Yates shuffles an array in place in `O(n)` time so that every one
of the `n!` permutations is equally likely. It is the correct default for
shuffling cards, quiz questions, or test data.

## The Modern Variant

Walk from the last index down; swap each position with a uniformly chosen
position from the not-yet-fixed prefix, including itself:

```csharp
static void Shuffle<T>(T[] array, Random rng)
{
    for (var i = array.Length - 1; i > 0; i--)
    {
        var j = rng.Next(0, i + 1);   // uniform in [0, i]
        (array[i], array[j]) = (array[j], array[i]);
    }
}
```

After the swap at step `i`, position `i` holds its final element and is
never touched again.

## Why It Is Uniform

At step `i` there are `i + 1` choices for which element lands at position
`i`, each equally likely. Over the whole loop the number of possible
choice sequences is `n * (n - 1) * ... * 2 = n!`, each with probability
`1 / n!`, and each sequence produces a distinct permutation. So every
permutation has probability exactly `1 / n!`.

## Inside-Out Variant

The inside-out version builds a shuffled copy while reading a source that
must not be modified (or arrives as a stream):

```csharp
static T[] ShuffleCopy<T>(IReadOnlyList<T> source, Random rng)
{
    var result = new T[source.Count];
    for (var i = 0; i < source.Count; i++)
    {
        var j = rng.Next(0, i + 1);   // uniform in [0, i]
        result[i] = result[j];
        result[j] = source[i];
    }
    return result;
}
```

Same uniformity argument, `O(n)` extra space instead of in-place.

## The Biased Shuffle Pitfall

The common mistake is swapping every position with a random index from
the **whole** array:

```csharp
// WRONG: biased
for (var i = 0; i < array.Length; i++)
{
    var j = rng.Next(0, array.Length);
    (array[i], array[j]) = (array[j], array[i]);
}
```

This produces `n^n` equally likely swap sequences but only `n!`
permutations, and `n!` does not divide `n^n` (for n = 3: 27 sequences,
6 permutations), so some permutations must occur more often than others.
The bias is small for large `n` but real, and it fails statistical tests.
Sorting by a random key (`OrderBy(_ => rng.Next())`) is uniform but
`O(n log n)` and easy to get wrong with a broken comparer.

## Pitfalls

- Excluding `i` itself (`rng.Next(0, i)`) makes it impossible for an
  element to stay in place at its step — biased. The range is `[0, i]`.
- Creating a new `Random` inside the loop can repeat seeds and ruin
  randomness; pass one instance in. For security-sensitive shuffles use
  `RandomNumberGenerator.GetInt32(i + 1)` instead of `Random`.
- Shuffling only part of the array (sampling) is fine: stop the loop early
  and the fixed suffix is a uniform sample.

## Key Takeaways

- Swap position `i` with a uniform index in `[0, i]`, going downwards.
- `n!` equally likely choice sequences give a perfectly uniform shuffle.
- Inside-out variant shuffles into a new array without touching the source.
- Swap-with-any-index (`n^n` sequences) is provably biased — avoid it.
- `O(n)` time, `O(1)` extra space for the in-place version.
