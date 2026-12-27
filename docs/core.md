<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Native types and Windows interop

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

## Core Native Primitives

Package: `CP.ReactiveUI.Primitives.Windows.Core`. The other three packages install it. The namespaces in the table start with `CP.ReactiveUI.Primitives.Windows`.

Core provides reusable interop building blocks:

| Area | Namespace | Main APIs |
| --- | --- | --- |
| Geometry | `.Native.Structs`, `.Native.Extensions` | `NativePoint`, `NativeSize`, `NativeRect`, and their `Float` variants. They convert implicitly to the `System.Drawing` and WPF types, and from `Point`, `Size`, and `Rectangle` of `System.Drawing`. Extension methods such as `Contains`, `Intersect`, `Union`, `Offset`, and `Inflate` return a new value. |
| Text for settings files | `.Native.TypeConverters` | `NativePointTypeConverter` (`x,y`), `NativeSizeTypeConverter` (`width,height`), `NativeRectTypeConverter` (`x,y,width,height`). The text does not depend on the culture. |
| Pixels | `.Native`, `.Native.Structs.PixelFormats` | `BitmapAccessor<TPixel>` with `Bgra32`, `Bgr24`, or `Indexed8` pixels, and the `Bitmap` extension method `ProcessPixelRows<TPixel>(...)`. |
| Win32 status | `.Native`, `.Native.Extensions` | `Win32.GetLastErrorCode()`, `Win32.GetMessage(...)`, `Win32.GetHResult(...)`, and `Succeeded()`, `Failed()`, and `ThrowOnFailure()` for an `HResult`. |
| Windows version | `.Native` | `WindowsVersion.WinVersion`, `IsWindows10OrLater`, `IsWindows11OrLater`, `IsWindows10BuildOrLater(int)`. They report the real version, whatever the application manifest says. `IsWindows10` is also true on Windows 11. |
| Kernel32 | `.Native.Kernel` | `Kernel32Api.GetProcessPath(int)` (null when the process cannot be opened), `PreventDllHijacking()`, `AttachConsole()`, `AllocConsole()`, `FreeConsole()`, `PackageInfo.CurrentPackageFullName` (null for an application without a package), and `PsApi`. |
| Restart Manager | `.Native.Kernel` | `RestartManager` finds, closes, and restarts the applications that use a file. |
| Registry and security | `.Native.Security` | `RegistryMonitor.ObserveChanges(...)`, and `Advapi32Api.CurrentSessionId`, which returns the security identifier (SID) of the logon session. |
| User32 | `.Native.UserInterface` | `User32Api.EnumDisplays()`, `GetSystemMetrics(...)`, `GetCursorLocation()`, `GetText(IntPtr)`, `GetTextFromWindow(IntPtr)`, `TrySendMessage(...)`, `SetWindowDisplayAffinity(...)`. |
| Shell32 | `.Native.Shell` | `Shell32Api.TaskbarPosition`, `TaskbarState`, `SetTaskbarState(...)`, `RegisterAppBar(...)`, `UnregisterAppBar(...)`, `GetIconCount(...)`. |
| GDI and GDI+ | `.Native.Gdi` | `Gdi32Api`, `GdiPlusApi.ApplyBlur(...)` and `DrawWithBlur(...)`, and the `Graphics` extension methods `BitBlt(...)` and `StretchBlt(...)`. The blur methods return false when GDI+ cannot apply the blur. Windows 10 and later need a radius of at least 20. |
| Safe handles | `.Native.Gdi.SafeHandles`, `.Native.Shell.SafeHandles`, `.Native.UserInterface.SafeHandles` | Handles that release bitmaps, regions, device contexts, selected objects, and icons when you dispose them. |
| COM | `.Interop.Com` | `DisposableCom.Create(comObject)` releases a COM object on `Dispose`. `OleAut32Api.GetActiveObject(progId)` returns a running COM server, or null. `Ole32Api`, `IOleWindow`, `IOleCommandTarget`, `ComProgIdAttribute`. |

Read the Windows version, the last Win32 error, and the monitors. Call `GetLastErrorCode()` directly after the native call that failed:

```csharp
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Extensions;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

Console.WriteLine($"Windows {WindowsVersion.WinVersion}, Windows 11 or later: {WindowsVersion.IsWindows11OrLater}");

Win32Error error = Win32.GetLastErrorCode();
Console.WriteLine($"{error}: {Win32.GetMessage(error)}");

int screenWidth = User32Api.GetSystemMetrics(SystemMetric.SM_CXSCREEN);

NativeRect selection = new(left: 100, top: 100, width: 800, height: 600);
foreach (DisplayInfo display in User32Api.EnumDisplays())
{
    NativeRect visible = display.WorkingArea.Intersect(selection);
    Console.WriteLine($"{display.DeviceName}: {display.Bounds}, shows {visible.Size} of the selection");
}
```

`BitmapAccessor<TPixel>` locks the bitmap until you dispose it. The constructor throws `NotSupportedException` when the pixel format of the bitmap does not match the pixel type: `Bgra32` needs a 32-bit format, `Bgr24` needs `Format24bppRgb`, and `Indexed8` needs `Format8bppIndexed`. Pass `readOnly: true` when you only read. Do not use a row after the accessor is disposed.

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

using Bitmap bitmap = new(200, 100);
using BitmapAccessor<Bgra32> accessor = new(bitmap);

accessor.ProcessRows(static (_, row) => row.Fill(new Bgra32(r: 255, g: 0, b: 0)));
```

`RegistryMonitor.ObserveChanges(...)` reports that something changed in a key or in one of its subkeys. It does not say which value changed, so read the values again. The changes arrive on a thread-pool thread. The next change is watched before your observer runs. A change that happens while your observer runs is reported after it returns, and calls of your observer never overlap. The stream ends with a `Win32Exception` when the key cannot be opened. Its `NativeErrorCode` is 2 when the key does not exist.

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;
using Microsoft.Win32;
using ReactiveUI.Primitives;

IDisposable changes = RegistryMonitor.ObserveChanges(
    RegistryHive.CurrentUser,
    @"Software\MyCompany\MyApp",
    RegistryNotifyFilter.ChangeName | RegistryNotifyFilter.ChangeLastSet)
    .Subscribe(
        _ => Console.WriteLine("A key or a value changed."),
        error => Console.WriteLine($"The key cannot be watched: {error.Message}"));
```

`RestartManager` lists the applications and services that use a file. `Shutdown()` closes them and `Restart()` starts them again. Both calls block until they finish. Another thread can stop them with `CancelCurrentTask()`. All methods throw `Win32Exception` when Windows reports an error. Dispose the session to end it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs;

using RestartManager session = RestartManager.CreateSession();
session.RegisterFile(@"C:\Program Files\MyApp\MyApp.Plugin.dll");

foreach (RmProcessInfo application in session.GetProcessesUsingResources())
{
    Console.WriteLine($"{application.ApplicationName} (process {application.Process.ProcessId}) uses the file.");
}

// These calls close and start real applications.
// session.Shutdown(percent => Console.WriteLine($"{percent} %"));
// session.Restart();
```

Read the position and the state of the taskbar. To observe them, use [`TaskbarMonitor`](desktop-recipes.md#taskbar-and-jump-lists):

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Shell;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;

AppBarData taskbar = Shell32Api.TaskbarPosition;
bool hidesItself = Shell32Api.TaskbarState.HasFlag(AppBarStates.AutoHide);

Console.WriteLine($"The taskbar is at the {taskbar.AppBarEdge} edge: {taskbar.Bounds}, auto-hide: {hidesItself}");
```
