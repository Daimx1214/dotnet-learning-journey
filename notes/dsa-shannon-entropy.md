# Shannon Entropy

Shannon entropy measures the average uncertainty of a random variable, or
equivalently the average number of yes/no questions needed to pin down its
value. Claude Shannon introduced it in 1948 as the foundation of information
theory, and it now underpins data compression, decision trees (information
gain), password strength estimates, and the cross-entropy loss used to train
classifiers. A predictable variable has low entropy; a variable spread evenly
over many outcomes has high entropy.

## How It Works

For outcomes with probabilities p₁, …, pₙ, entropy is
H = -Σ pᵢ · log₂ pᵢ, measured in bits when the logarithm is base 2 (nats with
base e). Each term weights the "surprisal" -log₂ pᵢ of an outcome by how often
it occurs: rare outcomes are very surprising but contribute little on average.
Entropy is maximized by the uniform distribution, giving log₂ n bits for n
outcomes, and is zero when one outcome is certain. It also bounds compression:
no lossless code can average fewer than H bits per symbol, and good codes
(Huffman, arithmetic coding) come close. Terms with pᵢ = 0 contribute 0, by
the limit of p log p as p → 0.

## Worked Example

A fair coin has p = [0.5, 0.5], so H = -(0.5·(-1) + 0.5·(-1)) = 1 bit: one
yes/no question settles it. A biased coin with p = [0.9, 0.1] gives
H = -(0.9·log₂ 0.9 + 0.1·log₂ 0.1) ≈ 0.469 bits. You usually guess heads and
are usually right, so the average information per flip is under half a bit.
Now take four outcomes with p = [0.5, 0.25, 0.125, 0.125]:
H = 0.5·1 + 0.25·2 + 0.125·3 + 0.125·3 = 0.5 + 0.5 + 0.375 + 0.375
= 1.75 bits. A Huffman code assigning codewords of length 1, 2, 3, 3 to these
outcomes averages exactly 1.75 bits per symbol, hitting the entropy bound.
The uniform distribution over four outcomes would give the maximum,
log₂ 4 = 2 bits.

```csharp
// Shannon entropy in bits. Zero probabilities contribute nothing.
static double Entropy(IEnumerable<double> probabilities)
{
    double h = 0;
    foreach (double p in probabilities)
        if (p > 0)
            h -= p * Math.Log2(p);
    return h;
}
// Entropy([0.5, 0.5]) == 1.0
// Entropy([0.9, 0.1]) ≈ 0.469
// Entropy([0.5, 0.25, 0.125, 0.125]) == 1.75
```

## Complexity and Pitfalls

Computing entropy from a probability list is O(n); estimating it from data
means counting frequencies first, also O(n). The main pitfall is estimation
bias: plug-in entropy from a small sample systematically underestimates the
true value, because unseen outcomes get probability zero. Smoothing or bias
corrections (such as Miller-Madow) help. Also keep units straight: bits versus
nats differ by a factor of ln 2, and mixing them silently corrupts downstream
formulas. Finally, entropy describes the distribution, not any single outcome;
a single flip carries surprisal, only the average is entropy.

## Key Takeaways

- Entropy H = -Σ pᵢ log₂ pᵢ is the average uncertainty, in bits, and the
  floor for lossless compression.
- Fair coin: 1 bit. Biased [0.9, 0.1] coin: ≈ 0.469 bits. The distribution
  [0.5, 0.25, 0.125, 0.125]: exactly 1.75 bits.
- Uniform distributions maximize entropy at log₂ n; certainty gives 0.
- Sample-based estimates are biased low, so smooth or correct when data is
  scarce.
