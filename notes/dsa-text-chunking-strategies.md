# Text Chunking Strategies for RAG

Chunking decides what units of text get embedded and retrieved in a
RAG system, and it quietly caps answer quality: a chunk too large
dilutes its embedding with unrelated topics, a chunk too small loses
the context that makes it meaningful. There is no universal best
size — the right strategy depends on document structure and the
questions users ask — but the trade-offs are predictable.

## How It Works

**Fixed-size chunking** cuts every N tokens, usually with overlap so
facts straddling a boundary survive in at least one chunk.
**Recursive chunking** splits on natural separators first
(paragraphs, then sentences, then words) until pieces fit the size
budget, preserving structure where possible. **Semantic chunking**
embeds sentences and cuts where similarity between neighbours drops,
so each chunk is one topic. **Structure-aware chunking** respects
headings, tables, and code blocks, and can attach the heading path as
metadata. A common refinement is parent-child retrieval: embed small
chunks for precise matching, but return the larger parent section to
the LLM for context.

## Worked Example

A 10,000-token document, chunk size 512 tokens, overlap 64:

- Stride between chunk starts = 512 - 64 = 448 tokens.
- Chunks needed = ceil((10,000 - 512)/448) + 1 = ceil(21.18) + 1
  = 22 + 1 = 23 chunks.
- Without overlap: ceil(10,000/512) = 20 chunks (19 full chunks cover
  9728 tokens, one more for the remaining 272).

So 64 tokens of overlap costs 3 extra chunks (15% more embeddings
and storage) in exchange for boundary insurance. Doubling overlap to
128 would push the stride to 384 and the count to
ceil(9488/384) + 1 = 26 chunks — overlap is not free.

```csharp
// Number of fixed-size chunks with overlap for a document.
static int ChunkCount(int docTokens, int chunkSize, int overlap)
{
    if (docTokens <= chunkSize) return 1;
    int stride = chunkSize - overlap;
    return (int)Math.Ceiling((docTokens - chunkSize) / (double)stride) + 1;
}

// ChunkCount(10_000, 512, 64) == 23; ChunkCount(10_000, 512, 0) == 20
```

## Complexity and Pitfalls

Chunking itself is cheap; the cost is downstream — more chunks mean
more embedding calls, a bigger index, and more near-duplicates
competing in top-k. Pitfalls: splitting tables or code mid-structure;
chunks that lose their heading context ("it costs $50" — what does?);
overlap so large that retrieved chunks are near-identical copies;
evaluating chunk size by vibes instead of measuring retrieval recall
on real questions; and one strategy for every document type, when
FAQs, manuals, and contracts chunk very differently.

## Key Takeaways

- Fixed, recursive, semantic, and structure-aware chunking trade
  simplicity against topic coherence.
- 10,000 tokens at 512/64 overlap = 23 chunks vs 20 without overlap;
  overlap costs storage but saves boundary facts.
- Embed small for matching, return larger parents for context.
- Tune chunking by measured retrieval recall, not by guesswork.
