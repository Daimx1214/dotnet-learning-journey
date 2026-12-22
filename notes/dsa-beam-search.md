# Beam Search: Keeping the Best Few Paths Alive

Beam search explores a huge space of sequences — translations, generated text, speech transcripts
— without enumerating all of them. At each step it keeps only the `k` most promising partial
candidates, called the beam, expands each of them by one step, and prunes back down to `k`. The
beam width `k` is the dial between greedy search (k = 1, fast but short-sighted) and exhaustive
search (k = infinity, exact but usually impossible).

## How it works

Each candidate carries a cumulative score, typically the sum of log-probabilities of its steps.
Log space turns products of probabilities into sums and avoids floating-point underflow. One round
looks like this:

1. Start with a beam containing just the empty (or start) sequence, score 0. 2. Expand every
candidate in the beam by every possible next step, adding the
   step's log-probability to the candidate's score.
3. Keep the `k` highest-scoring expansions as the new beam; discard the rest. 4. Repeat until
candidates reach an end marker or a length limit, then return
   the best finished candidate.

The crucial property is that pruning is permanent. A discarded candidate can never come back, even
if it would have led to the best complete sequence. Beam search is therefore a heuristic: it finds
a good answer quickly, with no guarantee of finding the optimal one.

## Worked example

Beam width k = 2, scores are log-probabilities (higher, i.e. closer to zero, is better).

- Step 1 expansions from the start: A scores -0.5, B scores -1.2, C scores -2.0.
  The beam keeps A and B; C is discarded forever.
- Step 2: expanding A gives A1 at -0.5 + (-0.4) = -0.9 and A2 at
  -0.5 + (-1.5) = -2.0. Expanding B gives B1 at -1.2 + (-0.2) = -1.4 and B2 at
  -1.2 + (-0.9) = -2.1. The beam keeps A1 (-0.9) and B1 (-1.4).
- Step 3: A1 can finish with an end step costing -0.6, for a total of -1.5.
  B1 can finish with an end step costing only -0.05, for a total of -1.45.

The winning sequence is B1 at -1.45, even though A led after every earlier step. That is exactly
why a beam beats greedy search: greedy (k = 1) would have kept only A, then A1, and finished at
-1.5. Keeping one extra candidate alive let the eventually-better path survive. But note C was
pruned at step 1 — if C's continuation had been nearly free, the true optimum might have gone
through C, and beam search would never know.

## C# sketch

```csharp
record Candidate(List<string> Tokens, double Score);

static Candidate BeamSearch(int width, int maxSteps)
{
    var beam = new List<Candidate> { new(new List<string>(), 0.0) };
    for (int step = 0; step < maxSteps; step++)
    {
        var pool = new List<Candidate>();
        foreach (var cand in beam)
            foreach (var (token, logProb) in NextSteps(cand))
                pool.Add(new Candidate(
                    new List<string>(cand.Tokens) { token },
                    cand.Score + logProb));
        beam = pool.OrderByDescending(c => c.Score)
                   .Take(width)
                   .ToList();
        if (beam.All(c => IsFinished(c))) break;
    }
    return beam.OrderByDescending(c => c.Score).First();
}
```

`NextSteps` is the model: given a partial sequence it yields each possible next token with its
log-probability. In a real decoder that list is the whole vocabulary, so implementations usually
take only the top few tokens per candidate before pooling.

## Complexity, uses, and pitfalls

With beam width k, branching factor b, and length L, the work is roughly O(L * k * b) expansions
plus the sorting to prune each round — linear in length, which is why beam search scales to long
sequences where exhaustive search cannot. It is the classic decoder for machine translation and
speech recognition, and is still offered by many text-generation libraries alongside sampling.

Pitfalls to watch:

- Length bias: log-probabilities are negative, so longer sequences accumulate
  more penalty. Decoders often normalise by length, or finished candidates lose
  to short, bland ones.
- Repetition: the highest-probability continuation often loops. Production
  systems add repetition penalties or ban repeated n-grams.
- A wider beam is not always better. Beyond a point it finds higher-probability
  but more generic output, and it costs memory and time linearly.
- Comparing finished and unfinished candidates needs care: an unfinished
  candidate's score will only drop as it grows.

## Key Takeaways

- Beam search keeps the k best partial candidates at each step and prunes the
  rest permanently.
- Scores are summed log-probabilities; k = 1 is greedy, large k approaches
  exhaustive search.
- It is a heuristic — the optimal sequence can be pruned early and lost.
- Length normalisation and repetition penalties fix its two classic failure
  modes.
