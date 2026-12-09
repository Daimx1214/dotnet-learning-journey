// LFU (Least Frequently Used) cache — complete runnable console program.
//
// An LFU cache evicts the entry with the lowest access frequency when it is
// full. Ties are broken by recency: among entries sharing the lowest
// frequency, the least recently used one is evicted. All operations are
// O(1): a dictionary maps each key to its node, a second dictionary maps
// each frequency to a doubly linked list of entries at that frequency, and
// minFreq tracks the lowest frequency currently in use. Inside a frequency
// list the head is the most recently used entry and the tail is the least
// recently used, so eviction takes the tail of the minFreq list.
//
// Demo 1 — capacity 2, hand trace (freq lists shown head -> tail):
//   Put(1, 10)   f1: [1]                                  minFreq = 1
//   Put(2, 20)   f1: [2, 1]                               minFreq = 1
//   Get(1) -> 10 f1: [2], f2: [1]                         minFreq = 1
//   Put(3, 30)   evicts key 2 (tail of f1); f1: [3], f2: [1]
//   Get(2) -> -1 (evicted)
//   Get(3) -> 30 f1: [], f2: [3, 1]                       minFreq = 2
//   Get(1) -> 10 f2: [3], f3: [1]                         minFreq = 2
//
// Demo 2 — tie-break, capacity 2:
//   Put(1, 1)    f1: [1]
//   Put(2, 2)    f1: [2, 1]
//   Get(1) -> 1  f1: [2], f2: [1]
//   Get(2) -> 2  f1: [], f2: [2, 1]                       minFreq = 2
//   Put(3, 3)    evicts key 1 (tail of f2, the LRU at min freq)
//                f1: [3], f2: [2]
//   Get(1) -> -1 (evicted), Get(2) -> 2, Get(3) -> 3
//
// Expected output (verified by hand-tracing the frequencies above):
//   Demo 1 (capacity 2):
//   Get(1) -> 10
//   Get(2) -> -1
//   Get(3) -> 30
//   Get(1) -> 10
//   Demo 2 (tie-break, capacity 2):
//   Get(1) -> 1
//   Get(2) -> 2
//   Get(1) -> -1
//   Get(2) -> 2
//   Get(3) -> 3

using System;
using System.Collections.Generic;

internal static class Program
{
    private static void Main()
    {
        Console.WriteLine("Demo 1 (capacity 2):");
        var cache = new LfuCache<int, int>(capacity: 2, missingValue: -1);
        cache.Put(1, 10);
        cache.Put(2, 20);
        Console.WriteLine($"Get(1) -> {cache.Get(1)}");
        cache.Put(3, 30);
        Console.WriteLine($"Get(2) -> {cache.Get(2)}");
        Console.WriteLine($"Get(3) -> {cache.Get(3)}");
        Console.WriteLine($"Get(1) -> {cache.Get(1)}");

        Console.WriteLine("Demo 2 (tie-break, capacity 2):");
        var tieBreak = new LfuCache<int, int>(capacity: 2, missingValue: -1);
        tieBreak.Put(1, 1);
        tieBreak.Put(2, 2);
        Console.WriteLine($"Get(1) -> {tieBreak.Get(1)}");
        Console.WriteLine($"Get(2) -> {tieBreak.Get(2)}");
        tieBreak.Put(3, 3);
        Console.WriteLine($"Get(1) -> {tieBreak.Get(1)}");
        Console.WriteLine($"Get(2) -> {tieBreak.Get(2)}");
        Console.WriteLine($"Get(3) -> {tieBreak.Get(3)}");
    }
}

/// <summary>
/// Least Frequently Used cache with O(1) Get and Put.
/// Within a frequency, the most recently used entry is at the head of the
/// list and the least recently used at the tail; eviction removes the tail
/// of the lowest-frequency list. <paramref name="missingValue"/> is the
/// value returned by <see cref="Get"/> for a key that is not present.
/// </summary>
internal sealed class LfuCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly TValue _missingValue;
    private readonly Dictionary<TKey, LinkedListNode<CacheItem>> _nodes = new();
    private readonly Dictionary<TKey, int> _frequencies = new();
    private readonly Dictionary<int, LinkedList<CacheItem>> _frequencyLists = new();
    private int _minFrequency;

    public LfuCache(int capacity, TValue missingValue = default!)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        _capacity = capacity;
        _missingValue = missingValue;
        _minFrequency = 1;
    }

    public int Count => _nodes.Count;

    public TValue Get(TKey key)
    {
        if (!_nodes.TryGetValue(key, out LinkedListNode<CacheItem>? node))
        {
            return _missingValue;
        }

        IncreaseFrequency(node);
        return node.Value.Value;
    }

    public void Put(TKey key, TValue value)
    {
        if (_nodes.TryGetValue(key, out LinkedListNode<CacheItem>? existing))
        {
            existing.Value = new CacheItem(key, value);
            IncreaseFrequency(existing);
            return;
        }

        if (_nodes.Count == _capacity)
        {
            EvictLeastFrequentlyUsed();
        }

        var item = new CacheItem(key, value);
        LinkedList<CacheItem> list = GetOrCreateList(1);
        LinkedListNode<CacheItem> node = list.AddFirst(item);
        _nodes[key] = node;
        _frequencies[key] = 1;
        _minFrequency = 1;
    }

    private void IncreaseFrequency(LinkedListNode<CacheItem> node)
    {
        int oldFrequency = _frequencies[node.Value.Key];
        int newFrequency = oldFrequency + 1;

        LinkedList<CacheItem> oldList = _frequencyLists[oldFrequency];
        oldList.Remove(node);
        if (oldList.Count == 0)
        {
            _frequencyLists.Remove(oldFrequency);
            if (_minFrequency == oldFrequency)
            {
                _minFrequency = newFrequency;
            }
        }

        LinkedList<CacheItem> newList = GetOrCreateList(newFrequency);
        newList.AddFirst(node);
        _frequencies[node.Value.Key] = newFrequency;
    }

    private void EvictLeastFrequentlyUsed()
    {
        LinkedList<CacheItem> list = _frequencyLists[_minFrequency];
        LinkedListNode<CacheItem>? victim = list.Last;
        list.RemoveLast();
        if (list.Count == 0)
        {
            _frequencyLists.Remove(_minFrequency);
        }

        _nodes.Remove(victim!.Value.Key);
        _frequencies.Remove(victim.Value.Key);
    }

    private LinkedList<CacheItem> GetOrCreateList(int frequency)
    {
        if (!_frequencyLists.TryGetValue(frequency, out LinkedList<CacheItem>? list))
        {
            list = new LinkedList<CacheItem>();
            _frequencyLists[frequency] = list;
        }

        return list;
    }

    private sealed record CacheItem(TKey Key, TValue Value);
}
