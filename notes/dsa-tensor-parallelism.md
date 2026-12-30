# Tensor Parallelism: Splitting Weight Matrices Across GPUs

A single GPU may not have enough memory for a large model's weights, and even
when it does, one GPU's compute may be too slow. Tensor parallelism (TP)
splits the weight matrices *inside* each layer across several GPUs, so every
GPU computes part of every layer for the same tokens. It is the standard way
to serve or train models too big for one device, popularized by Megatron-LM.

## How It Works

- In a transformer MLP block, the first linear layer's weight is split
  **column-wise**: each GPU holds a slice of the output neurons and computes
  its slice of the hidden activations independently, no communication needed.
- The second linear layer is split **row-wise** to match: each GPU multiplies
  its slice of the activations by its slice of the weight, producing a
  partial sum of the full output. An **all-reduce** then sums the partial
  results across GPUs so every GPU ends up with the complete output.
- Attention is split by heads: each GPU owns a subset of the attention heads
  for Q, K, V and the corresponding rows of the output projection, followed
  by the same all-reduce.
- That means **two all-reduces per transformer layer** (one after attention,
  one after the MLP), on the critical path of every forward pass. TP therefore
  demands a fast interconnect (NVLink within a node); over slow links the
  communication eats the compute gain.
- TP degree is usually kept within one node (2, 4, or 8 GPUs) for exactly
  that reason, and combined with pipeline or data parallelism across nodes.

## Worked Example

A 7B-parameter model in fp16 needs 7×10⁹ × 2 bytes = **14 GB** of weights.
With TP = 4, each GPU stores 14 / 4 = **3.5 GB** of weights, leaving much
more room for KV cache.

Now the communication cost. Take hidden size 4,096, a batch of 1,024 tokens,
fp16 activations, 32 layers:

```
One all-reduce message: 1,024 tokens × 4,096 hidden × 2 bytes = 8.39 MB
Ring all-reduce traffic per GPU at TP=4: 2 × (4−1)/4 × 8.39 MB = 12.58 MB
Per forward pass: 2 all-reduces/layer × 32 layers × 12.58 MB   = 0.805 GB per GPU
```

At an effective NVLink bandwidth of 300 GB/s that traffic takes
0.805 / 300 ≈ **2.7 ms** per forward pass. Over PCIe at ~25 GB/s it takes
0.805 / 25 ≈ **32 ms** — more than 10× longer, easily wiping out the benefit
of splitting the compute four ways. Same model, same split: the interconnect
decides whether TP helps or hurts.

## Code Sketch

```csharp
// Column-parallel then row-parallel MLP, TP degree = worldSize.
// Each rank holds 1/worldSize of the neurons.
float[,] MlpForward(float[,] x, float[,] w1Shard, float[,] w2Shard, int rank)
{
    // w1 shard: [hidden, intermediate / worldSize] — no communication
    var h = MatMul(x, w1Shard);
    h = Gelu(h);

    // w2 shard: [intermediate / worldSize, hidden] — partial sums only
    var partial = MatMul(h, w2Shard);

    // Sum partials across all ranks; everyone gets the full output.
    return AllReduceSum(partial);
}

// Attention is the same pattern: shard by heads, all-reduce the output.
// Total: 2 all-reduces per layer, every layer, every forward pass.
```

## Key Takeaways

- Tensor parallelism shards each layer's matrices (column-parallel in,
  row-parallel out) so all GPUs work on the same tokens simultaneously.
- It costs two all-reduces per layer on the critical path, so it only pays
  off on fast interconnects like NVLink, typically inside one node.
- The win is twofold: weights per GPU shrink by the TP degree (more room
  for KV cache or bigger batches) and per-layer compute is shared.
- If the model already fits comfortably on one GPU and latency is fine, TP
  adds communication without buying anything — measure before splitting.
