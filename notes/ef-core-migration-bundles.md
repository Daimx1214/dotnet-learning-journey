# EF Core Migration Bundles (EF Core)

A migration bundle is a self-contained executable that applies your EF Core migrations. Instead of shipping the `dotnet-ef` tool and your source code to the server, you build one binary and run it at deploy time — the same binary runs in every environment, with the connection string supplied at runtime.

## Creating a Bundle

Install the EF Core tools once, then bundle from your project directory:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations bundle
```

This produces an `efbundle` executable in your project folder. The bundle contains the compiled migrations and the EF Core runtime, but not your application code — it is a small, focused deploy tool.

```bash
# Self-contained: no .NET runtime needed on the target machine.
dotnet ef migrations bundle --self-contained -r linux-x64

# Name the output and target a specific context.
dotnet ef migrations bundle --output ./deploy/efbundle --context AppDbContext
```

The `--self-contained` flag plus a runtime identifier (`-r linux-x64`, `-r win-x64`, `-r osx-arm64`) makes the bundle runnable on a machine with no .NET installed at all, which is exactly what you want on a locked-down production server.

## Running a Bundle

The bundle applies all pending migrations to the database named in its connection string, then exits. It does nothing else:

```bash
./efbundle
./efbundle --verbose
```

By default it reads the connection string the same way your app does at design time — usually from `appsettings.json` or an environment variable such as `ConnectionStrings__DefaultConnection`. The same binary therefore migrates dev, staging, and production; only the connection string changes. Pass `--verbose` when a deploy fails so the SQL it tried to run shows up in the log.

The bundle is idempotent: if the database is already up to date, it checks the `__EFMigrationsHistory` table, finds nothing pending, and exits successfully without running anything.

## Bundles in CI/CD

The standard pipeline shape is: build the bundle in CI, publish it as an artifact, and run it as a deploy step before the new app version starts:

```yaml
# GitHub Actions sketch
- run: dotnet ef migrations bundle --self-contained -r linux-x64 -o ./efbundle
- uses: actions/upload-artifact@v4
  with:
    name: efbundle
    path: ./efbundle

# Deploy job: download the artifact, then run it.
# The connection string comes from a secret, never from source control.
- run: ./efbundle
  env:
    ConnectionStrings__DefaultConnection: ${{ secrets.PROD_CONNECTION_STRING }}
```

Run the bundle **before** deploying the new application code when migrations only add things, so the new code never starts against an old schema. For destructive changes (dropping a column the old code still reads), deploy in two phases: first a migration that only adds, then the code change, then a later migration that removes.

## Bundles vs Other Ways to Apply Migrations

| Approach | When it fits |
|---|---|
| `dbContext.Database.Migrate()` at startup | Simple apps, single instance; risky with multiple replicas racing to migrate |
| `dotnet ef database update` on the server | Needs the SDK and source on the server |
| SQL scripts (`dotnet ef migrations script`) | DBAs want to review every statement before it runs |
| Migration bundle | CI/CD deploys, no SDK on the server, one artifact per release |

Bundles and SQL scripts are not rivals: generate the script in CI for review, and ship the bundle as the thing that actually runs. Both come from the same migration set, so they can never disagree.

## Key takeaways

- `dotnet ef migrations bundle` builds a standalone executable that applies pending migrations.
- Add `--self-contained -r <rid>` so the bundle runs on machines with no .NET runtime.
- The connection string is supplied at runtime (environment variable or config), so one bundle serves every environment.
- Bundles are idempotent and read `__EFMigrationsHistory` before doing anything.
- In CI/CD, build the bundle, publish it as an artifact, and run it before the new app version starts.
