# pass@k: Evaluating Code Generation

pass@k is the standard metric for code-generation models. It asks:
if the model gets k attempts at a problem, what is the probability
that at least one attempt passes the tests? pass@1 measures
single-shot reliability; pass@10 measures whether the model can solve
the problem at all when allowed several tries, which matters for
tools that generate candidates and filter them with tests.

## How It Works

You cannot estimate pass@k from exactly k samples without huge
variance, so the standard approach generates n samples per problem
with n ≥ k, counts how many pass (c of them), and uses an unbiased
estimator based on combinatorics:

```text
pass@k = 1 − C(n − c, k) / C(n, k)
```

where C(a, b) is the binomial coefficient "a choose b". The term
C(n − c, k) / C(n, k) is the probability that a random subset of k
samples drawn from the n contains only failing samples; one minus
that is the probability at least one of the k passes. This estimator
is unbiased for the true pass@k, unlike the naive
`1 − (1 − c/n)^k`, which underestimates because it pretends samples
are drawn with replacement from an infinite pool with pass rate
exactly c/n.

Requirements: n must be at least k (you cannot choose k samples from
fewer than k), samples should be generated at the temperature you
actually care about, and c is counted by running the real test suite,
not by eyeballing the code.

## Worked Example

A model generates n = 20 samples for a problem and c = 4 pass.

```text
pass@1  = 1 − C(16, 1) / C(20, 1) = 1 − 16/20 = 0.20
pass@5  = 1 − C(16, 5) / C(20, 5) = 1 − 4368/15504 ≈ 0.718
pass@10 = 1 − C(16, 10) / C(20, 10) ≈ 0.957
```

So single-shot success is 20%, but with 5 attempts the chance of at
least one pass rises to about 71.8%, and with 10 attempts to about
95.7%. The naive formula for k = 5 gives `1 − (1 − 4/20)^5 =
1 − 0.8^5 ≈ 0.672`, noticeably below the unbiased 0.718 — that gap is
exactly the bias the combinatorial estimator removes.

## Code Sketch

```csharp
static double PassAtK(int n, int c, int k)
{
    if (n < k) throw new ArgumentException("need n >= k samples");
    if (n - c < k) return 1.0;  // every k-subset must contain a pass

    // 1 - prod_{i=0}^{k-1} (n-c-i)/(n-i), numerically stable form
    double allFail = 1.0;
    for (int i = 0; i < k; i++)
        allFail *= (double)(n - c - i) / (n - i);
    return 1.0 - allFail;
}

// PassAtK(20, 4, 1) = 0.20, PassAtK(20, 4, 5) ≈ 0.718
```

## Key Takeaways

- pass@k = probability at least one of k attempts passes the tests.
- Estimate it from n ≥ k samples with `1 − C(n−c, k)/C(n, k)`; the
  naive `1 − (1 − c/n)^k` is biased low.
- Report the k and the sampling temperature with the score; pass@10
  and pass@1 describe very different products.
- c must come from actually running tests, not from a judge model.
