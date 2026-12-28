# fastText: Subword Embeddings

fastText (Bojanowski et al., 2017, from Facebook AI) extends Word2Vec
by representing each word as a bag of character n-grams plus the whole
word itself. That one change fixes Word2Vec's two big weaknesses:
out-of-vocabulary words still get a vector, and morphologically rich
languages (Urdu, Turkish, German) share strength across word forms
like "run", "runs", and "running".

## How It Works

Wrap the word in boundary markers, then take all character n-grams of
length 3 to 6. The word's vector is the sum (or average) of its
n-gram vectors and its own whole-word vector, trained with the same
skip-gram/CBOW objective and negative sampling as Word2Vec. Because
the n-gram vocabulary is huge, n-grams are hashed into a fixed number
of buckets (2 million by default) — collisions are rare enough to
ignore. An unseen word at inference time is composed from its n-grams
on the fly, so nothing is truly out of vocabulary.

## Worked Example

Take "where", wrapped as `<where>` (7 characters), n-grams of
length 3–6:

- Trigrams: `<wh`, `whe`, `her`, `ere`, `re>` — 5 of them.
- 4-grams: `<whe`, `wher`, `here`, `ere>` — 4.
- 5-grams: `<wher`, `where`, `here>` — 3.
- 6-grams: `<where`, `where>` — 2.
- Total 5 + 4 + 3 + 2 = 14 n-grams, plus the whole word `<where>`
  itself as a special token.

For "cat": `<cat>` gives `<ca`, `cat`, `at>`, `<cat`, `cat>`,
`<cat>` — 6 n-grams. A typo like "wher" shares most n-grams with
"where", so its composed vector lands nearby even if never trained.

```csharp
// Character n-grams (length 3..6) of a boundary-wrapped word.
static IEnumerable<string> Subwords(string word)
{
    string w = $"<{word}>";
    for (int n = 3; n <= 6; n++)
        for (int i = 0; i + n <= w.Length; i++)
            yield return w.Substring(i, n);
}

// Subwords("where").Count() == 14; Subwords("cat").Count() == 6
```

## Complexity and Pitfalls

Models are bigger than Word2Vec (the 2M hash buckets × dimension
dominate; pre-trained fastText files are several GB, though quantized
versions shrink to tens of MB). Training is still fast and CPU-only.
Pitfalls: n-gram sums blur word order inside the word; very short
words produce few n-grams; hash collisions can merge unrelated
n-grams; and like all static embeddings, one vector per word form
means no context sensitivity. fastText also ships a supervised text
classifier that is a strong, fast baseline.

## Key Takeaways

- Word vector = sum of character n-gram vectors (lengths 3–6, with
  `<` `>` boundaries) plus the whole-word vector.
- "where" yields 14 n-grams; "cat" yields 6 — counted by hand above.
- OOV words and typos still get sensible vectors from their parts.
- Great for morphologically rich languages; still static, not
  contextual like BERT.
