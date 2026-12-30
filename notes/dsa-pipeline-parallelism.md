# Pipeline Parallelism: Splitting Layers Into Stages

Pipeline parallelism takes the opposite cut from tensor parallelism: instead
of splitting each layer, it splits the *stack* of layers. GPU 0 holds layers
1–8, GPU 1 holds layers 9–16, and so on. A batch flows through the stages like
an assembly line. The catch is that a naive assembly line leaves most GPUs
idle most of the time, so the batch is chopped into micro-batches to keep
every stage busy.

## How It Works

- The model is partitioned into `p` **stages**, each on its own device,
  holding a contiguous range of layers. Stage boundaries pass activations
  forward and gradients backward — only boundary tensors cross devices, so
  communication volume is small compared with tensor parallelism, and
  pipeline parallelism works across nodes over slower links.
- The batch is split into `m` **micro-batches**. While stage 2 works on
  micro-batch 1, stage 1 can already start micro-batch 2, and so on.
- The pipeline still has a fill and drain phase: at the start, later stages
  wait for the first micro-batch to arrive; at the end, early stages finish
  and sit idle. This idle time is the **bubble**.
- With equal stage times, the bubble fraction of total time is
  `(p − 1) / (m + p − 1)`. More micro-batches shrink the bubble but make
  each micro-batch smaller (less efficient kernels, more activation memory
  held for in-flight micro-batches), so `m` is a trade-off, not a free dial.
- Schedules like GPipe (all forwards, then all backwards) and 1F1B
  (interleaving one forward, one backward) differ in how much activation
  memory they hold; 1F1B bounds it, which matters for large models.

## Worked Example

Take `p = 4` stages, each stage taking 10 ms per micro-batch.

- With `m = 4` micro-batches: bubble = (4 − 1) / (4 + 4 − 1) = 3/7 ≈
  **42.9%** of the time is idle. Utilization is only 57.1%.
- With `m = 16`: bubble = 3 / (16 + 3) = 3/19 ≈ **15.8%**. Total time is
  (m + p − 1) × 10 ms = 19 × 10 = **190 ms**, versus the ideal
  m × 10 = 160 ms if there were no fill/drain — 30 ms of bubble.
- With `m = 64`: bubble = 3 / 67 ≈ **4.5%**, utilization 95.5%.
- Scaling stages hurts: `p = 8`, `m = 32` gives bubble = 7 / 39 ≈ **17.9%**,
  worse than p = 4 with half the micro-batches.

Rule of thumb from the formula: you want `m` several times larger than `p`
before the bubble becomes a minor cost.

## Code Sketch

```csharp
// GPipe-style schedule sketch for one pipeline stage.
// Stage s receives activations from stage s-1, sends to stage s+1.
void RunStage(int stage, int p, int m, MicroBatch[] microBatches)
{
    var savedActivations = new Queue<Activations>();

    // Forward pass for every micro-batch, in order.
    for (int i = 0; i < m; i++)
    {
        var input = stage == 0
            ? microBatches[i].Input
            : ReceiveFrom(stage - 1);          // waits during pipeline fill
        var (output, acts) = ForwardLayers(input);
        savedActivations.Enqueue(acts);        // kept for backward
        if (stage < p - 1) SendTo(stage + 1, output);
    }

    // Backward pass in the same order, freeing activations as we go.
    for (int i = 0; i < m; i++)
    {
        var gradOut = stage == p - 1
            ? LossGradient(microBatches[i])
            : ReceiveFrom(stage + 1);
        var gradIn = BackwardLayers(gradOut, savedActivations.Dequeue());
        if (stage > 0) SendTo(stage - 1, gradIn);
    }
}
```

## Key Takeaways

- Pipeline parallelism assigns contiguous layer ranges to devices; only
  boundary activations and gradients cross devices, so it tolerates slower
  interconnects than tensor parallelism.
- Micro-batches keep stages busy; the idle bubble fraction is
  `(p − 1) / (m + p − 1)`, so keep `m` well above `p`.
- Bigger `m` shrinks the bubble but costs activation memory and kernel
  efficiency — schedules like 1F1B exist to bound the memory side.
- In practice it is combined with tensor parallelism inside a node and data
  parallelism across replicas (3D parallelism).
