# Bayes' Theorem

Bayes' theorem updates a belief when new evidence arrives: it turns
P(evidence | hypothesis), which is often easy to measure, into
P(hypothesis | evidence), which is usually the question we actually care
about. It is the foundation of spam filters, medical-test interpretation,
and probabilistic classifiers such as naive Bayes. Its most famous lesson
is the base-rate fallacy: even a very accurate test can mostly produce
false alarms when the thing being tested for is rare.

## How It Works

For a hypothesis H and evidence E:

P(H | E) = P(E | H) · P(H) / P(E)

P(H) is the prior (the base rate before seeing evidence), P(E | H) is the
likelihood, and P(E) is the total probability of the evidence under every
hypothesis. For a yes/no hypothesis, P(E) expands as
P(E | H)·P(H) + P(E | not H)·P(not H). The result, P(H | E), is the
posterior — and it can become the prior for the next piece of evidence,
which is how repeated testing sharpens a belief.

## Worked Example

A disease affects 1% of a population. A test detects it with 99%
sensitivity (P(positive | sick) = 0.99) and has 95% specificity, so
P(positive | healthy) = 0.05. A patient tests positive. How likely are
they to actually be sick?

P(positive) = 0.99·0.01 + 0.05·0.99 = 0.0099 + 0.0495 = 0.0594

P(sick | positive) = 0.0099 / 0.0594 ≈ 0.1667, only about 16.7%.

The frequency view makes this obvious: out of 10,000 people, 100 are sick
and 99 of them test positive; 9,900 are healthy and 5% of them, 495, also
test positive. So 99 of the 594 positive results are real: 99/594 ≈ 16.7%.
Ignoring the 1% base rate and answering "99%" is the base-rate fallacy.

The prior matters enormously: with the same test but a 10% prevalence,
P(sick | positive) = 0.099 / (0.099 + 0.045) = 0.6875, about 68.8%.
And a second independent positive test, using 16.7% as the new prior,
raises the posterior to about 79.8% — evidence accumulates.

```csharp
// Posterior from a prior, sensitivity, and false-positive rate.
static double Posterior(double prior, double sensitivity, double falsePositiveRate)
{
    double truePositives = sensitivity * prior;
    double falsePositives = falsePositiveRate * (1.0 - prior);
    return truePositives / (truePositives + falsePositives);
}

// Posterior(0.01, 0.99, 0.05) ≈ 0.1667
// Posterior(0.10, 0.99, 0.05) ≈ 0.6875
```

## When to Use and Pitfalls

Use Bayes' theorem whenever you must invert a conditional probability:
diagnostics, fraud detection, A/B-test interpretation, and classifier
calibration. Pitfalls: using sensitivity as if it were the posterior;
picking a prior from the wrong population (a screening population and a
symptomatic clinic have very different base rates); and treating repeated
tests as independent when they share the same error source, which
overstates how much the posterior should move.

## Key Takeaways

- P(H | E) = P(E | H)·P(H) / P(E); the prior is not optional.
- A 99%-sensitive, 95%-specific test at 1% prevalence gives only a 16.7%
  posterior after a positive result (99 real vs 495 false positives).
- Higher base rates change everything: at 10% prevalence the same test
  gives 68.8%.
- Posteriors become priors, so independent evidence compounds — a second
  positive here reaches about 79.8%.
