# Interval Partitioning: Minimum Rooms with a Min-Heap

Interval partitioning asks: given intervals (meetings, classes, jobs),
what is the smallest number of rooms/resources so that no room holds two
overlapping intervals? It is a classic greedy problem, and the answer
equals the maximum number of intervals overlapping at any single point.

## The algorithm

1. Sort intervals by **start time**.
2. Keep a min-heap of the **end times** of rooms currently in use.
3. For each interval in order: if the earliest-ending room is free
   (heap minimum <= this start), reuse it — pop that end time. Either
   way, push this interval's end time.
4. The heap size at the end (its maximum size) is the room count.

Sorting dominates the cost: `O(n log n)` time, `O(n)` space for the heap.

## Worked example

Intervals: `(0,30), (5,10), (15,20), (25,35), (10,15)`.
Sorted by start: `(0,30), (5,10), (10,15), (15,20), (25,35)`.

```text
(0,30):  heap empty          -> new room      heap = [30]
(5,10):  min 30 > 5, busy    -> new room      heap = [10, 30]
(10,15): min 10 <= 10, free  -> reuse room    heap = [15, 30]
(15,20): min 15 <= 15, free  -> reuse room    heap = [20, 30]
(25,35): min 20 <= 25, free  -> reuse room    heap = [30, 35]
Maximum heap size = 2  ->  answer: 2 rooms
```

Verify by overlap counting: at time 7, intervals `(0,30)` and `(5,10)`
overlap (2). At time 12, `(0,30)` and `(10,15)` overlap (2). At time 27,
`(0,30)` and `(25,35)` overlap (2). No point has 3 overlapping, so 2
rooms are both necessary and sufficient. Note the boundary rule used
here: an interval ending at 10 and another starting at 10 can share a
room (`<=`). If your problem treats touching as overlapping, use `<`.

## C# sketch

```csharp
static int MinRooms((int Start, int End)[] intervals)
{
    Array.Sort(intervals, (a, b) => a.Start.CompareTo(b.Start));
    var heap = new PriorityQueue<int, int>(); // end times, min first

    foreach (var (start, end) in intervals)
    {
        if (heap.Count > 0 && heap.Peek() <= start)
            heap.Dequeue();          // reuse the earliest-free room
        heap.Enqueue(end, end);
    }
    return heap.Count;
}
```

## Not to confuse with neighbouring problems

- **Activity selection** asks for the largest set of non-overlapping
  intervals (one room, maximum meetings). Greedy by earliest **end**
  time. On the example above it picks `(5,10), (10,15), (15,20),
  (25,35)` = 4 meetings — a different question with a different answer.
- **Weighted interval scheduling** gives each interval a profit and asks
  for the maximum-profit compatible set. Greedy fails there; it needs
  dynamic programming with binary search for the previous compatible
  interval (`p(j)`), in `O(n log n)`.
- **Interval partitioning** (this note) uses every interval and minimizes
  resources; greedy by start time plus a heap is optimal because a new
  room is opened only when all existing rooms are provably busy.

## Key Takeaways

- Minimum rooms = maximum overlap depth; sort by start and track room
  end times in a min-heap.
- Reuse a room when its earliest end time is <= the next start.
- Activity selection (max compatible set) sorts by end time instead;
  weighted interval scheduling needs DP, not greedy.
