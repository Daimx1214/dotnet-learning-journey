# Top-Level Statements in C#

Top-level statements (C# 9) let you write a program without the `class Program { static void Main() }` ceremony. The statements in `Program.cs` become the body of `Main`, and the compiler generates the enclosing class for you. It is the default for new console and minimal-API templates.

## The Basic Shape

```csharp
// Program.cs — no class, no Main method, just statements.
Console.WriteLine("Hello, top-level statements!");

// 'args' is available automatically (string[]).
if (args.Length > 0)
{
    Console.WriteLine($"First argument: {args[0]}");
}

// Local functions and types can be declared after the statements.
SayGoodbye();

void SayGoodbye() => Console.WriteLine("Goodbye!");
```

The generated `Main` is `async Task Main(string[] args)` if you use `await` anywhere, and `void Main(string[] args)` otherwise. `args` is always in scope in top-level code, even if you never mention it.

## Return Codes and Awaiting

```csharp
// Return an int to set the process exit code.
if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: app <input-file>");
    return 1; // exit code 1
}

await ProcessFileAsync(args[0]);
return 0;

async Task ProcessFileAsync(string path)
{
    var text = await File.ReadAllTextAsync(path);
    Console.WriteLine($"Read {text.Length} characters.");
}
```

A top-level `return` sets the exit code; falling off the end returns 0. Because the generated `Main` is async when needed, you can `await` directly at the top level without wrapping anything in a method. Any unhandled exception still crashes the process with a non-zero exit code, as with a classic `Main`.

## What the Compiler Generates

```csharp
// What you write (Program.cs):
Console.WriteLine("Hi");

// Roughly what the compiler generates:
internal static class Program
{
    private static async Task Main(string[] args)
    {
        Console.WriteLine("Hi");
    }
}
```

The generated class is named `Program` and is `internal`. That matters in two cases: if your project already has a class named `Program` (or another file with top-level statements), you get a compile error; and test projects that want to call into the app need `InternalsVisibleTo` or the `Program` class made `public` via `<InternalsVisibleTo>` — you cannot just reference it like a normal class.

## Limits and When Not to Use Them

- **One file only**: a project can have exactly one file with top-level statements. A second one is a compile error.
- **Statements first**: all top-level statements must come before any type or namespace declarations in the file; types go at the bottom.
- **No attributes on Main**: you cannot put `[STAThread]` or similar attributes on the generated `Main`. If you need them, write a classic `Main` instead.
- **No `Main` overloads**: there is no way to define a second entry point or control the exact `Main` signature.
- **Large programs**: for anything beyond a small tool or a minimal API bootstrap, a classic `Program` class with explicit `Main` is easier to navigate, test, and document.

Top-level statements are ideal for console tools, scripts, demos, and the `Program.cs` of a minimal API. They are a poor fit for WPF/WinForms apps (which need `[STAThread]`) and for large programs where an explicit entry point aids readability.

## Key takeaways

- Top-level statements turn `Program.cs` into the body of a compiler-generated `Main`; `args` is available automatically.
- `await` works directly at the top level, and a top-level `return <int>` sets the process exit code.
- Only one file per project may use them, and statements must precede any type declarations in that file.
- The generated `Program` class is `internal`, and you cannot add attributes like `[STAThread]` to the generated `Main`.
- Great for small tools and minimal APIs; prefer an explicit `Main` for large apps or UI apps that need entry-point attributes.
