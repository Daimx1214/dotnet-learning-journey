# Abstract Classes in C#

An **abstract class** is a class that cannot be instantiated. It exists to be a base class: it defines shared state and behaviour for its subclasses, and can declare **abstract members** — methods or properties with no implementation that every concrete subclass must provide. It is the middle ground between a fully concrete base class and an interface.

## Abstract Members and No Instantiation

```csharp
public abstract class Animal
{
    public string Name { get; set; } = string.Empty;

    // No body. Every non-abstract subclass MUST implement this.
    public abstract string Speak();

    // Concrete member: shared by all animals, no override needed.
    public void Sleep() => Console.WriteLine($"{Name} is sleeping.");
}

// var animal = new Animal();   // compile error: cannot create an instance of an abstract class.

public sealed class Dog : Animal
{
    public override string Speak() => "Woof!";
}

public sealed class Cat : Animal
{
    public override string Speak() => "Meow!";
}
```

An abstract class may also have **no** abstract members at all — it is still uninstantiable, which is useful when the class is only meaningful as a base (a common pattern for shared infrastructure bases).

## Abstract Class vs Interface

Both define a contract, but they differ in what they can carry:

| Feature | Abstract class | Interface |
|---|---|---|
| State (fields, properties with backing data) | Yes | No (C# 8+ allows static/default members, but no instance state) |
| Constructors | Yes | No |
| Access modifiers on members | Yes (`protected`, `private`, ...) | Members are `public` by default |
| Multiple inheritance | No — one base class only | Yes — a class can implement many interfaces |
| Default implementation | Yes, via concrete members | Yes, via default interface methods (C# 8+) |
| Versioning | Adding a concrete member is safe | Adding a member breaks implementers (unless it has a default) |

```csharp
// An interface can only promise behaviour.
public interface IExportable
{
    string Export();
}

// An abstract class can also hold state and shared logic.
public abstract class DataExporter
{
    protected string FilePath { get; }

    protected DataExporter(string filePath) => FilePath = filePath;

    public abstract string ExportCore();   // subclasses fill this in

    public void ExportToFile()             // shared logic, written once
    {
        string content = ExportCore();
        File.WriteAllText(FilePath, content);
    }
}
```

## Template Method Example

The **template method pattern** is the classic abstract-class design: the base class defines the skeleton of an algorithm and lets subclasses fill in the variable steps. The overall flow is fixed; the details vary.

```csharp
public abstract class DataExporter
{
    protected string FilePath { get; }

    protected DataExporter(string filePath) => FilePath = filePath;

    // The template method: the algorithm's fixed skeleton. Sealed so subclasses
    // cannot change the flow — only the steps.
    public void Export(IEnumerable<string> rows)
    {
        Validate(rows);
        string content = ExportCore(rows);
        File.WriteAllText(FilePath, content);
        OnExported();
    }

    protected virtual void Validate(IEnumerable<string> rows)
    {
        if (rows is null) throw new ArgumentNullException(nameof(rows));
    }

    // The variable step: each exporter decides its own format.
    protected abstract string ExportCore(IEnumerable<string> rows);

    // Optional hook: subclasses may react, but do not have to.
    protected virtual void OnExported() { }
}

public sealed class CsvExporter : DataExporter
{
    public CsvExporter(string filePath) : base(filePath) { }

    protected override string ExportCore(IEnumerable<string> rows)
        => string.Join(Environment.NewLine, rows);
}

public sealed class JsonExporter : DataExporter
{
    public JsonExporter(string filePath) : base(filePath) { }

    protected override string ExportCore(IEnumerable<string> rows)
        => JsonSerializer.Serialize(rows);
}
```

`Export` is the same for every format; only `ExportCore` changes. New formats add one class, never a change to the shared flow.

## Constructors and Access Modifiers

Abstract classes can have constructors — and they should, to initialise shared state. Subclasses call them with `: base(...)`. They can also use `protected` members: visible to subclasses, hidden from everyone else. That is something interfaces cannot express.

```csharp
public abstract class RepositoryBase
{
    protected readonly string ConnectionString;

    protected RepositoryBase(string connectionString)
    {
        ConnectionString = connectionString
            ?? throw new ArgumentNullException(nameof(connectionString));
    }

    // Protected helper: subclasses use it, outside code cannot see it.
    protected SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }
}
```

## When to Choose an Abstract Class over an Interface

- **You have shared state or shared implementation.** If every implementer would copy the same fields or helper methods, put them in an abstract base.
- **You need a constructor** to enforce required dependencies (like the connection string above).
- **You want the template method pattern**: a fixed algorithm skeleton with customisable steps.
- **You need non-public members** (`protected` helpers or state) as part of the contract with subclasses.
- **The types are genuinely related** — a family of exporters, repositories, or animals — not just types that happen to share one capability.

Choose an **interface** instead when unrelated types share a capability (`IDisposable`, `IComparable<T>`), when a type needs several contracts at once, or when you are defining a boundary between layers (a repository interface the domain depends on, with the implementation in infrastructure).

A pragmatic rule: start with an interface for the contract, and add an abstract base class later when two or more implementations start duplicating the same code.

## Key Takeaways

- Abstract classes cannot be instantiated; they exist to be inherited, and can declare abstract members subclasses must implement.
- Unlike interfaces, abstract classes can hold state, define constructors, and use `protected` and other access modifiers.
- A class inherits from at most one base class but can implement many interfaces — that is the key structural trade-off.
- The template method pattern puts the fixed algorithm in the base class and the variable steps in abstract methods.
- Constructors in abstract classes initialise shared state; subclasses reach them with `: base(...)`.
- Choose an abstract class for a related family with shared code or state; choose an interface for a capability shared by unrelated types.
