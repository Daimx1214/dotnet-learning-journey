# Flash Attention

Standard attention materializes the full n x n score matrix in GPU memory,
applies softmax, and multiplies by the values. For long sequences that matrix
dominates memory and, worse, forces slow round trips between the GPU's fast
on-chip SRAM and its large but slow HBM. Flash Attention (Dao et al., 2022)
computes the exact same result without ever storing the full matrix: it tiles
the computation into blocks that fit in SRAM and uses an online softmax that
updates running statistics block by block. The output is mathematically
identical to naive attention — it is an IO optimization, not an approximation.

## How It Works

Queries, keys, and values are split into row/column blocks sized to fit in
SRAM. For each block of queries, the kernel loops over blocks of keys and
values, computing a small tile of scores S = QK^T / sqrt(d), then merging that
tile into a running output. The trick is the online softmax: instead of needing
the global row maximum and sum up front, the kernel keeps a running maximum m
and running sum l per row, and rescales the partial output whenever a later
block raises the maximum. At the end, the accumulated output is divided by l.
Only the output (n x d) and two per-row statistics (m and l) are written back
to HBM, so memory traffic drops from O(n^2) to roughly O(n^2 d^2 / SRAM).

## Worked Example

Take sequence length n = 8,192 and head dimension d = 128, one attention head:

- The naive score matrix has 8,192 x 8,192 = 67,108,864 entries; in fp16 that
  is 134,217,728 bytes = 128 MiB for a single head — and it is written to and
  read from HBM several times (scores, softmax, dropout, multiply).
- Flash Attention stores no score matrix at all. Its extra state is just the
  running max and sum: 2 x 8,192 fp32 numbers = 65,536 bytes total.
- With 128 x 128 tiles, the kernel processes (8,192 / 128)^2 = 4,096 tiles,
  each fully inside SRAM, so HBM traffic is dominated by reading Q, K, V and
  writing the output once.

Same math, roughly 2,000x less intermediate memory in this example.

```csharp
// Naive attention score-matrix size vs Flash Attention's extra state.
static long NaiveScoreBytes(int seqLen, int bytesPerNumber)
    => (long)seqLen * seqLen * bytesPerNumber;

static long FlashStatsBytes(int seqLen)
    => 2L * seqLen * sizeof(float); // running max + running sum

// NaiveScoreBytes(8192, 2) -> 134,217,728 bytes (128 MiB, one head)
// FlashStatsBytes(8192)    ->      65,536 bytes
```

## Complexity and Pitfalls

Time is still O(n^2 d) — flash attention does not change the arithmetic, only
the memory traffic — but wall-clock speedups of 2-4x are typical because HBM
bandwidth, not FLOPs, was the bottleneck. Memory for the attention step drops
from O(n^2) to O(n). Pitfalls: assuming it makes attention sub-quadratic (it
does not; long-context cost still grows quadratically), and forgetting that the
backward pass recomputes tiles from the saved statistics instead of storing
activations, which trades a little compute for a lot of memory.

## Key Takeaways

- Flash Attention = exact attention, tiled into SRAM blocks with an online
  (running) softmax.
- It avoids materializing the n x n matrix: 128 MiB becomes 64 KiB of state at
  n = 8,192 in the example.
- The win is IO-aware design: fewer HBM round trips, same FLOPs.
- Quadratic time in sequence length remains — it enables longer contexts, it
  does not make them cheap.
