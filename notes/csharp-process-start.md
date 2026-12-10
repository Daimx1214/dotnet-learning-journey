# Starting Processes in C#

`System.Diagnostics.Process` launches external programs. The safe,
portable entry point is `ProcessStartInfo` with an explicit argument
list, never a hand-built command string.

## Basic launch

```csharp
using System.Diagnostics;

var startInfo = new ProcessStartInfo
{
    FileName = "git",
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    UseShellExecute = false,
    CreateNoWindow = true,
};
startInfo.ArgumentList.Add("status");
startInfo.ArgumentList.Add("--short");

using var process = Process.Start(startInfo)!;
string output = await process.StandardOutput.ReadToEndAsync();
await process.WaitForExitAsync();
Console.WriteLine($"Exit code: {process.ExitCode}");
```

`ArgumentList` quotes each argument correctly for the platform, which
avoids injection bugs when an argument contains spaces or quotes.

## Reading output without deadlocking

If you redirect both stdout and stderr but read one to completion
before the other, the child can block writing to the unread pipe while
you block waiting: a classic deadlock. Read both concurrently:

```csharp
var stdoutTask = process.StandardOutput.ReadToEndAsync();
var stderrTask = process.StandardError.ReadToEndAsync();
await process.WaitForExitAsync();
string stdout = await stdoutTask;
string stderr = await stderrTask;
```

For streaming output, subscribe to `OutputDataReceived` and call
`BeginOutputReadLine()` instead.

## Timeout and cancellation

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
try
{
    await process.WaitForExitAsync(cts.Token);
}
catch (OperationCanceledException)
{
    process.Kill(entireProcessTree: true);
    throw;
}
```

`Kill(entireProcessTree: true)` also terminates children the process
spawned, which matters for shell wrappers and build tools.

## Worked example: argument quoting

Suppose a filename is `my file.txt`. With `ArgumentList.Add("my file.txt")`
the child receives exactly one argument, `my file.txt`. If you instead
built `Arguments = "cat my file.txt"`, the child would receive two
arguments, `my` and `file.txt`, and fail. On Windows the runtime wraps
the spaced argument in quotes; on Unix it passes it as a single argv
entry. Either way, `ArgumentList` is the correct abstraction.

## Environment and working directory

```csharp
startInfo.WorkingDirectory = "/srv/app";
startInfo.Environment["DOTNET_ENVIRONMENT"] = "Production";
```

`Environment` starts as a copy of the parent's variables; setting a key
to `null` removes it for the child.

## Pitfalls

- `UseShellExecute = true` (the default on Windows) forbids redirection
  and changes how `FileName` is resolved; set it to `false` for tools.
- A non-zero exit code does **not** throw; always check `ExitCode`.
- `Process.Start` throws `Win32Exception` when the executable is not
  found; handle it if the tool is optional.
- Dispose the `Process` object to release the OS handle.
- Never pass unsanitised user input through a shell (`cmd /c`, `sh -c`);
  launch the tool directly with `ArgumentList`.

## Key Takeaways

- Use `ProcessStartInfo` plus `ArgumentList`, never string-built commands.
- Read redirected stdout and stderr concurrently to avoid pipe deadlock.
- Enforce timeouts with cancellation and `Kill(entireProcessTree: true)`.
- Check `ExitCode` yourself; failure is silent otherwise.
