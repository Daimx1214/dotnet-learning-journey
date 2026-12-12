# The `field` Keyword in C# 14

C# 14, shipped with .NET 10, adds the contextual keyword `field` for
semi-auto properties. It lets a property accessor use the
compiler-generated backing field directly, so you can add logic to
one accessor without declaring a manual backing field for the whole
property.

## The Problem It Solves

Before C# 14, adding validation to a setter meant writing an explicit
private field and full accessors, even when the getter was trivial.

```csharp
public class Product
{
    private string _name = "";

    public string Name
    {
        get => _name;
        set => _name = value ?? throw new ArgumentNullException(nameof(value));
    }
}
```

With `field`, the compiler still creates the backing field, and the
accessor refers to it by the name `field`.

```csharp
public class Product
{
    public string Name
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = "";
}
```

## Common Patterns

Lazy initialization and change notification are the classic cases.
The getter can compute and cache a value on first access.

```csharp
public class Report
{
    public string Summary => field ??= BuildSummary();

    private string BuildSummary() => "Quarterly summary";
}
```

Trimming or normalizing input in the setter is another frequent use.

```csharp
public class User
{
    public string Email
    {
        get;
        set => field = value.Trim().ToLowerInvariant();
    } = "";
}
```

## Name Collisions

`field` is a contextual keyword, not a reserved word. Inside an
accessor, `field` refers to the backing field unless a local variable
or parameter named `field` shadows it. If you genuinely have a member
named `field`, disambiguate with `@field` or `this.field` as the
context requires, but renaming is usually clearer.

## Pitfalls and When to Use

- Requires C# 14 and a compiler that supports it; older language
  versions reject the syntax, so check `LangVersion` in shared code.
- The backing field is still compiler-generated: you cannot apply
  attributes to it directly the way you can with an explicit field,
  and its name is not something to depend on via reflection.
- Mixing a manual field and `field` for the same property is not
  possible; pick one approach per property.
- Keep accessor logic small. Heavy work in a getter still surprises
  callers, with or without the new keyword.
- Use it when one accessor needs a little logic; for complex state,
  an explicit field with a clear name reads better.

## Key Takeaways

- `field` (C# 14 / .NET 10) exposes the auto-property backing field.
- It removes boilerplate for validation, normalization, and caching.
- It is contextual, so existing code using `field` as a name still works.
- The generated field remains an implementation detail.
- Prefer explicit fields when the state logic gets complicated.
