# Byte-Pair Encoding (BPE)

Byte-pair encoding is the subword tokenization algorithm behind GPT-style
language models. Instead of a fixed word vocabulary — which explodes in
size and still misses rare words — BPE builds tokens by repeatedly
merging the most frequent adjacent pair of symbols in a training corpus.
Frequent words become single tokens, rare words split into familiar
pieces, and any text at all can be encoded, down to individual bytes.

## How It Works

Training starts with a base vocabulary of single characters (or bytes,
256 of them, in byte-level BPE). Then it repeats: count every adjacent
symbol pair across the corpus, weighted by word frequency; merge the
most frequent pair into a new symbol; add it to the vocabulary; record
the merge rule. This continues until the vocabulary reaches the target
size, e.g. 50,000 tokens. Encoding new text applies the learned merges
in the order they were learned — earlier merges first — so common
subwords form before rarer ones. Decoding is just concatenating token
strings, which makes BPE lossless. The merge order is the model: the
same vocabulary with merges applied in a different order tokenizes
differently.

## Worked Example

Corpus with word frequencies: "low" ×5, "lower" ×2, "newest" ×6,
"widest" ×3. Start from characters: l o w, l o w e r, n e w e s t,
w i d e s t.

- Merge 1: pair counts include e+s = 6 + 3 = 9 (newest, widest),
  l+o = 7, o+w = 7, e+w = 6. Most frequent is (e, s) at 9 → merge to
  "es": newest → n e w es t, widest → w i d es t.
- Merge 2: (es, t) now occurs 6 + 3 = 9 times → merge to "est":
  n e w est, w i d est.
- Merge 3: (l, o) = 5 + 2 = 7 is next → "lo": lo w, lo w e r.
- Merge 4: (lo, w) = 7 → "low": low, low e r.

After four merges the vocabulary has gained es, est, lo, low, and the
frequent word "low" is a single token while "lower" is low + e + r.
Continuing would merge (low, e), then (lowe, r), and so on, ordered by
frequency. Encoding "lowest" with these rules gives low + est — a word
never seen in training, still tokenized sensibly from known pieces.

```csharp
// One BPE training step: find the most frequent adjacent pair.
static (string, string) MostFrequentPair(
    Dictionary<string[], int> wordCounts)
{
    var pairCounts = new Dictionary<(string, string), int>();
    foreach (var (symbols, count) in wordCounts)
        for (int i = 0; i + 1 < symbols.Length; i++)
        {
            var pair = (symbols[i], symbols[i + 1]);
            pairCounts[pair] = pairCounts.GetValueOrDefault(pair) + count;
        }
    return pairCounts.MaxBy(kv => kv.Value).Key;
}

// Apply a merge: replace every adjacent occurrence of the pair.
static string[] ApplyMerge(string[] symbols, (string, string) pair)
{
    var result = new List<string>();
    for (int i = 0; i < symbols.Length; i++)
        if (i + 1 < symbols.Length &&
            symbols[i] == pair.Item1 && symbols[i + 1] == pair.Item2)
        {
            result.Add(pair.Item1 + pair.Item2);
            i++; // skip the second symbol of the pair
        }
        else result.Add(symbols[i]);
    return result.ToArray();
}
```

## Complexity and Pitfalls

Naive training recounts all pairs after every merge, which is expensive
for large corpora; production trainers maintain incremental counts.
Encoding is fast with the merge-rank table. Pitfalls: tokenization is
not neutral — numbers split inconsistently ("1234" vs "12345" chunk
differently), which hurts arithmetic; leading spaces attach to tokens
(" low" ≠ "low"), so casing and spacing change token ids; and a
vocabulary trained on English fragments other languages into many more
tokens, making them effectively more expensive to process. Vocabulary
size trades sequence length against embedding parameters.

## Key Takeaways

- BPE repeatedly merges the most frequent adjacent pair; merge order
  defines tokenization.
- Example merges: (e,s)=9 → es, (es,t)=9 → est, (l,o)=7 → lo,
  (lo,w)=7 → low.
- Unseen words still encode from known pieces: "lowest" → low + est.
- Byte-level BPE can encode any text with no unknown tokens.
