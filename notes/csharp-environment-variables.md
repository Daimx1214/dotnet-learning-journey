# Environment Variables in C#

Environment variables are name/value pairs supplied by the operating system
or the hosting process. They are the standard way to pass configuration that
changes between machines — connection strings, API endpoints, feature flags —
without recompiling the application or committing secrets to source control.

## Reading a Variable

`Environment.GetEnvironmentVariable` returns `null` when the variable is not
set, so always handle the missing case explicitly:

```csharp
string? connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("DB_CONNECTION is not set.");
    return 1;
}
```

`Environment.ExpandEnvironmentVariables` expands `%NAME%` placeholders inside a
larger string, which is handy for paths stored in configuration:

```csharp
string path = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Documents\app.log");
```

## Setting a Variable for the Current Process

`Environment.SetEnvironmentVariable` changes the variable only for the
current process (and child processes it starts afterwards). It does not
modify the user's or machine's persistent environment:

```csharp
Environment.SetEnvironmentVariable("APP_MODE", "worker");
Console.WriteLine(Environment.GetEnvironmentVariable("APP_MODE")); // worker
```

Passing `null` as the value deletes the variable from the process block:

```csharp
Environment.SetEnvironmentVariable("APP_MODE", null);
```

On Windows there are also `EnvironmentVariableTarget.User` and
`EnvironmentVariableTarget.Machine` targets that persist values in the
registry; on Linux and macOS those targets are effectively no-ops for
reading, so portable code should stick to the process target.

## Listing All Variables

`Environment.GetEnvironmentVariables` returns a dictionary of everything set
for the process. It is useful for diagnostics, but be careful: dumping it to
logs can leak secrets.

```csharp
foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
{
    Console.WriteLine($"{entry.Key} = {entry.Value}");
}
```

## Environment Variables in ASP.NET Core

ASP.NET Core reads environment variables through its configuration system.
A double underscore maps to a configuration section separator, so
`Logging__LogLevel__Default=Debug` overrides `Logging:LogLevel:Default` in
`appsettings.json`. The special variable `ASPNETCORE_ENVIRONMENT`
(`Development`, `Staging`, `Production`) selects which
`appsettings.{Environment}.json` file is loaded.

```csharp
var builder = WebApplication.CreateBuilder(args);
string env = builder.Environment.EnvironmentName;
bool isDev = builder.Environment.IsDevelopment();
```

## Pitfalls

- Variable names are case-sensitive on Linux but not on Windows. Code that
  reads `ApiKey` on Windows may silently get `null` in a Linux container
  where the variable was set as `APIKEY`.
- A variable set in one terminal session does not appear in processes that
  were already running; the process environment is a snapshot taken at start.
- Never hard-code a fallback secret when a variable is missing. Failing fast
  with a clear error is safer than running with a default password.
- Values are always strings. Parse numbers and booleans defensively with
  `int.TryParse` / `bool.TryParse` instead of assuming a valid format.

## Key Takeaways

- `Environment.GetEnvironmentVariable` returns `null` for unset variables —
  check before use.
- Process-level sets affect only the current process and its children.
- ASP.NET Core maps `Section__Key` variables onto configuration sections.
- Keep secrets in environment variables (or a secret store), never in code.
