# The Specification Pattern in C#

The Specification pattern encapsulates a business rule as a reusable object: an `ISpecification<T>` that knows how to test an entity (`IsSatisfiedBy`) and how to express itself as a LINQ expression (`ToExpression`) so the same rule can run in memory and be translated to SQL by EF Core. It keeps query logic out of repositories and services, and makes rules composable.

## The Core Abstraction

```csharp
public interface ISpecification<T>
{
    Expression<Func<T, bool>> ToExpression();
    bool IsSatisfiedBy(T entity) => ToExpression().Compile()(entity);
}

public abstract class Specification<T> : ISpecification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();

    public bool IsSatisfiedBy(T entity) => ToExpression().Compile()(entity);

    public Specification<T> And(Specification<T> other) => new AndSpecification<T>(this, other);
    public Specification<T> Or(Specification<T> other) => new OrSpecification<T>(this, other);
    public Specification<T> Not() => new NotSpecification<T>(this);
}
```

The default `IsSatisfiedBy` compiles the expression, so one definition serves both worlds: EF Core translates `ToExpression()` to SQL, and in-memory code calls `IsSatisfiedBy`. The combinators (`And`/`Or`/`Not`) are what make the pattern powerful — small specs combine into larger rules.

## Combinators

```csharp
public sealed class AndSpecification<T> : Specification<T>
{
    private readonly Specification<T> _left;
    private readonly Specification<T> _right;

    public AndSpecification(Specification<T> left, Specification<T> right)
        => (_left, _right) = (left, right);

    public override Expression<Func<T, bool>> ToExpression()
    {
        var left = _left.ToExpression();
        var right = _right.ToExpression();
        var parameter = Expression.Parameter(typeof(T), "x");

        // Rebind both bodies to the same parameter so they compose.
        var body = Expression.AndAlso(
            new ParameterReplacer(left.Parameters[0], parameter).Visit(left.Body),
            new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body));

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}

public sealed class NotSpecification<T> : Specification<T>
{
    private readonly Specification<T> _inner;
    public NotSpecification(Specification<T> inner) => _inner = inner;

    public override Expression<Func<T, bool>> ToExpression()
    {
        var inner = _inner.ToExpression();
        var parameter = Expression.Parameter(typeof(T), "x");
        var body = Expression.Not(
            new ParameterReplacer(inner.Parameters[0], parameter).Visit(inner.Body));
        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}

// Small helper: rewrites one parameter expression to another.
public sealed class ParameterReplacer : ExpressionVisitor
{
    private readonly ParameterExpression _from;
    private readonly ParameterExpression _to;
    public ParameterReplacer(ParameterExpression from, ParameterExpression to)
        => (_from, _to) = (from, to);

    protected override Expression VisitParameter(ParameterExpression node)
        => node == _from ? _to : base.VisitParameter(node);
}
```

Combining two `Expression<Func<T, bool>>` values is not as simple as `left && right` — each has its own `ParameterExpression`, so the bodies must be rebound to a shared parameter before `Expression.AndAlso` can join them. (`OrSpecification` is identical, with `Expression.OrElse`.) Libraries like Ardalis.Specification provide all of this out of the box; writing it once yourself is the best way to understand it.

## Using Specifications with EF Core

```csharp
public sealed class InStockProductSpec : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression()
        => p => p.StockQuantity > 0;
}

public sealed class PremiumProductSpec : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression()
        => p => p.Price >= 100;
}

// In the repository or service — translated to SQL, not evaluated in memory:
var spec = new InStockProductSpec().And(new PremiumProductSpec());
var products = await db.Products
    .Where(spec.ToExpression())
    .ToListAsync();

// The same spec also works in memory, e.g. in a unit test:
var cheap = new Product { Price = 10, StockQuantity = 5 };
var isMatch = spec.IsSatisfiedBy(cheap); // False
```

Because the rule is a plain expression tree, EF Core translates the whole composed predicate into a single `WHERE` clause — one query, no client-side evaluation. And because the spec is a named class, the rule "premium means price >= 100" lives in exactly one place instead of being copy-pasted across controllers.

## When to Use It — and When Not To

Use specifications when the same rule appears in several queries, when rules combine in different ways per use case, or when you want business rules unit-testable without a database. Skip the pattern for one-off filters: a simple `Where(p => p.StockQuantity > 0)` inline in the repository is clearer than a whole specification class. The pattern earns its keep when rules are reused and composed — otherwise it is abstraction for its own sake.

## Key takeaways

- A specification is a reusable business rule expressed as a LINQ expression, usable both by EF Core (translated to SQL) and in memory.
- `And`/`Or`/`Not` combinators let small rules compose into larger ones; combining expression trees requires rebinding their parameters.
- `Where(spec.ToExpression())` keeps filtering in the database as a single `WHERE` clause.
- The pattern pays off when rules are reused or combined; for one-off filters, an inline `Where` is simpler.
- Libraries like Ardalis.Specification provide the combinators and repository integration if you do not want to write them yourself.
