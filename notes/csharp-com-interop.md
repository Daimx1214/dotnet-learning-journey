# COM Interop in .NET

COM interop lets .NET code call Component Object Model components — classic Windows APIs, Office automation, shell extensions — and lets COM clients call .NET objects. The runtime bridges the two worlds with Runtime Callable Wrappers (RCWs) for COM objects used from .NET, and COM Callable Wrappers (CCWs) for .NET objects exposed to COM.

## Runtime Callable Wrappers (RCWs)

When .NET code uses a COM object, the runtime creates an RCW: a managed proxy that holds the COM interface pointer, translates method calls, and marshals arguments between the two type systems. You never see the RCW directly — you work with an interface, and the RCW is created behind the scenes.

```csharp
// Excel automation: Application is a COM object; the RCW is created implicitly.
var excel = new Microsoft.Office.Interop.Excel.Application();
excel.Visible = true;
Workbook workbook = excel.Workbooks.Add();
workbook.Sheets[1].Cells[1, 1].Value = "Hello from .NET";
```

The RCW also manages the COM object's lifetime. It holds a reference count on the COM object and releases it when the RCW is garbage-collected — which is why COM objects sometimes stay alive longer than expected (see "Releasing COM Objects" below).

## Declaring COM Interfaces with [ComImport]

When no interop assembly exists, declare the interface yourself with `[ComImport]`, a `Guid`, and an `InterfaceType`:

```csharp
[ComImport]
[Guid("00000000-0000-0000-C000-000000000046")] // IUnknown
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IUnknown
{
    void QueryInterface(ref Guid riid, out IntPtr ppvObject);
    uint AddRef();
    uint Release();
}
```

The `Guid` must match the COM interface's IID exactly, and `InterfaceType` must match how the interface is defined: `InterfaceIsIUnknown` for raw v-table interfaces, `InterfaceIsIDispatch` for late-bound automation interfaces, or `InterfaceIsDual` for interfaces that support both. Getting the interface type wrong produces calls that corrupt the stack or return garbage — the compiler cannot check this for you.

Marshalling attributes control how data crosses the boundary:

```csharp
[ComImport]
[Guid("12345678-1234-1234-1234-123456789012")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMyService
{
    void GetName([MarshalAs(UnmanagedType.BStr)] out string name);
    void Process([MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] byte[] data, int length);
}
```

Strings cross as `BSTR` by default in COM, arrays need explicit length information, and structs must be blittable or given explicit layout. Every parameter that is not a simple value type deserves a `MarshalAs` decision.

## ComWrappers: The Modern, Source-Generated Path

The built-in RCW system relies on runtime-generated wrappers, which are not available in Native AOT and carry runtime overhead. .NET 5+ offers `ComWrappers`, a low-level API that lets you build your own wrappers with full control — and .NET 7+ adds source generators (`[GeneratedComInterface]`, `[GeneratedComClass]`) that generate them at compile time:

```csharp
[GeneratedComInterface]
[Guid("12345678-1234-1234-1234-123456789012")]
internal partial interface ICalculator
{
    int Add(int a, int b);
}
```

The source generator emits the v-table marshalling code at build time, so there is no runtime code generation and the interface works in Native AOT. `ComWrappers` is the path for new interop code that must be trimmable or AOT-compatible; the classic RCW path remains the simpler choice for desktop apps and Office automation.

## Marshalling Rules Worth Knowing

| .NET type | COM representation | Notes |
| --- | --- | --- |
| `string` | `BSTR` | Allocated by the caller, freed by the callee's convention |
| `bool` | `VARIANT_BOOL` | `true` is -1, not 1 — do not pass a raw C `BOOL` |
| `int`, `long` | `I4`, `I8` | Blittable, no conversion cost |
| `DateTime` | `DATE` (double) | Days since 30 Dec 1899 |
| `decimal` | `DECIMAL` | Preserves scale, unlike `double` |
| `object` | `VARIANT` | Runtime type decides the variant type |
| Arrays | `SAFEARRAY` | Needs `SizeParamIndex` or a fixed size |

The two classic bugs are `bool` (a .NET `true` marshalled as `VARIANT_BOOL` is -1; a C++ `BOOL` `true` is 1, and mixing them up inverts every check) and `string` ownership (a `BSTR` returned from COM is freed by the RCW, but a `BSTR` you allocate and pass in must be freed by you).

## Releasing COM Objects

RCWs are released by the garbage collector, which is non-deterministic. In a loop that creates many COM objects (writing thousands of Excel cells), unreleased RCWs keep the COM server alive and can exhaust its resources. Release explicitly:

```csharp
Workbook workbook = excel.Workbooks.Add();
Worksheet sheet = (Worksheet)workbook.Sheets[1];

try
{
    sheet.Cells[1, 1].Value = "Data";
}
finally
{
    // Release in reverse order of acquisition.
    Marshal.FinalReleaseComObject(sheet);
    Marshal.FinalReleaseComObject(workbook);
}
```

`Marshal.ReleaseComObject` decrements the RCW's reference count by one; `FinalReleaseComObject` releases it completely. Call them in reverse acquisition order, and never use a COM object after releasing it — the RCW becomes unusable and the next call throws. Note the classic trap: every property access like `workbook.Sheets[1]` creates a *new* RCW, so `excel.Workbooks.Add().Sheets[1]` without storing the intermediate creates RCWs you can never release. Assign every intermediate to a variable.

## When to Avoid COM

COM interop is a bridge to legacy technology, not a first choice:

- **Office automation**: prefer the Open XML SDK or a library like ClosedXML for generating documents — no Office install, no out-of-process COM server, and it works on Linux.
- **New Windows APIs**: prefer WinRT projections (`CsWinRT`) or plain P/Invoke over COM wrappers.
- **Cross-platform code**: COM is Windows-only. Any COM call makes the code unportable, so isolate it behind an interface with a non-COM implementation for other platforms.
- **Performance-sensitive paths**: each COM call crosses an apartment boundary and a marshalling layer. A tight loop of COM calls is orders of magnitude slower than the equivalent managed code.

Use COM when there is genuinely no managed alternative — automating a third-party application that only exposes a COM API, or calling a legacy component you cannot rewrite.

## Key Takeaways

- The runtime wraps COM objects in Runtime Callable Wrappers (RCWs); you call interfaces and the RCW handles marshalling and lifetime.
- Declare COM interfaces with `[ComImport]`, the exact `Guid`, and the correct `InterfaceType`; a wrong interface type corrupts calls silently.
- Watch marshalling traps: `bool` maps to `VARIANT_BOOL` (-1 for true) and `string` maps to `BSTR` with specific ownership rules.
- Release COM objects explicitly with `Marshal.FinalReleaseComObject` in reverse order, and store every intermediate RCW in a variable so it can be released.
- Prefer `ComWrappers` and source-generated interfaces for Native AOT; avoid COM entirely when a managed library (Open XML SDK, WinRT, P/Invoke) can do the job.
