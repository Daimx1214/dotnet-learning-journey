# KV Cache

When a decoder-only language model generates text, it produces one token at a
time, and each new token attends to every previous token. Naively, that means
recomputing the key and value vectors of all earlier tokens at every step. The
KV cache avoids this waste: once a token's keys and values are computed in each
layer, they are stored in GPU memory and reused for every later step. Only the
newest token's query, key, and value are computed fresh. This turns generation
from quadratic re-work into one small step per token — at the cost of memory
that grows with sequence length and batch size.

## How It Works

During the initial prompt pass (prefill), the model processes all prompt tokens
in parallel and fills the cache with their keys and values, one pair per layer
per attention head. In each decode step, the single new token computes its own
query, key, and value; its key and value are appended to the cache, and its
query attends over the whole cached sequence. Because past keys and values
never change (causal masking guarantees earlier tokens cannot see later ones),
the cached values stay valid forever. The cache is also why serving systems care
about memory bandwidth: every decode step must stream the entire cache from GPU
memory just to produce one token.

## Worked Example

Consider a model with 32 layers, 32 attention heads, head dimension 128, stored
in fp16 (2 bytes per number):

- Per token, per layer, keys plus values hold 2 x 32 x 128 = 8,192 numbers.
- Across 32 layers that is 262,144 numbers, or 524,288 bytes = 512 KiB of cache
  for every single token.
- A 4,096-token sequence therefore needs 512 KiB x 4,096 = 2 GiB of KV cache
  for one request; a batch of 8 such requests needs 16 GiB — often more than
  the model weights themselves.
- Grouped-query attention (GQA) with only 8 KV heads cuts this by 4x, to
  0.5 GiB per 4,096-token request, which is why modern models adopt it.

```csharp
// KV cache size in bytes for one request.
static long KvCacheBytes(int layers, int kvHeads, int headDim,
                         int seqLen, int bytesPerNumber)
{
    // Factor 2: one cache for keys, one for values.
    return 2L * layers * kvHeads * headDim * seqLen * bytesPerNumber;
}

// KvCacheBytes(32, 32, 128, 4096, 2) -> 2,147,483,648 bytes = 2 GiB
// KvCacheBytes(32,  8, 128, 4096, 2) ->   536,870,912 bytes = 0.5 GiB (GQA)
```

## Complexity and Pitfalls

Cache memory is O(layers x kv_heads x head_dim x seq_len x batch) — linear in
context length, but with a large constant. Pitfalls: forgetting the cache when
sizing a GPU and running out of memory at long contexts; assuming batch size is
free when each request carries its own cache; and cache fragmentation in serving
systems, which PagedAttention (vLLM) fixes by allocating the cache in small
blocks like virtual memory pages.

## Key Takeaways

- The KV cache stores past keys/values so each decode step only computes one
  token's worth of new vectors.
- It costs 512 KiB per token in the example above — 2 GiB for a 4K context.
- GQA/MQA shrink the cache by sharing KV heads across query heads.
- In LLM serving, KV cache memory, not weights, often limits batch size and
  context length.
