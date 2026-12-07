# AssemblyLoadContext in .NET

Every assembly in .NET loads into an `AssemblyLoadContext` (ALC).
The **default** context loads your application's own assemblies and
everything it references. Custom contexts let you load the *same*
assembly name twice, load a different *version* than the host uses,
and — crucially — **unload** assemblies, which the default context
can never do. That is the foundation of plugin systems.

## Default vs Custom Contexts

```csharp
// The default context: what Assembly.Load uses.
Assembly hostAssembly = Assembly.Load("SharedLib");

// A custom, collectible context: a plugin's own world.
var pluginContext = new AssemblyLoadContext("MyPlugin", isCollectible: true);
Assembly pluginAssembly = pluginContext.LoadFromAssemblyPath("/plugins/MyPlugin.dll");
```

Assemblies in different contexts are isolated: the same type name
loaded in two contexts is **two different types** as far as the
runtime is concerned. A plugin's `IPlugin` and the host's `IPlugin`
are only the same type if the interface assembly is loaded in a
context both sides share — normally the default context. The usual
pattern: shared contracts live in the default context, plugin
implementations live in their own context.

## Collectible Contexts and Unloading

Passing `isCollectible: true` makes the context unloadable:

```csharp
var context = new AssemblyLoadContext("Plugin", isCollectible: true);
var assembly = context.LoadFromAssemblyPath(pluginPath);
var plugin = CreatePluginInstance(assembly); // via the shared contract type

context.Unload(); // assemblies, JITted code and static state are released

// Unloading is asynchronous: confirm it with a weak reference.
var weak = new WeakReference(context);
for (int i = 0; i < 10 && weak.IsAlive; i++)
{
    GC.Collect();
    GC.WaitForPendingFinalizers();
}
Console.WriteLine(weak.IsAlive ? "Still loaded — something holds a reference"
                               : "Unloaded");
```

Unloading only completes when **nothing** references the context's
assemblies — no live object, no static field, no event subscription,
no cached `Type`. A single leaked reference keeps the whole plugin
(and its memory) alive forever. The `WeakReference` loop above is
the standard way to prove the unload actually happened.

## Resolving Plugin Dependencies

A plugin usually ships with its own dependencies in its own folder.
`AssemblyDependencyResolver` reads the plugin's `.deps.json` and
maps assembly names to those files:

```csharp
class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;

    public PluginLoadContext(string pluginPath)
        : base(Path.GetFileNameWithoutExtension(pluginPath), isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        string? path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is not null ? LoadFromAssemblyPath(path) : null;
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        string? path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is not null ? LoadUnmanagedDllFromPath(path) : IntPtr.Zero;
    }
}
```

Returning `null` from `Load` falls back to the default context,
which is how shared contract assemblies resolve to the host's copy
instead of loading a second one.

## Version Conflicts Between Host and Plugin

The classic plugin problem: the host uses `Newtonsoft.Json` 13,
the plugin was built against `Newtonsoft.Json` 12. With a single
context, only one version can load and one side breaks. With a
custom context, each side loads its own version from its own folder
— the conflict disappears, as long as the two versions never need to
exchange a type from that library across the context boundary. The
boundary rule is simple: **only shared contract types cross it**.
Anything else — a JSON object, a logging type, a DTO from a
third-party library — must be converted to a contract type first, or
the runtime will throw when the types do not match.

## When to Use It

- **Plugin systems:** load, update and unload extensions without
  restarting the host (editors, game mods, data-processing
  pipelines).
- **Hot reload of user code:** unload the old version, load the new
  one — the pattern behind script engines and rule engines.
- **Side-by-side versions:** two components that need incompatible
  versions of the same dependency.
- **Isolation:** a crashing or misbehaving plugin's static state is
  contained in its context and discarded on unload.

## Key Takeaways

- The default context loads the app; custom contexts isolate
  plugins, allow duplicate assembly names, and allow different
  versions side by side.
- Only a collectible context (`isCollectible: true`) can be
  unloaded — the default context can never unload.
- Unloading is asynchronous and completes only when nothing
  references the context's assemblies; verify with a
  `WeakReference` plus forced GC.
- `AssemblyDependencyResolver` maps a plugin's `.deps.json` to its
  own dependency files; returning `null` from `Load` falls back to
  the default context for shared contracts.
- Only shared contract types may cross the context boundary —
  anything else must be converted first, or the types will not match.
