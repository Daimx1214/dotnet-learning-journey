# Testing EF Core

## The Problem

Code that uses EF Core needs tests, but hitting the real database in every test is slow and flaky. There are four common approaches, and they trade fidelity for speed. Picking the wrong one gives false confidence: the EF Core in-memory provider happily accepts queries the real database rejects, and SQLite accepts SQL Server does not.

## The Options Compared

| Approach | Fidelity | Speed | Best for |
|----------|----------|-------|----------|
| In-memory provider (`UseInMemoryDatabase`) | Low — no relational behaviour, no SQL translation | Very fast | Prototyping only, not for tests you trust |
| SQLite in-memory (`UseSqlite("DataSource=:memory:")`) | Medium — real SQL, but different dialect | Fast | Testing queries, relationships and migrations cheaply |
| Testcontainers (real SQL Server in Docker) | High — the real engine | Slow (container start ~10–30s) | Integration tests that must match production |
| Repository fakes (in-memory `List<T>` behind an interface) | None for EF behaviour | Fastest | Testing business logic without EF at all |

Rule of thumb: test business logic against fakes, test queries against SQLite, and run the critical paths against real SQL Server in CI via Testcontainers.

## Why the In-Memory Provider Misleads

```csharp
// This query works on the in-memory provider but FAILS on SQL Server:
// client-side evaluation of a method SQL cannot translate.
var orders = await context.Orders
    .Where(o => IsHighValue(o)) // IsHighValue is a C# method
    .ToListAsync();

static bool IsHighValue(Order o) => o.Total > 1000;
```

The in-memory provider runs everything in LINQ-to-Objects, so untranslatable methods silently work. SQL Server throws `InvalidOperationException: The LINQ expression ... could not be translated`. SQLite catches this too, because it also translates to SQL.

## SQLite In-Memory Setup

```csharp
public sealed class ShopContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ShopContext _context;

    public ShopContextTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _context = new ShopContext(new DbContextOptionsBuilder<ShopContext>()
            .UseSqlite(_connection)
            .Options);
        _context.Database.EnsureCreated();
        Seed();
    }

    private void Seed()
    {
        _context.Orders.Add(new Order { Id = 1, Total = 1200 });
        _context.Orders.Add(new Order { Id = 2, Total = 40 });
        _context.SaveChanges();
    }

    [Fact]
    public async Task High_value_orders_returns_only_expensive_ones()
    {
        var result = await _context.Orders
            .Where(o => o.Total > 1000)
            .ToListAsync();

        Assert.Single(result);          // only order 1 (total 1200)
        Assert.Equal(1, result[0].Id);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
```

The seed data makes the assertion exact: two orders seeded, one above 1000, so the query returns exactly one row with `Id = 1`.

## Testcontainers with Real SQL Server

```csharp
// One container per test run, shared by all tests in the class.
private readonly MsSqlContainer _sqlServer = new MsSqlBuilder()
    .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
    .WithPassword("YourStrong!Passw0rd")
    .Build();

[Fact]
public async Task Migration_applies_cleanly_on_real_sql_server()
{
    await _sqlServer.StartAsync();
    var options = new DbContextOptionsBuilder<ShopContext>()
        .UseSqlServer(_sqlServer.GetConnectionString())
        .Options;
    await using var context = new ShopContext(options);
    await context.Database.MigrateAsync(); // runs real migrations
    Assert.True(await context.Database.CanConnectAsync());
}
```

Use this for migration tests, SQL Server-specific features (filtered indexes, JSON functions, temporal tables) and anything where dialect differences matter. Keep the count low: a handful of container tests in CI, not hundreds.

## Repository Fakes for Business Logic

When the logic under test does not care about EF at all, hide EF behind an interface and fake it with a `List<T>`:

```csharp
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);
    Task AddAsync(Order order);
}

// Fake: a List<T> with the same interface, no database anywhere.
public sealed class FakeOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = new();
    public Task<Order?> GetByIdAsync(int id) =>
        Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));
    public Task AddAsync(Order order)
    {
        _orders.Add(order);
        return Task.CompletedTask;
    }
}
```

Fakes are for testing the service layer's decisions (discounts, validation, workflows), not for testing queries.

## Key Takeaways

- The in-memory provider is LINQ-to-Objects in disguise: it accepts untranslatable queries that SQL Server rejects, so do not trust it for query tests.
- SQLite in-memory is the sweet spot for most query tests: real SQL translation, fast, one open connection per test class, fresh data per class.
- Testcontainers with real SQL Server is for migrations and SQL Server-specific features; keep those tests few because container startup costs 10–30 seconds.
- Repository fakes test business logic, not EF behaviour; never use a fake to claim a query works.
- Seed small, exact datasets (2 orders, 1 matching) so assertions are precise and failures point at the query, not the data.
