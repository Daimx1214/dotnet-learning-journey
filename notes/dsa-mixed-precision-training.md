# Mixed Precision Training: fp16/bf16 Compute, fp32 Master Weights

GPUs do low-precision math much faster than fp32 — tensor cores are built for
fp16 and bf16 — and half-precision tensors take half the memory. But training
purely in fp16 is numerically fragile: small gradients underflow to zero and
small weight updates vanish next to large weights. Mixed precision training
gets both: the heavy compute runs in fp16/bf16, while a full-precision fp32
copy of the weights (the master weights) is kept for the optimizer update.

## How It Works

- **Master weights in fp32.** The optimizer (e.g. Adam) updates an fp32 copy
  of each parameter. Before each forward pass, weights are cast down to
  fp16/bf16 for the matmuls; gradients are computed in low precision and
  cast back up for the update. Tiny updates that would round to zero in fp16
  still accumulate correctly in fp32.
- **Loss scaling (fp16 only).** fp16's smallest normal number is
  2⁻¹⁴ ≈ 6.1×10⁻⁵, and many gradients are smaller than that, so they would
  flush to zero. The fix: multiply the loss by a large scale factor before
  backward, which multiplies every gradient by the same factor, then divide
  the gradients back down before the optimizer step. Dynamic loss scaling
  adjusts the factor automatically — halving it when inf/NaN appears,
  doubling it after many clean steps.
- **bf16 needs no loss scaling.** bf16 keeps fp32's 8 exponent bits (range
  up to ~3.4×10³⁸, same as fp32) and sacrifices mantissa bits instead
  (7 mantissa bits vs fp16's 10 and fp32's 23). Gradients almost never
  underflow, at the cost of coarser rounding — which master weights and
  fp32 accumulation in matmuls mostly absorb.
- Reductions and sensitive ops (softmax, layer norm, loss) are typically
  kept in fp32 even in mixed precision, since summing many values in low
  precision loses the small terms.

## Worked Example

Dynamic range first. A gradient of 1×10⁻⁵ is below fp16's smallest normal
value 2⁻¹⁴ ≈ 6.1×10⁻⁵, so stored directly in fp16 it becomes a subnormal or
zero — the learning signal is lost. With a loss scale of 1,024:

```
Scaled gradient: 1×10⁻⁵ × 1,024 = 0.01024   (comfortably inside fp16 range)
After backward, divide by 1,024 again before the optimizer step.
```

Speed: on an A100, dense fp16 tensor-core throughput is about 312 TFLOPS
versus about 19.5 TFLOPS for fp32 CUDA cores — a ratio of 312 / 19.5 =
**16×** peak. Real training speedups are smaller (memory bandwidth, non-matmul
ops, casts), but matmul-dominated transformer training captures a large share
of it.

Memory honesty check for a 7B model with Adam: master weights 4 B/param +
fp16 copy 2 + fp16 gradients 2 + Adam moments 4 + 4 = 16 B/param, so
7×10⁹ × 16 = **112 GB** — the same total as pure fp32 Adam
(4 + 4 + 4 + 4 = 16 B/param). Mixed precision's memory win is in activations
and bandwidth, not in optimizer state; the big win is compute speed.

## Code Sketch

```csharp
// One mixed-precision training step with dynamic loss scaling (fp16 path).
void TrainStep(Batch batch)
{
    // Cast master fp32 weights down for fast tensor-core matmuls.
    var weights16 = CastToFp16(_masterWeights);
    var loss = Forward(batch, weights16);          // fp32 softmax/loss inside

    // Scale the loss so small gradients survive in fp16.
    var scaledLoss = loss * _lossScale;
    var grads16 = Backward(scaledLoss);

    if (ContainsInfOrNaN(grads16))
    {
        _lossScale /= 2;                            // overflow: retry smaller
        return;                                     // skip this update
    }

    // Unscale, cast to fp32, and update the master weights.
    var grads32 = CastToFp32(grads16, divideBy: _lossScale);
    AdamStep(_masterWeights, grads32);
    _cleanSteps++;
    if (_cleanSteps > 2000) { _lossScale *= 2; _cleanSteps = 0; }
}
```

## Key Takeaways

- Mixed precision runs matmuls in fp16/bf16 for tensor-core speed while
  keeping fp32 master weights so small updates accumulate correctly.
- fp16 has a narrow range (min normal ≈ 6.1×10⁻⁵), so it needs loss scaling
  to stop small gradients underflowing to zero.
- bf16 keeps fp32's exponent range, so it needs no loss scaling; it trades
  mantissa precision instead, which is why it is now the default for LLM
  training.
- Optimizer-state memory barely changes; the wins are compute throughput,
  activation memory, and memory bandwidth.
