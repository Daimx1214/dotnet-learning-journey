# Blazor Hybrid in ASP.NET Core and .NET MAUI

Blazor Hybrid lets you run Blazor components inside a native application. The Razor components render inside a WebView, while the app itself is a real native app with access to device APIs. It is the middle ground between a pure native app and a web app: one shared UI codebase, native packaging and distribution.

## How It Works

A .NET MAUI app hosts a `BlazorWebView` control. The WebView renders your Razor components from the app's embedded `wwwroot` files, and the components run on .NET inside the app process — not on a server, and not compiled to WebAssembly. C# code in the components calls platform services through dependency injection, exactly as it would in any MAUI app.

```xml
<!-- MainPage.xaml: the WebView hosts the Blazor root component. -->
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:blazor="clr-namespace:Microsoft.AspNetCore.Components.WebView.Maui;assembly=Microsoft.AspNetCore.Components.WebView.Maui"
             x:Class="HybridApp.MainPage">
    <blazor:BlazorWebView x:Name="BlazorView" HostPage="wwwroot/index.html">
        <blazor:BlazorWebView.RootComponents>
            <blazor:RootComponent Selector="#app" ComponentType="{x:Type local:Routes}" />
        </blazor:BlazorWebView.RootComponents>
    </blazor:BlazorWebView>
</ContentPage>
```

The `HostPage` (`wwwroot/index.html`) is a plain HTML shell that loads `blazor.webview.js` and provides the `#app` element the root component attaches to:

```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <base href="/" />
    <link rel="stylesheet" href="css/app.css" />
</head>
<body>
    <div id="app">Loading...</div>
    <script src="_framework/blazor.webview.js"></script>
</body>
</html>
```

## Registering Services in MauiProgram.cs

`MauiProgram.cs` is the composition root: it registers the MAUI Blazor services, your app services, and any platform implementations.

```csharp
using Microsoft.Extensions.Logging;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Required: registers BlazorWebView and its supporting services.
        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Platform services are injected into Razor components like any DI service.
        builder.Services.AddSingleton<IFileStorage, FileStorageService>();
        builder.Services.AddSingleton<WeatherService>();

        return builder.Build();
    }
}
```

A component then uses a platform service through ordinary injection:

```razor
@page "/files"
@inject IFileStorage FileStorage

<h3>Saved Files</h3>
<ul>
    @foreach (var file in _files)
    {
        <li>@file</li>
    }
</ul>

@code {
    private IReadOnlyList<string> _files = Array.Empty<string>();

    protected override async Task OnInitializedAsync()
    {
        _files = await FileStorage.ListFilesAsync();
    }
}
```

## Sharing Components with Blazor Web

The strongest argument for Blazor Hybrid is sharing. Put the Razor components in a Razor Class Library and reference it from both the MAUI Hybrid app and a Blazor Web App:

```text
/src
  /HybridApp.Shared        Razor Class Library: pages, components, wwwroot assets
  /HybridApp.Maui          .NET MAUI Blazor Hybrid app (Android, iOS, Windows, macOS)
  /HybridApp.Web           Blazor Web App (Server or WebAssembly)
```

Components that only use injected abstractions (`IFileStorage`, `HttpClient`, `NavigationManager`) work unchanged in both hosts. Only the platform implementations differ: MAUI registers a file-system implementation, the web app registers an API-backed one. Keep components free of `#if` blocks; push platform differences behind interfaces.

## BlazorWebView Lifecycle Events

The WebView exposes two events for initialization work, such as configuring the WebView or registering handlers before content loads:

```csharp
// In MainPage.xaml.cs, after InitializeComponent():
BlazorView.BlazorWebViewInitializing += (sender, e) =>
{
    // Runs before the WebView is created: configure platform WebView settings here.
#if WINDOWS
    e.Configuration.IsWebMessageEnabled = true;
#endif
};

BlazorView.BlazorWebViewInitialized += (sender, e) =>
{
    // Runs after the WebView exists: the native WebView is available via e.WebView.
    // Useful for platform-specific setup, e.g. Android cookie handling.
};
```

Use `BlazorWebViewInitializing` for settings that must be applied before creation, and `BlazorWebViewInitialized` for anything that needs the live WebView instance.

## JavaScript Interop Works the Same

JS interop in Blazor Hybrid is identical to Blazor Web: `IJSRuntime` is available in components, and JavaScript files in `wwwroot` are loaded by the host page.

```razor
@inject IJSRuntime JS

<button @onclick="ShowAlert">Show alert</button>

@code {
    private async Task ShowAlert()
    {
        await JS.InvokeVoidAsync("alert", "Hello from Blazor Hybrid!");
    }
}
```

Because the WebView is local, JS interop calls are fast and never cross a network. You can also call back from JavaScript into .NET with `[JSInvokable]` methods, the same as in Blazor Server or WebAssembly.

## Blazor Hybrid vs the Alternatives

| Approach | UI | Distribution | Offline | Shared code with web |
| --- | --- | --- | --- | --- |
| Blazor Hybrid (MAUI) | Razor in a WebView | App stores | Yes | High, shared components |
| Pure MAUI (XAML) | Native controls | App stores | Yes | Low, XAML is separate |
| Blazor Server | Razor on the server | Web, needs a server | No | High, same components |
| Blazor WebAssembly | Razor in the browser | Web, static hosting | Partial (PWA) | High, same components |

Choose Blazor Hybrid when you already have Blazor components and want them in an app-store app with native device access. Choose pure MAUI XAML when you need fully native controls, the best accessibility behaviour, or the most platform-faithful look. Choose Blazor Web when there is no need for app-store distribution or device APIs at all.

## Key Takeaways

- Blazor Hybrid runs Razor components inside a native app's WebView via the MAUI `BlazorWebView` control; the .NET code runs in the app process.
- Register services in `MauiProgram.cs` with `AddMauiBlazorWebView()`, then inject platform services into components exactly as in any Blazor app.
- Put shared components in a Razor Class Library so the same UI serves both the MAUI Hybrid app and a Blazor Web App.
- `BlazorWebViewInitializing` configures the WebView before creation; `BlazorWebViewInitialized` exposes the live WebView for platform-specific setup.
- JavaScript interop works identically to Blazor Web, and local calls are fast because they never cross a network.
- Prefer Blazor Hybrid when you have existing Blazor components and need app-store distribution; prefer pure MAUI XAML for fully native controls.
