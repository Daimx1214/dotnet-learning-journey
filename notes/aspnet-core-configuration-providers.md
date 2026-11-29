# ASP.NET Core Configuration Providers

Configuration in ASP.NET Core is a layered key-value system. Providers are stacked in a fixed order, and when the same key appears in several providers, the **last provider added wins**. That single rule explains almost every "why is my setting ignored?" mystery.

## Provider Order and Precedence

`WebApplication.CreateBuilder` adds providers in this order (later overrides earlier):

1. `appsettings.json`
2. `appsettings.{Environment}.json` (e.g. `appsettings.Production.json`)
3. User secrets (Development only)
4. Environment variables
5. Command-line arguments

The command-line argument below beats `appsettings.json`, whatever it says:

```bash
dotnet run --Logging:LogLevel:Default=Debug
```

So the mental model is: checked-in defaults at the bottom, environment-specific files above them, secrets above those, and the deployment environment (env vars, CLI args) on top. A value set in an environment variable always beats the same key in `appsettings.json`.

## Reading Configuration

```csharp
// Direct read (no typing, no validation):
string? level = builder.Configuration["Logging:LogLevel:Default"];

// Typed, bound to a POCO:
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("Email"));
```

The colon `:` separates nested keys on all platforms. On the command line or in environment variables, `__` (double underscore) is the separator, because `:` is not valid in all shells: `Logging__LogLevel__Default=Debug`.

## IConfiguration vs IOptions

`IConfiguration` is the raw key-value store — fine for one-off reads, bad for typed settings scattered across the codebase. The options pattern is the right tool:

```csharp
public class EmailSettings
{
    public required string SmtpHost { get; set; }
    public int Port { get; set; } = 587;
}

// In a service:
public class Mailer(IOptions<EmailSettings> options)
{
    private readonly EmailSettings _settings = options.Value;
}
```

- `IOptions<T>` — a single snapshot, read once at startup. Cheapest; use it when settings never change at runtime.
- `IOptionsSnapshot<T>` — re-read per request (scoped). Use it when settings can change between requests.
- `IOptionsMonitor<T>` — current value plus an `OnChange` callback. Use it for long-lived services that must react to a settings change without a restart.

Add `ValidateDataAnnotations` / `ValidateOnStart` to fail fast at startup instead of failing on the first request that touches a missing setting:

```csharp
builder.Services.AddOptions<EmailSettings>()
    .Bind(builder.Configuration.GetSection("Email"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

## reloadOnChange

JSON providers watch their files and reload when they change — but only if you ask for it (it is on by default for `appsettings.json` in the default builder). Only `IOptionsSnapshot` and `IOptionsMonitor` see the new values; `IOptions<T>` keeps the startup snapshot forever.

```csharp
builder.Configuration.AddJsonFile("custom.json",
    optional: true, reloadOnChange: true);
```

## Custom Providers

Anything that can produce key-value pairs can be a provider. A simple in-memory provider is one line; a database-backed one needs a custom `ConfigurationProvider`:

```csharp
// In-memory override (useful in tests):
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["FeatureFlags:NewCheckout"] = "true"
});

// Database-backed provider sketch:
public class DatabaseConfigurationProvider : ConfigurationProvider
{
    private readonly string _connectionString;
    public DatabaseConfigurationProvider(string connectionString)
        => _connectionString = connectionString;

    public override void Load()
    {
        // SELECT [Key], [Value] FROM AppSettings, then:
        // Data[key] = value;
    }
}
```

Register it with a matching `IConfigurationSource`. Database providers should cache aggressively and reload on a timer, not per request — configuration is read far more often than it changes.

## Key Naming Conventions

- Use PascalCase section names and keys: `Email:SmtpHost`, `ConnectionStrings:ShopDb`.
- Keep the hierarchy shallow (two or three levels); deep nesting is hard to override with environment variables.
- Prefix environment variables per app (`SHOP_Email__SmtpHost`) and strip the prefix with `AddEnvironmentVariables("SHOP_")` to avoid collisions with system variables.
- Never commit secrets: `appsettings.json` holds defaults, user secrets hold local dev secrets, and production secrets come from the host (environment variables, Key Vault, or the platform's secret store).

## Key Takeaways

- Providers stack in a fixed order and the last one wins: appsettings → environment file → user secrets → env vars → CLI args.
- Use `IOptions<T>` for startup snapshots, `IOptionsSnapshot<T>` per request, and `IOptionsMonitor<T>` for change callbacks.
- `:` separates nested keys in code; `__` separates them in environment variables.
- `ValidateOnStart` fails fast on a bad or missing setting instead of failing on the first request.
- Custom providers are just key-value sources — in-memory for tests, database-backed for dynamic settings — but cache them, don't hit the database per read.
