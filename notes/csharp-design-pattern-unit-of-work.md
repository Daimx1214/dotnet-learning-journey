# The Unit of Work Pattern in C#

The Unit of Work pattern groups several repository operations into one atomic transaction: either everything is saved, or nothing is. Instead of each repository calling `SaveChanges` itself, the repositories share one `DbContext`, and a Unit of Work object owns the single `SaveChangesAsync` call that commits the whole business operation.

## The Core Idea

```csharp
public interface IUnitOfWork : IDisposable
{
    IOrderRepository Orders { get; }
    IProductRepository Products { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
        Orders = new OrderRepository(db);
        Products = new ProductRepository(db);
    }

    public IOrderRepository Orders { get; }
    public IProductRepository Products { get; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    public void Dispose() => _db.Dispose();
}
```

All repositories receive the same `DbContext` instance, so their changes accumulate in one change tracker. Nothing touches the database until `SaveChangesAsync` runs — that single call is the commit point, and EF Core wraps it in a transaction automatically.

## Using It in a Service

```csharp
public sealed class OrderService
{
    private readonly IUnitOfWork _uow;

    public OrderService(IUnitOfWork uow) => _uow = uow;

    public async Task PlaceOrderAsync(int productId, int quantity)
    {
        var product = await _uow.Products.GetByIdAsync(productId)
            ?? throw new InvalidOperationException("Product not found.");

        if (product.StockQuantity < quantity)
            throw new InvalidOperationException("Not enough stock.");

        product.StockQuantity -= quantity;

        var order = new Order { ProductId = productId, Quantity = quantity };
        await _uow.Orders.AddAsync(order);

        // One commit: the stock update AND the order insert succeed or fail together.
        await _uow.SaveChangesAsync();
    }
}
```

If `SaveChangesAsync` fails (a constraint violation, a deadlock, a lost connection), neither change is persisted — the order and the stock update stay consistent. Without the pattern, the stock update might save while the order insert fails, leaving the data corrupt.

## DbContext Already Is a Unit of Work

```csharp
// In Program.cs — one DbContext per request, shared by all repositories:
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// In the service, inject the context (or the repositories) directly:
public sealed class OrderService
{
    private readonly AppDbContext _db;
    public OrderService(AppDbContext db) => _db = db;

    public async Task PlaceOrderAsync(int productId, int quantity)
    {
        // ... same changes as above, tracked by the same context ...
        await _db.SaveChangesAsync(); // already one transaction
    }
}
```

This is the important nuance: EF Core's `DbContext` already implements Unit of Work (change tracking + transactional `SaveChanges`) and Repository (`DbSet<T>`) internally. In a typical ASP.NET Core app, a scoped `DbContext` shared by repositories gives you the pattern for free, and adding a hand-rolled `IUnitOfWork` wrapper on top adds a layer without adding behaviour.

## Explicit Transactions and Pitfalls

```csharp
// For multi-SaveChanges operations, or work spanning raw SQL, use an explicit transaction:
await using var transaction = await _db.Database.BeginTransactionAsync();
try
{
    await _db.SaveChangesAsync();
    await _db.Database.ExecuteSqlRawAsync("EXEC dbo.ApplyDiscounts");
    await _db.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

Pitfalls to avoid: registering the Unit of Work (or the `DbContext`) as a singleton — the change tracker is not thread-safe and will leak state between requests; calling `SaveChanges` inside individual repositories, which breaks atomicity; and wrapping every single-entity save in a Unit of Work ceremony when one repository call would do. Use the pattern (or just the scoped `DbContext`) when one business operation touches multiple aggregates; skip it for single-entity CRUD.

## Key takeaways

- Unit of Work groups several repository changes into one atomic commit via a single `SaveChangesAsync`.
- Repositories must share one `DbContext` instance so their changes accumulate in the same change tracker.
- EF Core's `DbContext` already is a Unit of Work — in ASP.NET Core a scoped context usually makes a hand-rolled wrapper unnecessary.
- Use explicit transactions when one operation needs multiple `SaveChanges` calls or raw SQL alongside tracked changes.
- Register the context/Unit of Work as scoped, never singleton, and never call `SaveChanges` inside individual repositories.
