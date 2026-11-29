# Composite Design Pattern

The Composite pattern lets clients treat individual objects and compositions of objects uniformly. You build a tree of components that all share one interface, so code that works on a single leaf also works on a whole subtree without knowing the difference.

## The Structure

- **IComponent** — the common interface (operations every node supports).
- **Leaf** — a node with no children; it implements the operations directly.
- **Composite** — a node that holds child components and usually implements operations by delegating to its children.

```csharp
public interface IFileSystemNode
{
    string Name { get; }
    long GetSize();
    void Print(string indent);
}

public sealed class File : IFileSystemNode
{
    public string Name { get; }
    private readonly long _sizeBytes;

    public File(string name, long sizeBytes) => (Name, _sizeBytes) = (name, sizeBytes);

    public long GetSize() => _sizeBytes;

    public void Print(string indent) => Console.WriteLine($"{indent}{Name} ({_sizeBytes} bytes)");
}

public sealed class Directory : IFileSystemNode
{
    public string Name { get; }
    private readonly List<IFileSystemNode> _children = new();

    public Directory(string name) => Name = name;

    public void Add(IFileSystemNode node) => _children.Add(node);
    public void Remove(IFileSystemNode node) => _children.Remove(node);

    public long GetSize() => _children.Sum(child => child.GetSize());

    public void Print(string indent)
    {
        Console.WriteLine($"{indent}{Name}/");
        foreach (var child in _children)
            child.Print(indent + "  ");
    }
}
```

## Worked Example

Build a small tree and ask for its size — the client never checks whether a node is a file or a directory:

```csharp
var root = new Directory("project");
var src = new Directory("src");
src.Add(new File("Program.cs", 1_240));
src.Add(new File("OrderService.cs", 8_530));
var tests = new Directory("tests");
tests.Add(new File("OrderTests.cs", 3_210));
root.Add(src);
root.Add(tests);
root.Add(new File("README.md", 940));

Console.WriteLine($"Total size: {root.GetSize()} bytes"); // 13,920
root.Print("");
```

Output:

```text
project/
  src/
    Program.cs (1240 bytes)
    OrderService.cs (8530 bytes)
  tests/
    OrderTests.cs (3210 bytes)
  README.md (940 bytes)
```

The size is `1,240 + 8,530 + 3,210 + 940 = 13,920` bytes. `GetSize()` on the root recursively sums the whole tree, and `Print()` walks it — both with one method call from the client.

## Why It Works

The client code holds `IFileSystemNode` references only. Adding a new node type (a `Symlink`, a `CompressedArchive`) requires no changes to any client: it just implements the interface. The recursion lives inside the composite, not in the calling code, so traversal logic is written once.

## UI Controls: The Same Shape

The pattern is everywhere in UI frameworks. A `Panel` is a composite of controls; a `Button` is a leaf. Both expose `Render()`, `Measure()`, and event handling through the same interface, so a form can render its whole control tree — panels inside panels inside panels — with a single call. ASP.NET Core's middleware pipeline and the `TagHelper` tree in Razor follow the same idea: uniform treatment of one node and many.

## Trade-offs

- **Too much uniformity:** the interface forces leaves to carry operations that only make sense for composites (for example, `Add`/`Remove`). Keep child management on the `Composite` class itself, not the interface, so leaves stay honest.
- **Type safety:** a client holding the interface cannot know whether a node has children without a cast. If that check appears often, the composite may be the wrong tool.
- **Cycles:** nothing in the pattern prevents a directory from containing itself. Guard `Add` against cycles if user input can build the tree.

## Key Takeaways

- Composite gives part and whole the same interface, so clients recurse without knowing the tree shape.
- The composite implements operations by delegating to children; the leaf implements them directly.
- The file-system tree is the canonical example: `GetSize()` and `Print()` work identically on a file and on a directory.
- UI control trees (panels containing controls) are the same pattern in production frameworks.
- Keep child-management methods off the shared interface so leaves are not forced to fake operations they cannot do.
