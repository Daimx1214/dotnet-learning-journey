# BLEU Score

BLEU is the classic automatic metric for machine translation: it scores a
candidate translation by how many of its word sequences (n-grams) appear in one or
more human reference translations. It is precision-oriented — of the words the
system produced, how many were right — with a penalty for producing too few words.
Scores run from 0 to 1 (often reported multiplied by 100).

## How It Works

For each n from 1 to 4, compute modified n-gram precision: count candidate n-grams
that appear in the reference, clipping each count at the maximum number of times
that n-gram appears in any single reference, so repeating one correct word cannot
inflate the score. BLEU-4 is the geometric mean of the four precisions, multiplied
by a brevity penalty: 1 if the candidate is at least as long as the reference,
otherwise exp(1 - refLength/candidateLength). The geometric mean means one zero
precision (no matching 4-grams, say) zeroes the whole score, which is why
sentence-level BLEU uses smoothing and the metric is really meant for corpus-level
comparison.

## Worked Example

Candidate: "the cat sat on the mat". Reference: "the cat sat on a mat". Both are 6
words, so the brevity penalty is 1.

- Unigrams: candidate "the" appears twice but the reference has it once, so it
  counts once; with cat, sat, on, mat that is 5 of 6, p1 = 0.833.
- Bigrams: "the cat", "cat sat", "sat on" match; "on the" and "the mat" do not: p2
  = 3/5 = 0.600.
- Trigrams: "the cat sat" and "cat sat on" match: p3 = 2/4 = 0.500.
- 4-grams: only "the cat sat on" matches: p4 = 1/3 ≈ 0.333.
- BLEU-4 = (0.833 x 0.600 x 0.500 x 0.333)^(1/4) ≈ 0.537.

One wrong word ("the" for "a") still costs nearly half the score, because it
breaks every n-gram that contains it.

```csharp
// BLEU-4 from modified precisions and lengths.
static double Bleu4(double[] precisions, int candidateLength,
    int referenceLength)
{
    double brevityPenalty = candidateLength >= referenceLength
        ? 1.0
        : Math.Exp(1.0 - (double)referenceLength / candidateLength);
    double logMean = precisions.Average(p => Math.Log(p));
    return brevityPenalty * Math.Exp(logMean);
}

// Bleu4([0.833, 0.600, 0.500, 0.333], 6, 6) -> about 0.537
```

## Complexity and Pitfalls

Counting n-grams is linear in text length. Pitfalls: BLEU rewards exact wording,
so a correct paraphrase can score poorly; tokenization choices change scores,
making numbers from different setups incomparable; sentence-level BLEU is noisy
and often zero without smoothing; and it correlates imperfectly with human
judgement, especially for fluent but wrong output. Report the setup alongside any
BLEU number.

## Key Takeaways

- BLEU = brevity penalty x geometric mean of clipped n-gram precisions for n =
  1..4.
- Clipping stops repetition from inflating precision.
- Example: one wrong word in six gives precisions 0.833, 0.600, 0.500, 0.333 and
  BLEU-4 ≈ 0.537.
- A corpus-level, exact-match metric — useful for comparison, weak as an absolute
  quality judgement.
