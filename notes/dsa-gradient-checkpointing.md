# Gradient Checkpointing: Trading Recompute for Memory

Training a neural network needs the activations from the forward pass again
during backpropagation, so frameworks normally keep every layer's activations
in GPU memory until the backward pass reaches them. For large models those
stored activations can exceed the weights themselves. Gradient checkpointing
(also called activation checkpointing) throws most activations away and
recomputes them on the fly during the backward pass, trading extra compute
for a large memory saving.

## How It Works

- The network is divided into segments. During the forward pass, only the
  **input activation of each segment** (the checkpoint) is saved; the
  intermediate activations inside the segment are discarded.
- During backpropagation, when the backward pass reaches a segment, its
  forward computation is re-run from the saved checkpoint with gradient
  tracking enabled, recreating the intermediate activations just in time.
  Gradients then flow through the segment as usual, and the recreated
  activations are freed.
- Memory: with `n` layers and checkpoints every `k` layers, you store about
  `n/k` checkpoints plus one segment's worth of activations (`k` layers)
  during recompute. Total stored activations scale as `n/k + k`, minimized at
  `k = sqrt(n)`, giving roughly `2·sqrt(n)` layers' worth instead of `n`.
- Compute: a normal training step costs roughly 1 forward + 2 backward
  (in units of forward-pass FLOPs). Checkpointing adds one extra forward,
  so the step costs about 4 instead of 3 — roughly **33% more compute**.
- The trade is usually worth it when memory is the binding constraint:
  the saved memory can go to a larger batch or a bigger model, which often
  improves throughput or quality more than the recompute costs.

## Worked Example

Take a 32-layer transformer, batch 8, sequence length 2,048, hidden size
4,096, fp16 activations. One hidden-state tensor is:

```
8 × 2,048 × 4,096 × 2 bytes = 134.2 MB
```

Suppose each layer stores about 10 such tensors' worth of activations
(attention inputs, MLP intermediates, norms, and so on — an illustrative
figure; the exact count depends on the architecture).

- No checkpointing: 32 layers × 10 × 134.2 MB ≈ **42.9 GB** of activations.
- Checkpointing with `k = sqrt(32) ≈ 6` layers per segment: about 6
  checkpoints stored (6 × 134.2 MB) plus one segment recomputed at a time
  (10 × 134.2 MB) ≈ **2.1 GB** — roughly 20× less activation memory.
- Cost: step compute goes from 3 units to 4 units, i.e. **+33%**, so if a
  step took 900 ms of pure compute it becomes about 1,200 ms — unless the
  freed 40 GB lets you raise the batch size enough to win it back.

## Code Sketch

```csharp
// Checkpointed segment: save only the input, recompute inside backward.
class CheckpointedSegment
{
    readonly Func<Tensor, Tensor> _forward;
    Tensor? _savedInput;

    public CheckpointedSegment(Func<Tensor, Tensor> forward)
        => _forward = forward;

    public Tensor Forward(Tensor x)
    {
        _savedInput = x;                 // keep ONLY the checkpoint
        using (NoGrad())                 // intermediates are not stored
            return _forward(x);
    }

    public Tensor Backward(Tensor gradOutput)
    {
        // Re-run the segment with grad tracking to rebuild activations,
        // then backprop through it immediately and free them.
        using var tape = new GradientTape();
        var y = _forward(_savedInput!);
        var gradInput = tape.Gradient(y, _savedInput!, gradOutput);
        _savedInput = null;
        return gradInput;
    }
}
```

## Key Takeaways

- Gradient checkpointing stores only segment-boundary activations and
  recomputes the rest during backpropagation.
- Optimal segment size is about `sqrt(n)` layers, cutting stored activations
  from O(n) to O(sqrt(n)) — often an order of magnitude in practice.
- The price is roughly one extra forward pass per step, about 33% more
  compute than the standard 1-forward + 2-backward budget.
- Use it when activation memory limits your batch size or model size; skip
  it when memory is plentiful and compute is the bottleneck.
