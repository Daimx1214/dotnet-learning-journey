# Iterator Design Pattern

The Iterator pattern gives sequential access to a collection's elements without exposing its internal structure. The client asks for "the next item" and never learns whether the data lives in an array, a linked list, a tree, or is generated on the fly.

## The Structure

- **Aggregate** — the collection; it creates iterators.
- **Iterator** — the traversal object: `MoveNext()` advances, `Current` reads the element.
- **Client** — uses the iterator and never touches the collection's internals.

In C#, this is `IEnumerable<T>` (the aggregate) and `IEnumerator<T>` (the iterator). `foreach` is the client: the compiler turns it into `GetEnumerator()` plus a `MoveNext()` / `Current` loop.

## A Custom Iterator Class

A binary tree that exposes in-order traversal without revealing its nodes:

```csharp
public sealed class TreeNode<T>
{
    public T Value { get; }
    public TreeNode<T>? Left { get; }
    public TreeNode<T>? Right { get; }

    public TreeNode(T value, TreeNode<T>? left = null, TreeNode<T>? right = null)
        => (Value, Left, Right) = (value, left, right);
}

public sealed class BinaryTree<T> : IEnumerable<T>
{
    private readonly TreeNode<T>? _root;
    public BinaryTree(TreeNode<T>? root) => _root = root;

    public IEnumerator<T> GetEnumerator() => new InOrderIterator<T>(_root);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class InOrderIterator<T> : IEnumerator<T>
{
    private readonly Stack<TreeNode<T>> _stack = new();
    private TreeNode<T>? _current;

    public InOrderIterator(TreeNode<T>? root) => _current = root;

    public T Current { get; private set; } = default!;
    object IEnumerator.Current => Current!;

    public bool MoveNext()
    {
        while (_current is not null)
        {
            _stack.Push(_current);
            _current = _current.Left;
        }
        if (_stack.Count == 0) return false;
        var node = _stack.Pop();
        Current = node.Value;
        _current = node.Right;
        return true;
    }

    public void Reset() => throw new NotSupportedException();
    public void Dispose() { }
}
```

Usage — the tree's internal shape is invisible to the caller:

```csharp
var tree = new BinaryTree<int>(new TreeNode<int>(4,
    new TreeNode<int>(2, new TreeNode<int>(1), new TreeNode<int>(3)),
    new TreeNode<int>(6, new TreeNode<int>(5), new TreeNode<int>(7))));

foreach (var value in tree) Console.Write($"{value} "); // 1 2 3 4 5 6 7
```

## Yield Return: The Shortcut

Writing a full iterator class is ceremony. In practice, C# developers write the aggregate method with `yield return` and the compiler generates the state machine:

```csharp
public sealed class BinaryTree<T> : IEnumerable<T>
{
    private readonly TreeNode<T>? _root;
    public BinaryTree(TreeNode<T>? root) => _root = root;

    public IEnumerator<T> GetEnumerator() => InOrder(_root).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<T> InOrder(TreeNode<T>? node)
    {
        if (node is null) yield break;
        foreach (var value in InOrder(node.Left)) yield return value;
        yield return node.Value;
        foreach (var value in InOrder(node.Right)) yield return value;
    }
}
```

The method body does not run when called — it runs lazily, one element at a time, as the consumer pulls. Nothing is computed for elements the consumer never reaches.

## Lazy Evaluation and Multiple Iterations

Two properties follow from the pattern and matter in real code:

- **Lazy evaluation:** an infinite or expensive sequence costs nothing until enumerated. `Enumerable.Range(0, int.MaxValue).First(x => x > 100)` stops after 101 elements; a `List` would have allocated all of them.
- **Independent iterations:** each `GetEnumerator()` call creates a fresh iterator with its own position, so two `foreach` loops over the same collection run independently and can even interleave. An iterator itself, however, is single-use: once exhausted, it does not restart — call `GetEnumerator()` again.

## Iterator and LINQ

LINQ is iterators all the way down. `Where`, `Select`, and `Take` are iterator methods that wrap another iterator, forming a pipeline that pulls one element at a time. That is why chaining LINQ operators allocates no intermediate collections — until a terminal operator like `ToList()` or `Count()` forces full enumeration. Understanding the iterator pattern is understanding why `source.Where(...).Select(...)` is cheap and `.ToList()` is the expensive step.

## Key Takeaways

- Iterator separates traversal from storage: clients use `MoveNext()`/`Current` and never learn the collection's internal layout.
- In C# the pattern is `IEnumerable<T>`/`IEnumerator<T>`; `foreach` is compiler sugar over that pair.
- `yield return` lets the compiler generate the iterator state machine, so most custom iterators are a single short method.
- Enumeration is lazy and pull-based — work happens only for elements the consumer actually reads.
- Each `GetEnumerator()` call is an independent traversal; LINQ operators are iterators wrapping iterators, which is why chained LINQ allocates no intermediate collections.
