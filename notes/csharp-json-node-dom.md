# C# JsonNode DOM (System.Text.Json.Nodes)

`System.Text.Json.Nodes`, added in .NET 6, is a mutable DOM (document object model) for JSON: parse a document into a tree of `JsonNode` objects, read or change any part of it, then write it back out. It sits between `JsonDocument` (fast, read-only) and deserializing into POCO classes (typed, but fixed shape).

## The Three Node Types

Every node is one of three concrete types:

- `JsonObject` — a JSON object; implements `IDictionary<string, JsonNode?>`.
- `JsonArray` — a JSON array; implements `IList<JsonNode?>`.
- `JsonValue` — a scalar: string, number, bool, or null (a JSON null is represented by a `null` node reference, not a `JsonValue`).

```csharp
using System.Text.Json.Nodes;

JsonNode? root = JsonNode.Parse("""
    { "name": "Daim", "age": 20, "skills": ["C#", "SQL"] }
    """);

JsonObject obj = root!.AsObject();
string name = obj["name"]!.GetValue<string>();   // "Daim"
int age = obj["age"]!.GetValue<int>();           // 20
string first = obj["skills"]![0]!.GetValue<string>(); // "C#"
```

`AsObject()`, `AsArray()`, and `AsValue()` cast a node and throw `InvalidOperationException` if the kind does not match. `GetValueKind()` (from `System.Text.Json`) tells you the kind without casting. `GetValue<T>()` converts a scalar; asking for the wrong type throws.

## Mutating the Tree

Because the DOM is mutable, edits are just dictionary/list operations. Assigning a plain value works through implicit conversions to `JsonValue`:

```csharp
obj["age"] = 21;                       // replace a value
obj["city"] = "Multan";                // add a property
obj.Remove("name");                    // delete a property

JsonArray skills = obj["skills"]!.AsArray();
skills.Add("React");
skills.Insert(0, "TypeScript");
skills.RemoveAt(skills.Count - 1);

string json = root.ToJsonString();     // serialize back
```

You can also build a tree from scratch with collection initializers:

```csharp
var person = new JsonObject
{
    ["name"] = "Daim",
    ["tags"] = new JsonArray("dotnet", "backend"),
};
```

## One Parent Rule and DeepClone

A `JsonNode` can belong to only one parent. Adding a node that already has a parent throws `InvalidOperationException`. To copy a subtree into another place, clone it first. `DeepClone()` was added in .NET 8:

```csharp
JsonNode copy = obj["skills"]!.DeepClone();
var wrapper = new JsonObject { ["backup"] = copy }; // fine: clone has no parent
```

Each node exposes a `Parent` property, which makes walking up the tree easy — something `JsonElement` cannot do.

## Options

Parsing and writing accept options. `JsonNodeOptions` controls node creation (for example `PropertyNameCaseInsensitive = true` so `obj["NAME"]` finds `"name"`), and `JsonDocumentOptions` controls parsing (comments, trailing commas). `ToJsonString` takes `JsonSerializerOptions`, e.g. `new JsonSerializerOptions { WriteIndented = true }`.

```csharp
var options = new JsonNodeOptions { PropertyNameCaseInsensitive = true };
JsonNode? node = JsonNode.Parse(json, options);
```

A node can also be converted to a typed object with `node.Deserialize<Person>()`, or created from one with `JsonValue.Create(value)` / `JsonSerializer.SerializeToNode(person)`.

## Pitfalls

- `JsonNode.Parse` returns `null` for the JSON literal `null`, and property access on a missing key returns `null` rather than throwing — null-check before `GetValue<T>()`.
- Numbers keep their raw form; `GetValue<int>()` on `20.5` throws. Use `GetValue<double>()` or `TryGetValue<T>(out var v)` on `JsonValue` when unsure.
- The DOM allocates an object per node, so it is slower and heavier than `JsonDocument` for read-only scans of large payloads.
- Reusing a node in two places without `DeepClone()` is the most common runtime surprise.

## Key Takeaways

- `JsonNode`/`JsonObject`/`JsonArray`/`JsonValue` (.NET 6+) give a mutable, navigable JSON tree.
- Indexers read and write properties and elements; plain values convert implicitly.
- A node has exactly one parent — `DeepClone()` (.NET 8+) to copy subtrees.
- Choose `JsonDocument` for fast read-only access, POCOs for fixed shapes, and the DOM when the shape is dynamic or must be edited.
