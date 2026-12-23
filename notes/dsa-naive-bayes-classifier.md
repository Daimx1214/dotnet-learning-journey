# Naive Bayes Classifier

Naive Bayes is a probabilistic classifier built on Bayes' rule plus one bold
assumption: given the class, all features are independent of each other. That
assumption is almost never exactly true, hence "naive", yet the classifier
works remarkably well for text categorization and spam filtering, trains in a
single pass over the data, and needs very little data to get started. It picks
the class with the highest posterior probability P(class | features).

## The Model

Bayes' rule gives P(c | x) proportional to P(c) * P(x | c). The independence
assumption factorizes the likelihood into a product over features:
P(x | c) = product over i of P(x_i | c). For text, the multinomial variant
models word counts, while the Bernoulli variant models word presence. In
practice you sum log-probabilities instead of multiplying probabilities, because
products of many small numbers underflow to zero in floating point. Laplace
(add-one) smoothing keeps unseen words from zeroing out an entire class.

## Worked Example

Suppose a training set has 100 emails: 40 spam and 60 ham, so the priors are
P(spam) = 0.4 and P(ham) = 0.6. The word "free" appears in 32 of the spam
emails and 6 of the ham emails; "money" appears in 24 spam and 12 ham. So
P(free | spam) = 0.8, P(free | ham) = 0.1, P(money | spam) = 0.6, and
P(money | ham) = 0.2.

A new email contains both "free" and "money". The unnormalized scores are:

```text
spam: 0.4 * 0.8 * 0.6 = 0.192
ham:  0.6 * 0.1 * 0.2 = 0.012
```

Normalizing, P(spam | free, money) = 0.192 / (0.192 + 0.012) ≈ 0.941, so the
email is classified as spam with about 94% posterior probability. Note the
prior favoured ham, but the word evidence overwhelmed it.

```csharp
// Bernoulli naive Bayes over a fixed vocabulary, in log space.
static double LogScore(
    double prior, double[] featureProb, bool[] present)
{
    double score = Math.Log(prior);
    for (int i = 0; i < present.Length; i++)
    {
        double p = featureProb[i]; // already Laplace-smoothed
        score += Math.Log(present[i] ? p : 1.0 - p);
    }
    return score;
}

// spam: LogScore(0.4, new[]{0.8, 0.6}, new[]{true, true})  = log(0.192)
// ham:  LogScore(0.6, new[]{0.1, 0.2}, new[]{true, true})  = log(0.012)
// Higher score wins: spam.
```

## Complexity and Pitfalls

Training is O(n d) to count feature occurrences, and prediction is O(d) per
class, both trivially fast. Pitfalls: zero probabilities from unseen features
without smoothing; correlated features double-counting evidence, which makes
posteriors overconfident even when the predicted class is right, so do not
treat the output as a calibrated probability; class imbalance swamping weak
evidence through the prior; and vocabulary drift, where new words carry no
learned signal. Despite all this, it is a strong baseline that fancier models
must beat.

## Key Takeaways

- Posterior is proportional to prior times a product of per-feature
  likelihoods, under a conditional-independence assumption.
- "free" + "money" gives spam score 0.192 versus ham 0.012, about 94% spam.
- Compute in log space and apply Laplace smoothing.
- Fast and data-efficient, but posteriors are poorly calibrated.
