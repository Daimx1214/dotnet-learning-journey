# Apriori Algorithm and Association Rules

Apriori mines association rules from transaction data — the classic
"customers who buy milk also buy bread" market-basket analysis. It finds
itemsets that occur frequently, then turns them into rules X → Y scored
by support, confidence, and lift. The same idea applies to clickstreams,
medical co-occurrences, and recommendation features, anywhere co-occurrence
patterns matter.

## How It Works

Three measures score a rule X → Y over N transactions. **Support** is how
often X and Y appear together: count(X ∪ Y) / N. **Confidence** is how
often Y appears given X: count(X ∪ Y) / count(X). **Lift** compares
confidence with Y's base rate: confidence / (count(Y)/N); lift > 1 means
X genuinely raises Y's likelihood, lift = 1 means independence. Brute
force over all itemsets is exponential, so Apriori uses the downward-
closure property: every subset of a frequent itemset is itself frequent.
It finds frequent single items first, builds candidate pairs only from
those, prunes any candidate with an infrequent subset, and repeats for
triples and beyond — pruning most of the search space without counting.

## Worked Example

Eight transactions: {milk, bread} four times, {milk} once, {bread} once,
{butter} once, and {milk, butter} once.

- Counts: milk appears 6 times, bread 5, butter 2, and {milk, bread}
  together 4 times.
- Support(milk → bread) = 4/8 = 0.50 — half of all baskets.
- Confidence = 4/6 ≈ 0.667 — two-thirds of milk buyers also buy bread.
- Lift = 0.667 / (5/8) = 0.667 / 0.625 ≈ 1.067 — milk buyers are only
  about 6.7% more likely than average to buy bread, because bread is
  popular anyway. High confidence alone would have oversold this rule.

With a minimum support of 0.4 (at least 3.2, so ≥ 4 transactions), butter
(count 2) is infrequent, so Apriori never even counts pairs containing
butter — the pruning in action.

```csharp
// Support, confidence, and lift for a rule X -> Y.
static (double Support, double Confidence, double Lift) Score(
    int countX, int countY, int countBoth, int total)
{
    double support = (double)countBoth / total;
    double confidence = (double)countBoth / countX;
    double lift = confidence / ((double)countY / total);
    return (support, confidence, lift);
}

// Score(countX: 6, countY: 5, countBoth: 4, total: 8)
//   -> support 0.50, confidence ≈ 0.667, lift ≈ 1.067
```

## Complexity and Pitfalls

Worst case is still exponential in the number of distinct items, and low
minimum-support thresholds explode the candidate count; FP-Growth is the
faster modern alternative. Pitfalls: setting support too high misses
rare-but-valuable rules, too low floods you with trivia; judging rules by
confidence without lift (popular items look "associated" with
everything); and mistaking correlation for causation — a rule describes
co-occurrence, not a reason. Always check a rule's support count, not
just its ratios, before acting on it.

## Key Takeaways

- Support = co-occurrence rate; confidence = P(Y | X); lift = confidence
  over Y's base rate (> 1 means real association).
- Example: milk → bread has support 0.50, confidence ≈ 0.667, but lift
  only ≈ 1.067 because bread is common anyway.
- Apriori prunes via downward closure: subsets of frequent itemsets are
  frequent, so infrequent items kill all their supersets.
- Watch thresholds and never read rules as causal.
