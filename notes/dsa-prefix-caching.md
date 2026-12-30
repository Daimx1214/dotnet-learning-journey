# Prefix Caching: Reusing KV Cache for Shared Prompt Prefixes

In real LLM serving, prompts overlap a lot. Every request to a chatbot starts
with the same system prompt; every few-shot request repeats the same examples;
multi-turn chats resend the whole conversation history each time. Without
caching, the server recomputes the KV cache for those identical tokens on
every request during prefill. Prefix caching stores the KV blocks computed for
a token sequence and reuses them when a new request starts with the same
tokens, so prefill only processes the part of the prompt that is actually new.

## How It Works

- The cache is keyed by token content. A common structure is a **radix tree**
  (trie): each node represents a chunk of tokens (often one KV block's worth)
  and points to the physical KV blocks holding their keys and values.
- When a request arrives, the server walks the tree matching the prompt's
  tokens from the start. The longest matching prefix is a cache hit: those KV
  blocks are reused directly (reference count incremented, as in
  PagedAttention-style block sharing), and prefill runs only on the remaining
  unmatched suffix.
- After prefill, the newly computed blocks are inserted into the tree so
  future requests can match against them.
- Memory is finite, so blocks are evicted with an LRU policy when space is
  needed. Evicting a leaf node frees its blocks; shared internal nodes stay
  as long as some longer cached sequence still passes through them.
- Matching works on exact token IDs, so even a one-token difference early in
  the prompt (a timestamp, a user name injected into the system prompt)
  breaks the match for everything after it. Prompt layout matters: put the
  shared, static part first and the per-request part last.

## Worked Example

Suppose every request has a 2,000-token prompt: a 1,500-token shared system
prompt plus 500 unique tokens. Assume prefill processes tokens at a cost of
0.05 ms per token (an illustrative rate; the ratios are what matter).

- No cache: prefill = 2,000 × 0.05 ms = **100 ms** time-to-first-token.
- Full prefix hit: prefill = 500 × 0.05 ms = **25 ms**, a 75% reduction
  (1,500 / 2,000 = 0.75 of the work skipped).

Across 100 requests with a 90% hit rate on the shared prefix:

```
No cache:    100 × 2,000                       = 200,000 tokens prefilled
With cache:  100 × (0.9 × 500 + 0.1 × 2,000)   =  65,000 tokens prefilled
Saved:       1 − 65,000 / 200,000              =  67.5% of prefill compute
```

Note the hit rate multiplies the benefit: at 90% hits you keep most of the
win, but if prompts rarely share prefixes, the cache mostly holds dead blocks
and the saved compute tends toward zero.

## Code Sketch

```csharp
// Radix-tree node: a chunk of tokens -> the KV blocks computed for them
class RadixNode
{
    public int[] Tokens = Array.Empty<int>();
    public int[] KvBlockIds = Array.Empty<int>();
    public Dictionary<int, RadixNode> Children = new(); // keyed by first token
    public DateTime LastUsed;
}

class PrefixCache
{
    readonly RadixNode _root = new();

    // Returns how many leading prompt tokens are already cached,
    // and the KV blocks to reuse for them.
    public (int MatchedTokens, List<int> Blocks) Match(int[] prompt)
    {
        var node = _root;
        var blocks = new List<int>();
        int matched = 0;
        while (node.Children.TryGetValue(prompt[matched], out var child))
        {
            int common = CommonPrefixLength(child.Tokens, prompt, matched);
            if (common < child.Tokens.Length) break; // partial chunk: no reuse
            matched += common;
            blocks.AddRange(child.KvBlockIds);
            child.LastUsed = DateTime.UtcNow;        // LRU touch
            node = child;
            if (matched >= prompt.Length) break;
        }
        return (matched, blocks); // prefill only prompt[matched..]
    }
}
```

## Key Takeaways

- Prefix caching skips prefill for prompt tokens whose KV blocks are already
  computed, cutting both time-to-first-token and total prefill compute.
- A radix tree over token chunks gives longest-prefix matching and natural
  sharing of common beginnings between many cached sequences.
- The benefit scales with hit rate and shared-prefix length; unique prompts
  gain nothing, so design prompts with the static part first.
- Cached blocks compete with live sequences for GPU memory, so LRU eviction
  policy decides how much of the theoretical win you actually keep.
