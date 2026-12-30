# Continuous Batching for LLM Serving

Serving an LLM to many users means generating tokens for many
requests at once on one GPU. Batching groups requests so each GPU
step produces one token for every request in the batch. The question
is how the batch is managed as requests finish at different times —
and that choice, static vs continuous batching, dominates throughput
and latency.

## How It Works

- **Static batching**: a fixed set of requests starts together and
  the batch runs until the *longest* sequence finishes. Requests
  that finish early leave idle slots; new requests wait for the
  whole batch to drain before starting. Simple, but wasteful when
  sequence lengths vary — which they always do.
- **Continuous batching** (iteration-level scheduling): after every
  single token step, finished requests leave the batch and waiting
  requests immediately take their slots. The batch composition
  changes every iteration, so slots are almost never idle while work
  is queued.
- Why it matters: decode is memory-bandwidth bound, so adding more
  sequences to a step costs little extra time but produces more
  tokens. Keeping the batch full is nearly free throughput.
- Trade-offs: continuous batching needs a scheduler that tracks
  per-request state (KV cache blocks, lengths) and admits new
  requests without blowing memory; a newly admitted request also
  pays a prefill cost that can briefly slow the running batch.
  Systems like vLLM pair continuous batching with paged KV-cache
  management to make admission cheap and safe.

## Worked Example

Four requests need 10, 50, 20, and 100 decode steps. Useful work is
`10 + 50 + 20 + 100 = 180` slot-steps.

Static batching runs all 4 slots for the longest sequence, 100
steps:

```text
slot-steps offered = 4 × 100 = 400
utilisation        = 180 / 400 = 0.45  (45%)
idle slot-steps    = 400 − 180 = 220
```

The first request, done at step 10, still waits until step 100 to
leave the batch. With continuous batching and more requests queued
to fill freed slots, the same 180 slot-steps of work take about
`ceil(180 / 4) = 45` steps at full utilisation — the batch finishes
its work in 45 steps instead of 100, a `100 / 45 ≈ 2.22×` improvement
in step efficiency, and each request returns as soon as it finishes.

## Code Sketch

```csharp
// Iteration-level scheduling: refill slots every step.
while (running.Count > 0 || waiting.Count > 0)
{
    // Admit new requests into free slots before the step.
    while (running.Count < maxBatch && waiting.Count > 0)
        running.Add(waiting.Dequeue());

    var tokens = Model.DecodeStep(running);   // one token per request

    // Finished requests leave immediately; slots refill next step.
    running.RemoveAll(r => r.IsFinished(tokens));
}
```

## Key Takeaways

- Static batching wastes slots on finished requests and makes new
  requests wait for the longest sequence.
- Continuous batching reschedules every iteration: finished
  requests leave, waiting ones join, slots stay full.
- Because decode is bandwidth-bound, a full batch is almost free
  throughput — utilisation is the metric to watch.
- It needs careful KV-cache/memory management, which is why modern
  serving stacks build both together.
