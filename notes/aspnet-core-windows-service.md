# Running ASP.NET Core as a Windows Service

Some internal applications must run on a Windows server without IIS — for
example a background API on a machine with no web server installed. ASP.NET
Core can run as a Windows Service: it starts with the machine, restarts on
failure, and is managed with the standard Services console.

## Adding Windows Service Support

Install the `Microsoft.Extensions.Hosting.WindowsServices` package, then
call `UseWindowsService` on the host builder. For a minimal-hosting app:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService(options =>
{
    options.ServiceName = "MyApiService";
});

var app = builder.Build();
app.MapGet("/", () => "Running as a service");
app.Run();
```

`UseWindowsService` detects whether the process was actually started by the
Service Control Manager. When you run the app from Visual Studio or a
console, it behaves like a normal console app, so debugging still works.

## Content Root and Working Directory

A service's working directory is `C:\Windows\System32`, not the folder the
executable lives in. `UseWindowsService` sets the content root to the
executable's directory, which is what makes `appsettings.json` load
correctly. If you set the content root manually, use
`AppContext.BaseDirectory` rather than `Directory.GetCurrentDirectory()`.

## Publishing and Installing

Publish a self-contained or framework-dependent build, then register it with
`sc.exe` from an elevated prompt:

```powershell
dotnet publish -c Release -r win-x64 --self-contained
sc.exe create MyApiService binPath= "C:\Services\MyApi\MyApi.exe"
sc.exe start MyApiService
```

Note the space after `binPath=` — `sc.exe` requires it. To remove the
service: `sc.exe stop MyApiService` followed by `sc.exe delete MyApiService`.

## Listening Ports and URLs

Without IIS there is no automatic port binding, so configure URLs explicitly
in `appsettings.json` or via environment variables:

```json
{
  "Urls": "http://localhost:5000"
}
```

For HTTPS you must supply a certificate in configuration, since there is no
IIS binding to provide one:

```json
{
  "Kestrel": {
    "Endpoints": {
      "Https": {
        "Url": "https://localhost:5001",
        "Certificate": { "Path": "cert.pfx", "Password": "..." }
      }
    }
  }
}
```

## Pitfalls

- The service runs under the LocalSystem account by default, which has broad
  privileges. Create a dedicated low-privilege account for real deployments
  and grant it only the folders and network access it needs.
- Console output goes nowhere. Configure file or Windows Event Log logging
  before deploying, or failures will be invisible.
- Relative file paths resolve against `System32` unless you anchor them to
  `AppContext.BaseDirectory`.
- Updating the app requires stopping the service first, because the running
  executable is locked.

## Key Takeaways

- `UseWindowsService()` plus the WindowsServices hosting package is all the
  code change needed.
- The content root is fixed up automatically; relative paths still need care.
- Install and manage the service with `sc.exe` from an elevated prompt.
- Run under a least-privilege account and log to a file or the Event Log.
