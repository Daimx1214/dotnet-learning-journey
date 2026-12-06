# Integration Testing with Testcontainers

`WebApplicationFactory` runs the real app in-process, but it still
needs real infrastructure — a database, a cache, a queue. Pointing
tests at a shared dev database makes them flaky and order-dependent.
**Testcontainers** starts real services in Docker containers per test
run (or per test class), so each run gets a fresh, isolated SQL Server
or Redis that is thrown away afterwards.

## The Setup

Add the packages `Testcontainers.MsSql` and `Testcontainers.Redis`
(or `Testcontainers.PostgreSql`). A fixture starts the containers
once, builds the connection strings from them, and hands those to a
custom `WebApplicationFactory`.

```csharp
// Fixture: one SQL Server + one Redis, shared by the test class.
public sealed class AppFixture : IAsyncLifetime
{
    public MsSqlContainer Db { get; } = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Str0ng!Pass")
        .Build();

    public RedisContainer Cache { get; } = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await Db.StartAsync();
        await Cache.StartAsync();

        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder
                .UseSetting("ConnectionStrings:Default", Db.GetConnectionString())
                .UseSetting("ConnectionStrings:Redis", Cache.GetConnectionString())
                .ConfigureServices(services =>
                {
                    // Apply migrations against the container database.
                    var db = services.BuildServiceProvider()
                        .GetRequiredService<AppDbContext>();
                    db.Database.Migrate();
                }));

        Client = factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await Db.DisposeAsync();
        await Cache.DisposeAsync();
    }
}
```

```csharp
public sealed class OrdersApiTests : IClassFixture<AppFixture>
{
    private readonly HttpClient _client;

    public OrdersApiTests(AppFixture fixture) => _client = fixture.Client;

    [Fact]
    public async Task CreateOrder_Returns201_AndPersists()
    {
        var response = await _client.PostAsJsonAsync("/orders",
            new { Product = "Keyboard", Quantity = 2 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
```

## Test Isolation

A container per test class is fast enough for most suites, but tests
inside the class still share state. Three ways to keep them
independent:

1. **Respawn** — reset the database to a clean state between tests
   (truncate tables, reset identity columns). Fast, and it keeps the
   same container.
2. **Transactions** — wrap each test in a transaction and roll it
   back. The fastest option, but it does not work if the code under
   test manages its own transactions.
3. **Fresh container per test** — the most isolated and the slowest.
   Reserve it for tests that change schema or global state.

## Why Containers Beat the Alternatives

| Approach | Fidelity | Isolation | Speed |
| --- | --- | --- | --- |
| In-memory provider | Low — no SQL dialect, no constraints | Good | Fastest |
| SQLite in-memory | Medium — different SQL dialect | Good | Fast |
| Shared dev database | High | Poor — tests interfere | Fast |
| Testcontainers | High — the real engine | Full — fresh per run | Slower (seconds to start) |

The in-memory provider is fine for testing business logic, but it
cannot catch a bad migration, a missing index, or a SQL Server
feature SQLite does not have. If the test is about the database, it
needs the real database.

## Practical Notes

- **Docker must be running** where the tests run — locally and in
  CI. In GitHub Actions, the `docker` service is available on the
  standard runners; in a containerized CI agent, mount the Docker
  socket or use Docker-in-Docker.
- **Reuse containers across runs** with `.WithReuse(true)` plus the
  `testcontainers.reuse.enable=true` setting during local
  development, so the suite does not pay the pull-and-start cost
  on every run. Never enable reuse in CI.
- **Pin image tags** (`mcr.microsoft.com/mssql/server:2022-latest`,
  `redis:7-alpine`). `latest` moves under you and breaks the suite
  on a random morning.
- **Wait strategies:** Testcontainers waits for the container's
  port by default. For SQL Server, add an explicit wait for the log
  line ("SQL Server is now ready") when startup is slow on CI.
- **Ryuk / resource reaper:** Testcontainers starts a small helper
  container to clean up orphaned containers. It needs a free port
  and Docker socket access; disable it only if the environment
  forbids it, and clean up manually instead.

## Key Takeaways

- Testcontainers gives each test run a real, fresh database —
  migrations, constraints and dialect behaviour are all tested for
  real, which the in-memory provider cannot do.
- A fixture starts the containers once per test class and hands
  their connection strings to a custom `WebApplicationFactory`.
- Keep tests independent with Respawn, per-test transactions, or a
  fresh container per test — in that order of speed.
- Pin image tags; `latest` moves under you and breaks the suite on
  a random morning.
- Docker must be running wherever the tests run, locally and in CI.
