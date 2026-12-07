# External Sorting

Quicksort and mergesort assume the data fits in RAM. When the file
is bigger than memory, the algorithm has to change: the cost model
is no longer comparisons but **disk passes** — every byte read from
and written to disk. External merge sort is the standard answer, and
it is what databases and `sort` utilities actually run.

## Phase 1: Make Sorted Runs

Read the file in memory-sized chunks, sort each chunk in RAM, and
write it back as a sorted **run**. If the file is 1 GB and memory
holds 100 MB, that produces 1 GB / 100 MB = **10 runs** of 100 MB
each. This phase reads 1 GB and writes 1 GB.

## Phase 2: K-Way Merge

Merge the runs into one sorted file. A **k-way merge** reads the
next smallest element from `k` runs using a min-heap: repeatedly pop
the heap's minimum, write it to the output, and refill the heap from
the run that element came from. With 100 MB of memory and 10 runs,
each run gets a ~10 MB input buffer, so all 10 runs merge in a
single pass — fan-in `k = 10`, `log₁₀(10) = 1` merge pass.

```csharp
// Merge k sorted runs using a min-heap keyed by the next element of each run.
static void MergeRuns(string[] runFiles, string outputFile)
{
    var readers = runFiles.Select(f => new StreamReader(f)).ToArray();
    var heap = new PriorityQueue<(int Value, int Run), int>();

    for (int i = 0; i < readers.Length; i++)
        if (int.TryParse(readers[i].ReadLine(), out int v))
            heap.Enqueue((v, i), v);

    using var writer = new StreamWriter(outputFile);
    while (heap.Count > 0)
    {
        var (value, run) = heap.Dequeue();
        writer.WriteLine(value);
        if (int.TryParse(readers[run].ReadLine(), out int next))
            heap.Enqueue((next, run), next);
    }
}
```

## Counting Passes and I/O

The number of merge passes is `ceil(log_k(number of runs))`, where
`k` is the merge fan-in (how many runs fit in memory at once).

**Example A — 1 GB file, 100 MB memory:**
runs = 1,000 MB / 100 MB = 10; fan-in k = 10 → merge passes =
log₁₀(10) = **1**. Total passes over the data: 1 (make runs) + 1
(merge) = **2**. Total I/O: 2 reads + 2 writes of 1 GB = **4 GB**.

**Example B — 1 GB file, only 10 MB memory:**
runs = 1,000 MB / 10 MB = **100**; fan-in k = 10 (ten 1 MB buffers)
→ merge passes = ceil(log₁₀(100)) = **2** (10 runs → 10 merged
runs → 1 file). Total passes: 1 + 2 = **3**. Total I/O: 3 reads +
3 writes of 1 GB = **6 GB**.

Shrinking memory 10x cost only one extra pass — that logarithmic
dependence is why external sort scales. The merge heap itself is
tiny (one element per run), so almost all memory goes to buffers.

## Replacement Selection: Longer Runs for Free

Instead of sorting fixed-size chunks, **replacement selection** keeps
a min-heap of memory-sized elements, repeatedly outputs the heap
minimum, and refills it from the input. An incoming element smaller
than the last output cannot go into the current run (it would break
sortedness), so it waits for the next run. On random data this
produces runs averaging **2x memory size** — a 100 MB memory makes
~200 MB runs, halving the run count — and on already-sorted input it
produces a single run and the merge phase disappears entirely.

## Practical Notes

- **Buffer sizing matters:** too-small buffers turn the merge into
  many tiny reads; a good rule is one buffer per run plus one
  output buffer, each at least a few KB.
- **SSD vs HDD:** on spinning disks, sequential access is king, so
  large buffers and few passes win; on SSDs, random reads are
  cheaper and the fan-in can be larger.
- **Polyphase merge** uses fewer files by merging unevenly across
  tapes/files, but with cheap disk space the simple balanced merge
  above is what most code does.
- **Stability:** external merge sort is stable if each run sort is
  stable and ties break by run order — relevant when sorting records
  by a key while preserving input order.

## Key Takeaways

- External sort = sort memory-sized chunks into runs, then k-way
  merge the runs with a min-heap; the cost is disk passes, not
  comparisons.
- 1 GB file, 100 MB memory → 10 runs, 1 merge pass, 2 total passes,
  4 GB of I/O.
- 1 GB file, 10 MB memory → 100 runs, 2 merge passes, 3 total
  passes, 6 GB of I/O — passes grow only logarithmically with
  shrinking memory.
- Replacement selection makes runs ~2x memory size on random data
  and a single run on sorted input.
- Merge fan-in is limited by buffer memory: one input buffer per
  run plus one output buffer.
