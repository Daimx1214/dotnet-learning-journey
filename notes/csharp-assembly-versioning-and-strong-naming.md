# Assembly Versioning and Strong Naming

## The Problem

A .NET assembly carries three different version numbers, and confusing them causes "works on my machine" deployment bugs and binding failures. On top of that, strong naming signs an assembly with a key pair so the runtime can verify its identity. This note untangles the three versions, explains when each one matters, and shows how strong naming and binding redirects fit in.

## The Three Versions

| Version | Attribute | Purpose |
|---------|-----------|---------|
| Assembly version | `[assembly: AssemblyVersion("1.2.3.4")]` | The identity the runtime binds against; part of the assembly's strong name |
| File version | `[assembly: AssemblyFileVersion("1.2.3.4")]` | Informational; what Windows Explorer shows; used by installers and support |
| Informational version | `[assembly: AssemblyInformationalVersion("1.2.3-beta")]` | Free-form string; usually the SemVer version with commit hash, shown by `dotnet --info` and NuGet |

In SDK-style projects these come from MSBuild properties: `<Version>` sets the informational version (and defaults the other two), `<AssemblyVersion>` and `<FileVersion>` override individually. A typical setup pins `AssemblyVersion` to `1.0.0.0` or `major.minor.0.0` so binding never breaks on patch releases, while `FileVersion` and `Version` track every release.

## Worked Example: What Breaks When the Assembly Version Changes

Library `Acme.Math` ships version `1.0.0.0`. App `Shop` references it and its manifest records `Acme.Math, Version=1.0.0.0`. Then the library ships `1.1.0.0` with a new method but no breaking changes:

- If the app is deployed with `Acme.Math` 1.1.0.0 and no binding redirect, the runtime fails to load it: the manifest demands exactly 1.0.0.0. Error: `FileLoadException: Could not load file or assembly 'Acme.Math, Version=1.0.0.0'`.
- The fix is a binding redirect in the app's config, telling the runtime that 1.0.0.0–1.1.0.0 all map to 1.1.0.0. Modern SDK-style projects generate these redirects automatically (`<AutoGenerateBindingRedirects>true</AutoGenerateBindingRedirects>`, the default for .NET Framework apps).
- If instead the library had kept `AssemblyVersion` at `1.0.0.0` and only bumped `FileVersion` to `1.1.0.0`, the app would load the new DLL with no redirect at all.

That is why the common guidance is: change `AssemblyVersion` only on breaking changes, bump `FileVersion` on every build.

```xml
<!-- Shop.csproj: keep the binding identity stable across patches. -->
<PropertyGroup>
  <Version>1.1.0</Version>
  <AssemblyVersion>1.0.0.0</AssemblyVersion>
  <FileVersion>1.1.0.0</FileVersion>
  <InformationalVersion>1.1.0+sha.9f3c2a1</InformationalVersion>
</PropertyGroup>
```

## Strong Naming

Strong naming signs an assembly with a private key; the public key (or its token, an 8-byte hash) becomes part of the assembly identity. Two assemblies with the same name but different public key tokens are different assemblies to the runtime.

```csharp
// AssemblyInfo.cs (or the SDK equivalent: <SignAssembly>true</SignAssembly>
// with <AssemblyOriginatorKeyFile>Acme.snk</AssemblyOriginatorKeyFile>).
[assembly: System.Reflection.AssemblyKeyFile("Acme.snk")]
```

Practical points:

- A strongly named assembly can only reference other strongly named assemblies. If your library is strong-named, every dependency must be too.
- Strong naming is about identity, not security: the signature proves the assembly was built with the key, but anyone can strip and re-sign it. It prevents accidental collisions (two `Utils.dll` files), not tampering.
- .NET Core / .NET 5+ does not validate strong-name signatures at load time by default (unlike .NET Framework), but the public key token is still part of binding identity, and NuGet packages that are strong-named must stay that way to avoid breaking consumers.
- Keep the `.snk` private key secret and backed up: losing it means you can never ship a compatible update under the same identity. For open-source projects, many teams now use public signing (`<PublicSign>true</PublicSign>`) during development and real signing only in release.

## Binding Redirects

A binding redirect maps a range of requested versions to one deployed version:

```xml
<!-- App.config for a .NET Framework app. -->
<dependentAssembly>
  <assemblyIdentity name="Acme.Math" publicKeyToken="a1b2c3d4e5f6a7b8" culture="neutral" />
  <bindingRedirect oldVersion="0.0.0.0-1.1.0.0" newVersion="1.1.0.0" />
</dependentAssembly>
```

In .NET Core / .NET 5+, binding redirects are largely unnecessary: the runtime rolls forward to the newest compatible version by default, and `deps.json` records the exact resolved versions. Redirects still appear in .NET Framework apps and in some multi-targeted libraries.

## Key Takeaways

- Three versions: `AssemblyVersion` is the binding identity, `FileVersion` is the informational build number, `InformationalVersion` is the free-form SemVer string.
- Keep `AssemblyVersion` stable across non-breaking releases and bump `FileVersion` per build; changing `AssemblyVersion` without a redirect causes a `FileLoadException`.
- Strong naming adds the public key token to the assembly identity; it proves origin, not tamper-resistance, and a strong-named assembly can only reference strong-named assemblies.
- Guard the `.snk` private key: losing it breaks the assembly's identity forever.
- .NET Core+ rolls forward automatically, so binding redirects are mostly a .NET Framework concern.
