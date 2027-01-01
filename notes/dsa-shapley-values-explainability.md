# Shapley Values for Model Explainability

Shapley values, borrowed from cooperative game theory, explain a single model prediction by fairly dividing the difference between the prediction and a baseline among the input features. Each feature is credited with its average marginal contribution across every possible order in which features could be "added" to the model. SHAP is the popular implementation family that makes this computation practical for tree models and other predictors.

## How It Works

- Treat features as players in a game whose payout v(S) is the model's expected output when only the features in set S are known (others marginalized over background data).
- For one feature, consider every ordering of all features; when the feature joins, record how much v increases.
- The Shapley value is the average of those marginal contributions over all orderings (equivalently, a weighted average over all subsets).
- Efficiency: the Shapley values sum exactly to v(all features) - v(no features), so the explanation fully accounts for the prediction gap.
- Symmetry and dummy axioms: interchangeable features get equal credit, and a feature that never changes the output gets zero.
- Exact computation needs 2^n subsets, so practical methods approximate: Kernel SHAP samples subsets, Tree SHAP exploits tree structure for exact fast values.
- Global importance comes from averaging absolute Shapley values over many predictions, but the values themselves are local, per-prediction explanations.

## Worked Example

Suppose a model has three features A, B, C with subset values v(empty) = 0, v(A) = 10, v(B) = 20, v(C) = 30, v(AB) = 40, v(AC) = 50, v(BC) = 60, and v(ABC) = 90. Averaging marginal contributions over all 6 orderings gives Shapley values A = 20, B = 30, C = 40. Check efficiency: 20 + 30 + 40 = 90 = v(ABC) - v(empty), so the full prediction gap is explained with nothing left over. Note C alone is worth 30 but earns 40 here, because it adds extra value when combined with the others; Shapley credit captures those interactions instead of ignoring them.

## Code Sketch

```csharp
// Exact Shapley values by enumerating all permutations (small n only)
double[] Shapley(int n, Func<HashSet<int>, double> v)
{
    var phi = new double[n];
    var perms = Permutations(Enumerable.Range(0, n).ToArray());
    foreach (var perm in perms)
    {
        var seen = new HashSet<int>();
        foreach (int player in perm)
        {
            double before = v(seen);
            seen.Add(player);
            phi[player] += v(seen) - before;
        }
    }
    for (int i = 0; i < n; i++) phi[i] /= perms.Count;
    return phi; // example above: [20, 30, 40], summing to 90
}
```

- Correlated features split credit in ways that can mislead: a duplicated feature halves the apparent importance of the original, even though the underlying signal is unchanged.
- Shapley values explain the model, not the world; a feature can receive large credit because the model leans on a proxy, which is a finding about the model, not proof of causation.

## Key Takeaways

- Shapley values divide prediction-minus-baseline among features by average marginal contribution.
- The sum of values exactly equals the explained gap, which makes audits and waterfall plots honest.
- Exact computation is exponential; SHAP variants approximate or exploit model structure.
- Interpretations must respect correlation and the model-versus-causation distinction.
