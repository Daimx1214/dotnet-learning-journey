# BM25 Ranking

BM25 is the classic keyword ranking function behind most search engines. It
scores a document for a query term by combining three intuitions: rare terms
matter more than common ones, repeated mentions help but with diminishing
returns, and a mention in a short document means more than one buried in a long
document. It remains the baseline every fancier retrieval method must beat.

## How It Works

For one query term, the score is IDF multiplied by a saturated term-frequency
factor:

score = IDF x tf(k1 + 1) / (tf + k1(1 - b + b x dl/avgdl))

Here tf is the term count in the document, dl is the document length, avgdl is
the average document length, and k1 = 1.2 and b = 0.75 are the standard
parameters. k1 controls how quickly extra mentions saturate; b controls how
strongly length normalization applies (b = 0 turns it off). A common IDF form,
used by Lucene, is ln(1 + (N - df + 0.5)/(df + 0.5)), where N is the number of
documents and df is how many contain the term. A multi-term query sums the
per-term scores.

## Worked Example

Take a corpus of N = 1,000 documents, average length avgdl = 100 tokens, and a
term appearing in df = 10 documents. Its IDF is ln(1 + 990.5/10.5) = about
4.5574. A common term with df = 500 gets IDF about 0.6931 — rare terms dominate,
as intended.

Now score a document of length dl = 120 as tf grows, with k1 = 1.2, b = 0.75:

- tf = 1: factor about 0.9244, score about 4.2127.
- tf = 3: factor about 1.5068, score about 6.8673.
- tf = 6: factor about 1.7886, score about 8.1514.
- tf = 12: factor about 1.9731, score about 8.9921.

Tripling tf from 1 to 3 adds about 2.65 points; quadrupling again to 12 adds
only about 2.12 — saturation in action, so keyword stuffing stops paying.
Length matters too: at tf = 3, a 60-token document scores about 7.8330 while a
240-token document scores about 5.5089.

```csharp
// BM25 score for one query term (k1 = 1.2, b = 0.75).
static double Bm25(int tf, int docLength, double avgDocLength,
                   int docFreq, int totalDocs)
{
    const double k1 = 1.2, b = 0.75;
    double idf = Math.Log(1 + (totalDocs - docFreq + 0.5) / (docFreq + 0.5));
    double norm = 1 - b + b * docLength / avgDocLength;
    return idf * tf * (k1 + 1) / (tf + k1 * norm);
}

// Bm25(tf: 3, docLength: 120, avgDocLength: 100,
//      docFreq: 10, totalDocs: 1000) -> about 6.8673
```

## Complexity and Pitfalls

With an inverted index, scoring touches only documents containing a query term,
so queries are fast even on huge corpora. Pitfalls: BM25 matches exact tokens,
so synonyms and paraphrases are missed ("car" does not match "automobile")
unless stemming or expansion is added; it ignores word order and proximity in
its basic form; and parameters tuned for web pages may misbehave on very short
documents like titles or tweets. It is also purely lexical — a document can
score well while being about something else entirely.

## Key Takeaways

- BM25 = IDF (rarity) x saturated term frequency x length normalization.
- Standard parameters are k1 = 1.2 and b = 0.75.
- Saturation caps keyword stuffing: tf 1 to 3 gained about 2.65 points here,
  tf 3 to 12 only about 2.12 more.
- Short documents get a boost: at tf = 3, dl = 60 scored 7.8330 vs 5.5089 at
  dl = 240.
