# Interpreter Design Pattern

The Interpreter pattern represents a small language as a tree of expression objects and evaluates it by walking the tree. Each grammar rule becomes a class; evaluating a sentence means calling `Interpret()` on the root and letting the recursion do the work.

## The Structure

- **Abstract Expression** — declares `Interpret(context)`.
- **Terminal Expression** — a leaf of the grammar (a literal, a variable); it interprets itself directly.
- **Non-Terminal Expression** — a composite rule (AND, OR, NOT) that interprets its child expressions and combines the results.
- **Context** — the data the expression reads (here, a dictionary of variable values).

## Worked Example: A Boolean Rule Engine

A feature-flag service needs rules like `(isPremium AND NOT isTrial) OR isAdmin`. Instead of hard-coding each rule in `if` statements, model it:

```csharp
public interface IBooleanExpression
{
    bool Interpret(IReadOnlyDictionary<string, bool> context);
}

public sealed class Variable(string name) : IBooleanExpression
{
    public bool Interpret(IReadOnlyDictionary<string, bool> context)
        => context.TryGetValue(name, out var value) && value;
}

public sealed class And(IBooleanExpression left, IBooleanExpression right) : IBooleanExpression
{
    public bool Interpret(IReadOnlyDictionary<string, bool> context)
        => left.Interpret(context) && right.Interpret(context);
}

public sealed class Or(IBooleanExpression left, IBooleanExpression right) : IBooleanExpression
{
    public bool Interpret(IReadOnlyDictionary<string, bool> context)
        => left.Interpret(context) || right.Interpret(context);
}

public sealed class Not(IBooleanExpression inner) : IBooleanExpression
{
    public bool Interpret(IReadOnlyDictionary<string, bool> context)
        => !inner.Interpret(context);
}
```

Build the rule `(isPremium AND NOT isTrial) OR isAdmin` and evaluate it against two users:

```csharp
IBooleanExpression rule = new Or(
    new And(new Variable("isPremium"), new Not(new Variable("isTrial"))),
    new Variable("isAdmin"));

var premiumTrialUser = new Dictionary<string, bool>
{
    ["isPremium"] = true, ["isTrial"] = true, ["isAdmin"] = false
};
var adminUser = new Dictionary<string, bool>
{
    ["isPremium"] = false, ["isTrial"] = false, ["isAdmin"] = true
};

Console.WriteLine(rule.Interpret(premiumTrialUser)); // False: premium AND NOT trial = false, admin = false
Console.WriteLine(rule.Interpret(adminUser));        // True:  admin = true
```

Check the first case by hand: `isPremium` is true, `NOT isTrial` is false, so the `AND` is false; `isAdmin` is false; `false OR false = false`. ✓ The rule object is data — it can be built from JSON, stored in a database, or composed at runtime without recompiling.

## Adding a New Rule

New grammar, new class — no existing code changes. A "at least N of these" rule, for example:

```csharp
public sealed class AtLeast(int required, params IBooleanExpression[] terms) : IBooleanExpression
{
    public bool Interpret(IReadOnlyDictionary<string, bool> context)
        => terms.Count(t => t.Interpret(context)) >= required;
}
```

That is the pattern's strength: the grammar grows by adding classes, and the Open/Closed Principle holds naturally.

## When to Prefer a Parser Library

The pattern is right for small, stable grammars: rule engines, permission expressions, simple query filters, spreadsheet-style formulas. It breaks down when the grammar grows — parsing text into the tree is not part of the pattern, and hand-writing a tokenizer and parser for a real language is a project of its own. If the language needs operator precedence, string literals, functions, or error messages with line numbers, use a parser library (Sprache, Pidgin, or ANTLR) and keep the Interpreter pattern only for the evaluation half.

## Key Takeaways

- Interpreter turns grammar rules into classes: terminals evaluate themselves, non-terminals combine their children.
- The expression tree is data — rules can be built, stored, and composed at runtime instead of hard-coded in `if` statements.
- New rules are new classes; existing expressions never change, so the grammar extends cleanly.
- The pattern covers evaluation only — parsing text into a tree is a separate concern.
- For anything beyond a small stable grammar, pair the pattern with a real parser library rather than hand-writing a tokenizer.
