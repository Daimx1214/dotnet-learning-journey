# ROUGE Score

ROUGE is the standard automatic metric family for text summarization. Where BLEU
asks "how much of the candidate is correct" (precision), ROUGE asks the recall-
flavoured question: "how much of the reference did the candidate capture?" That
suits summarization, where missing key content is the main failure. Variants
include ROUGE-N (n-gram overlap) and ROUGE-L (longest common subsequence).

## How It Works

For ROUGE-N, count n-grams shared between candidate and reference (clipped, as in
BLEU). Recall is shared n-grams divided by reference n-grams; precision is shared
divided by candidate n-grams; the F1 score combines both. ROUGE-L replaces n-grams
with the longest common subsequence (LCS) of words, rewarding summaries that
preserve the reference's word order without demanding exact contiguous phrases.
ROUGE-1 roughly measures content coverage, ROUGE-2 fluency of phrasing, and
ROUGE-L sentence-level structure. Scores are usually reported as recall or F1, so
always check which one a paper quotes.

## Worked Example

Candidate summary: "the cat sat on mat" (5 words). Reference: "the cat sat on the
mat" (6 words).

- ROUGE-1: all 5 candidate words appear in the reference. Recall = 5/6 ≈ 0.833,
  precision = 5/5 = 1.000, F1 ≈ 0.909.
- ROUGE-2: candidate bigrams "the cat", "cat sat", "sat on", "on mat"; the first
  three appear in the reference ("on mat" does not, the reference has "on the").
  Recall = 3/5 = 0.600, precision = 3/4 = 0.750, F1 ≈ 0.667.
- ROUGE-L: the whole candidate is a subsequence of the reference, so LCS = 5.
  Recall = 5/6 ≈ 0.833, precision = 1.000, F1 ≈ 0.909.

Dropping one "the" barely dents ROUGE-1/L but costs ROUGE-2 a third of its F1,
because it breaks the bigrams around the gap.

```csharp
// F1 from precision and recall.
static double F1(double precision, double recall) =>
    precision + recall == 0
        ? 0
        : 2 * precision * recall / (precision + recall);

// ROUGE-1: F1(1.000, 0.833) -> 0.909
// ROUGE-2: F1(0.750, 0.600) -> 0.667
```

## Complexity and Pitfalls

N-gram counting is linear; ROUGE-L needs an LCS computation, O(m x n) for
candidate and reference lengths m and n with dynamic programming. Pitfalls: ROUGE
rewards word overlap, so copying reference phrases scores well even if the summary
is incoherent; stemming and stopword settings change scores between setups; and
recall alone can be gamed by writing a very long summary, which is why F1 is safer
to report. Like BLEU, it measures surface overlap, not factual correctness.

## Key Takeaways

- ROUGE measures overlap with a reference, recall-first: ROUGE-1/2 use n-grams,
  ROUGE-L uses longest common subsequence.
- Example: dropping one word from six gives ROUGE-1 F1 ≈ 0.909 but ROUGE-2 F1 ≈
  0.667.
- Report whether a score is recall, precision, or F1 — they differ.
- Surface overlap only; it cannot detect factual errors.
