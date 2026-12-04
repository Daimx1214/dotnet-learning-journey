# C# 11 File-Scoped Types

## What They Are

C# 11 lets you declare a type that is visible only inside the file where it is written, by prefixing the declaration with the `file` modifier:

```csharp
file class CacheKeyBuilder
{
    public string Build(string tenant, string key) => $"{tenant}:{key}";
}

file interface IInternalFormatter
{
    string Format(object value);
}
```

A `file` type cannot be referenced from any other file, even in the same assembly. The compiler enforces this: any attempt to use it elsewhere is a compile error, not a runtime surprise. It is a compile-time scoping rule — the emitted IL is an ordinary type with an unspeakable name, so there is no runtime cost.

## Why They Exist

The main motivation is **source generators**. A generator that emits a helper type into every project it runs on risks a name collision: two generators (or a generator and handwritten code) emitting the same type name break the build. With `file` types, a generator can emit its helpers as `file class` and they never collide with anything outside their own file. Each generated file gets its own private copy.

The second use is ordinary code hygiene: a small helper that exists only to serve one file — a tiny DTO for one method, a comparer used by one class, a state machine for one parser — no longer has to be `internal` and visible to the whole assembly. The file becomes the unit of encapsulation, and the type's scope matches its actual use.

## Rules

- The `file` modifier applies to `class`, `struct`, `interface`, `enum`, `delegate`, and `record` declarations, including `file record` and `file record struct`.
- A `file` type can only be declared directly in a namespace or at the top level — **not nested inside another type**. A nested type is already scoped to its containing type; `file` is for top-level declarations.
- A `file` type can be referenced only from the same file. That includes extension methods on it, `using` aliases that name it, and generic type arguments that mention it.
- A non-`file` type cannot expose a `file` type in its public surface: a public method cannot return a `file` type, a public property cannot be of a `file` type, and a public class cannot inherit from one. The compiler reports this as an error, because the type would be unusable to callers.
- A `file` type can implement a public interface and can be used as a generic type argument where the constraint is satisfied — as long as all of that happens inside the same file.
- Two `file` types with the same name in different files are unrelated types. That is the point, but it also means you cannot move a method that uses one into another file without moving the type too.

## Using Them with Source Generators

A generator emits a file per generation run, so `file` types are a natural fit:

```csharp
// Generated file: MyGenerator.WeatherService.g.cs
file static class WeatherServiceHelpers
{
    public static string NormaliseCity(string city) =>
        city.Trim().ToLowerInvariant();
}
```

Because the helper is `file`-scoped, the generator can emit the same helper into every project without worrying that two generated files — or a user's own `WeatherServiceHelpers` — clash. The generated code stays self-contained, and deleting the generated file removes the helper with it.

One caution: a generator that needs to share a helper across several generated files cannot use `file` for that helper — the files cannot see each other. In that case, emit the shared helper once with a generator-specific name (for example, prefix it with the generator's name) and keep `file` for the per-file helpers.

## When to Use Them — and When Not To

Use a `file` type when:

- A helper is genuinely used by one file only (a private DTO, a one-off comparer, a parser state type).
- A source generator emits helper types and must not collide with user code.
- You want to guarantee a type is never reused elsewhere — the compiler enforces it for you.

Do not use one when:

- Two or more files need the type — use `internal` instead.
- The type is part of a public API — it cannot be, by definition.
- The "helper" is growing and other files are starting to need it — that is a sign to promote it to `internal` and give it a proper home.

## Key Takeaways

- C# 11 `file` types (`file class`, `file interface`, etc.) are visible only in the file where they are declared, enforced at compile time with no runtime cost.
- Their main purpose is source generators: a generator can emit helper types without name collisions across generated files or with user code.
- They also serve ordinary hygiene — a one-file helper no longer needs to be `internal` to the whole assembly.
- `file` types must be top-level declarations; they cannot be nested, and a public type cannot expose one in its API.
- Two `file` types with the same name in different files are unrelated — which is the feature, not a bug.
- Promote a `file` type to `internal` the moment a second file needs it; do not duplicate it.
