# Focal Loss

Focal loss is a modification of cross-entropy designed for heavily imbalanced classification, introduced for dense object detection. In a detector, an image yields tens of thousands of candidate locations and almost all of them are easy background. Under plain cross-entropy, the sheer number of easy examples drowns out the rare, hard foreground examples, even though each easy example individually has a small loss. Focal loss down-weights examples the model already gets right, so training focuses on the hard ones.

## How It Works

- Let `p_t` be the probability the model assigns to the true class (for binary problems, `p` if the label is 1 and `1 - p` if the label is 0).
- Plain cross-entropy is `CE = -log(p_t)`.
- Focal loss multiplies it by a modulating factor: `FL = -(1 - p_t)^gamma * log(p_t)`, where `gamma >= 0` is a focusing parameter, commonly `gamma = 2`.
- When `p_t` is near 1 (easy, correct), `(1 - p_t)^gamma` is near 0 and the example contributes almost nothing.
- When `p_t` is small (hard or wrong), the factor is near 1 and the loss is close to ordinary cross-entropy.
- An optional class weight `alpha` can also multiply the loss to balance positive and negative classes, but the focusing factor is the core idea.
- With `gamma = 0`, focal loss reduces exactly to cross-entropy.

## Worked Example

Use `gamma = 2` and compare an easy example with a hard one.

Easy example, `p_t = 0.9`:

- Cross-entropy: `-log(0.9) = 0.1054`.
- Modulating factor: `(1 - 0.9)^2 = 0.01`.
- Focal loss: `0.01 * 0.1054 = 0.0011`, one hundredth of the cross-entropy.

Hard example, `p_t = 0.1`:

- Cross-entropy: `-log(0.1) = 2.3026`.
- Modulating factor: `(1 - 0.1)^2 = 0.81`.
- Focal loss: `0.81 * 2.3026 = 1.8651`, still 81% of the cross-entropy.

For reference, at `p_t = 0.5` the factor is `0.25`, so focal loss is `0.25 * 0.6931 = 0.1733`. The pattern is the point: easy examples are suppressed by orders of magnitude while hard examples keep most of their gradient signal, so a flood of easy background locations no longer dominates the total loss.

## Code Sketch

```csharp
// Focal loss for one example; pT = probability of the true class.
double FocalLoss(double pT, double gamma = 2.0)
{
    double crossEntropy = -Math.Log(pT);
    double factor = Math.Pow(1.0 - pT, gamma);
    return factor * crossEntropy;
}

Console.WriteLine(FocalLoss(0.9).ToString("F4")); // 0.0011
Console.WriteLine(FocalLoss(0.5).ToString("F4")); // 0.1733
Console.WriteLine(FocalLoss(0.1).ToString("F4")); // 1.8651
```

In a detector this is computed per anchor location and averaged (often normalised by the number of positive anchors), which keeps the loss scale stable across images with different object counts.

## Key Takeaways

- Focal loss exists because easy examples, in huge numbers, can overwhelm rare hard examples under cross-entropy.
- The factor `(1 - p_t)^gamma` suppresses well-classified examples while barely touching hard ones.
- `gamma = 2` is the standard starting point; `gamma = 0` recovers plain cross-entropy.
- It helps most under extreme class imbalance, such as dense detection; balanced problems may gain little.
