# PagedAttention: KV Cache in Fixed-Size Blocks

During LLM inference, every generated token needs the keys and values of all
previous tokens, so the server keeps a KV cache per sequence. The naive way to
store it is one big contiguous buffer sized for the maximum sequence length,
reserved up front. That wastes most of the GPU memory, because most sequences
are far shorter than the maximum. PagedAttention, introduced by the vLLM
serving system, borrows the idea of virtual memory paging from operating
systems: the KV cache is chopped into fixed-size blocks that can live anywhere
in GPU memory, and a per-sequence block table maps logical positions to
physical blocks.

## How It Works

- The KV cache memory is divided into blocks, each holding the keys and
  values for a fixed number of tokens (16 tokens per block is a common
  choice).
- Each sequence owns a **block table**: an ordered list of physical block IDs.
  Logical block 0 of the sequence might be physical block 57, logical block 1
  might be physical block 12, and so on. The attention kernel reads the block
  table and gathers K/V from wherever the blocks actually are.
- Blocks are allocated **on demand**. A new block is taken from the free pool
  only when the current last block fills up, so a sequence uses memory
  proportional to its real length, not its maximum possible length.
- Because blocks are fixed-size, there is no external fragmentation: any free
  block fits any sequence. The only waste is internal fragmentation inside
  the last, partially filled block — at most `block_size - 1` tokens.
- Blocks can be **shared** between sequences with a reference count. When
  several sampled continuations branch off the same prompt (beam search,
  parallel sampling), they point at the same physical blocks for the shared
  prefix. If one sequence needs to write into a shared block, the system does
  **copy-on-write**: it copies that one block, decrements the old block's
  reference count, and writes into the private copy.

## Worked Example

Take a model with 32 layers, 8 KV heads, head dimension 128, stored in fp16
(2 bytes). The KV cache cost of one token is:

```
2 (K and V) × 32 layers × 8 heads × 128 dim × 2 bytes = 131,072 bytes = 128 KiB per token
```

Now serve a sequence that ends up 350 tokens long, with a maximum length of
2,048 tokens and a block size of 16:

- Naive preallocation: reserve 2,048 tokens × 128 KiB = **268.4 MB**, of
  which 2,048 − 350 = 1,698 token slots (82.9%) sit empty.
- PagedAttention: ceil(350 / 16) = 22 blocks = 352 token slots, so
  352 × 128 KiB = **46.1 MB**, with only 2 wasted slots (0.6%).

With a 20 GiB KV-cache budget on the GPU, that is the difference between
fitting `20 GiB / 268.4 MB ≈ 80` sequences and `20 GiB / 46.1 MB ≈ 465`
sequences concurrently. More concurrent sequences means larger batches, and
larger batches are what make GPU inference throughput go up.

## Code Sketch

```csharp
// Simplified block table: logical block index -> physical block id
class PagedKvCache
{
    const int BlockSize = 16;
    readonly Queue<int> _freeBlocks;
    readonly Dictionary<int, List<int>> _blockTables = new();
    readonly Dictionary<int, int> _refCounts = new();

    public void AppendToken(int seqId, int currentLength)
    {
        var table = _blockTables[seqId];
        if (currentLength % BlockSize == 0)          // last block full
        {
            int block = _freeBlocks.Dequeue();       // allocate on demand
            table.Add(block);
            _refCounts[block] = 1;
        }
        // else: write into the existing last block, no allocation
    }

    public int CopyOnWrite(int seqId, int logicalBlock)
    {
        var table = _blockTables[seqId];
        int old = table[logicalBlock];
        if (_refCounts[old] == 1) return old;        // already private
        int copy = _freeBlocks.Dequeue();
        CopyBlockContents(old, copy);
        _refCounts[old]--;
        _refCounts[copy] = 1;
        table[logicalBlock] = copy;
        return copy;
    }
}
```

## Key Takeaways

- PagedAttention treats KV cache like OS virtual memory: fixed-size blocks,
  a block table per sequence, allocation on demand.
- Waste drops from "everything up to max length" to at most one partial
  block per sequence, which lets many more sequences run concurrently.
- Reference-counted block sharing plus copy-on-write makes branching
  (beam search, parallel sampling, shared prompts) almost free in memory.
- The attention kernel must gather K/V through the block table, so the
  kernel is slightly more complex — a small compute cost for a large
  memory win.
