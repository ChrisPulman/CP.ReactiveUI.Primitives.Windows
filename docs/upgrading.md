<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Upgrading

This guide lists the changes that an application can notice, and says what to do about each of them.

Version 3.0.0 only adds features. It removes nothing from 2.1.0 and changes no existing signature. The new major version stands for the size of the release, and not for a break with 2.1.0.

- You use 2.1.0: read [From 2.1.0](#from-210). The rest of this guide describes changes that you already have.
- You use 2.0.0: read [From 2.1.0](#from-210) and [From 2.0.0](#from-200).

`CP.ReactiveUI.Primitives.Windows.Reactive` changed in the same way as `CP.ReactiveUI.Primitives.Windows`. Its namespaces start with `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop` in place of `CP.ReactiveUI.Primitives.Windows.Desktop`.

- [From 2.1.0](#from-210)
- [From 2.0.0](#from-200)
- [Steps for every application](#steps-for-every-application)
- [Logging](#logging)
- [Trimming and Native AOT](#trimming-and-native-aot)
- [Native values and text](#native-values-and-text)
- [User32](#user32)
- [Kernel32, packages, Restart Manager, and registry](#kernel32-packages-restart-manager-and-registry)
- [GDI and bitmaps](#gdi-and-bitmaps)
- [COM contracts](#com-contracts)
- [Icons, cursors, and Shell32](#icons-cursors-and-shell32)
- [File dialogs](#file-dialogs)
- [Clipboard](#clipboard)
- [Keyboard and mouse](#keyboard-and-mouse)
- [Raw input](#raw-input)
- [Windows and window events](#windows-and-window-events)
- [DPI and display](#dpi-and-display)
- [App windows and composition](#app-windows-and-composition)
- [Window messages and sessions](#window-messages-and-sessions)
- [Restart and end of session](#restart-and-end-of-session)
- [Devices](#devices)
- [Sound](#sound)
- [Power and timers](#power-and-timers)
- [Installed software](#installed-software)
- [System monitoring and WMI](#system-monitoring-and-wmi)
- [Citrix and Internet Explorer](#citrix-and-internet-explorer)
- [New members](#new-members)

## From 2.1.0

Update all packages of the family together. Version 3.0.0 needs the same version of `ReactiveUI.Primitives` as 2.1.0. These members behave slightly differently:

| Member | Change | What to do |
| --- | --- | --- |
| `RegistryMonitor.ObserveChanges` | Reports a change that happens while your observer runs, after your observer returned. 2.1.0 could lose it. Calls of your observer never overlap. | Nothing in most cases. An observer that writes to the watched key gets another report for its own change, so compare the value before you write it. |
| `RegistryMonitor.ObserveChanges` without a `registrationScheduler` | Watches the key before `Subscribe` returns. 2.1.0 started later when you subscribed inside work of `Sequencer.CurrentThread`. | Nothing. |
| `WindowsSessionListener` | Reports only the events of the session of your process, also when the shared message window gets the events of other sessions. | Nothing. Pass `SessionListenerScope.AllSessions` for the events of [all users](system-and-security.md#session-events-of-all-users). |
| `SharedMessageWindow` | Gets `WM_WTSSESSION_CHANGE` for the sessions of all users when a listener with `SessionListenerScope.AllSessions` starts, until the last `WindowsSessionListener` of the process ends. | Compare `LParam`, which is the session id, when you read this message yourself. |
| `PowerSettingListener` | Reports a setting that Windows refuses on a thread pool thread. 2.1.0 called your error handler on the thread of the shared message window or on the thread that subscribes. | Nothing in most cases. Use `ObserveOn` when your error handler needs the UI thread. |
| `IsTopLevel`, `GetTopLevelWindows`, `GetLinkedWindows`, `ObserveCaptionChanges` | Read the title that Windows stores, without a message to the window. 2.1.0 waited without a limit when another thread of your process owned the window and was busy. | Nothing in most cases. A window that answers `WM_GETTEXT` itself and stores no title counts as a window without a title. |
| Members that need a text, such as `RestartManager.JoinSession`, `ServiceTarget.ForName`, and `WindowsManagement.Query`, on .NET Framework | A `null` text throws an `ArgumentNullException`, as on .NET 10 and later. 2.1.0 threw an `ArgumentException`. An empty text still throws an `ArgumentException`. | Nothing in most cases, because a `catch` of `ArgumentException` also catches the new one. |
| The packages on .NET Framework | NuGet adds references to the .NET Framework assemblies that the public members need. The desktop packages add `PresentationCore`, `PresentationFramework`, `System.Drawing`, `System.Windows.Forms`, `System.Xaml`, and `WindowsBase`. With 2.1.0, a Windows Forms project got the error CS0012 for members such as `AsInteropWindow()`, which exist for a form and for a WPF window. | Nothing. You can remove references that you added for this reason. |

The new types and extension methods can have the same names as your own, for example `HotKey` or `ServiceStatus`. When the compiler reports an ambiguous type (CS0104), add an alias such as `using HotKey = Contoso.Input.HotKey;`. When it reports an ambiguous extension method (CS0121), call the method through its class. For the method of this library, this is for example `InteropWindowStateExtensions.SetTopmost(window, true)`. For your own method, use your own class.

[New members](#new-members) links to the guides of the new features.

## From 2.0.0

The rest of this guide lists the changes since version 2.0.0. Start with [Steps for every application](#steps-for-every-application). Then read the sections of the features you use. Each section lists first what stops your code from compiling, then what gives a different result, then what throws an exception that 2.0.0 did not throw. A section leaves out the parts that have no entries.

## Steps For Every Application

1. **Update all packages of the family together.** Do not mix 2.0.0 with a later version of another package.
2. **Update `ReactiveUI.Primitives` to 11.2.0 or later** when your project references it directly. For the `.Reactive` package, this applies to `ReactiveUI.Primitives.Reactive`. Version 2.0.0 used 10.4.1; a direct reference to an older version than the packages need makes the restore fail with a package downgrade error. An application that uses `ReactiveUI.WinForms` 28.1.0 also needs a change in its forms, see [Windows Forms With ReactiveUI](../README.md#windows-forms-with-reactiveui).
3. **Add your own references to log4net and System.Management** if your code uses them. The packages do not install them any more. See [Logging](#logging) and [System monitoring and WMI](#system-monitoring-and-wmi).
4. **Rebuild every assembly that was compiled against 2.0.0**, including your own libraries and plug-ins. The compiler copies enumeration values into the calling assembly, and the values in the table below are different.
5. **Fix the compile errors.** Two public signatures changed on [`IOleCommandTarget`](#com-contracts), [`EndSessionMessage`](#restart-and-end-of-session) is a class now, and the properties of the Citrix [`SessionTime`](#citrix-and-internet-explorer) have another type. Trimmed and Native AOT applications can also get [new warnings](#trimming-and-native-aot).

### Changed Constants

These members have the values of the Windows SDK. Rebuild the code that uses them. Convert numbers that you stored in settings or files. [`MonitorFrom`](#user32) can also need a different member.

| Member | 2.0.0 | Later |
| --- | --- | --- |
| `MonitorFrom.DefaultToNull` | 1 | 0 |
| `MonitorFrom.DefaultToPrimary` | 2 | 1 |
| `SystemMetric.SM_CXVSCROLL` | 3 | 2 |
| `SystemMetric.SM_CYHSCROLL` | 20 | 3 |
| `SystemMetric.SM_CYVSCROLL` | 2 | 20 |
| `DeviceCaps.SHADEBLENDCAPS` | 45 | 120 |
| `ColorSpace.PROFILE_LINKED` | 1466527265 | 1279872587 |
| `ColorSpace.PROFILE_EMBEDDED` | 1466527266 | 1296188740 |
| `DialogDpiChangeBehaviors.DisableControlRelayout` | 3 | 4 |
| `DwmWindowAttributes.Last` | 38 | 39 |

In 2.0.0 the three scroll bar metrics returned the size of another scroll bar part. Remove code that exchanged them.

### Changed Structure Sizes

`RawInputHeader`, `RawHID`, `RawInput`, `RawInputDeviceInfoMouse`, `DevBroadcastDeviceInterface`, `DevBroadcastPort`, and `DevBroadcastHandle` have the size and field offsets of the Windows SDK. If you read or write them with your own pointers, take the size from `Marshal.SizeOf<T>()` and remove fixed sizes and offsets.

## Logging

**Compile errors**

The packages do not install log4net any more. If your own code uses it, add your own reference.

**Different results**

The packages write to `Microsoft.Extensions.Logging`. A log4net configuration has no effect on them, and nothing is logged until you assign a logger factory. Assign it once at startup. This sample needs the package `Microsoft.Extensions.Logging.Console`:

```diff
+using CP.ReactiveUI.Primitives.Windows;
+using Microsoft.Extensions.Logging;

-log4net.Config.XmlConfigurator.Configure();
+using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
+WindowsLogging.LoggerFactory = loggerFactory;
```

The logger category is the full name of the type that writes the entry. The log4net loggers had the same name, so you can keep your filters. See [Logging](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/README.md#logging) in the README.

To write the entries to log4net, add a log4net provider for `Microsoft.Extensions.Logging` to the factory.

## Trimming And Native AOT

The packages support trimming and Native AOT on .NET 10 and later.

**Compile errors**

Two members need reflection or built-in COM. The build warns when a trimmed or Native AOT application uses them. The warning is an error when your project treats warnings as errors.

| Member | What to do |
| --- | --- |
| `BitmapScaleHandler.WithComponentResourceManager` | Use `BitmapScaleHandler.Create` with a provider that opens the image from a manifest resource stream. |
| `ExtendedWebBrowser` | Use another browser control in a trimmed or Native AOT application. |

## Native Values And Text

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `NativeSizeTypeConverter` | Writes `width,height`. 2.0.0 wrote `height,width`, but read the first number as the width. | Exchange width and height once in text that 2.0.0 saved, as shown below. Remove code that exchanged them after reading. |
| `NativePoint`, `NativeSize`, and `NativeRect` converters | Always write numbers in the invariant culture. | Parse the text with the invariant culture, or with the converter. |
| `WindowPlacementTypeConverter` | Adds a fifth text segment when the placement has flags. | Accept five segments if you parse the text yourself. 2.0.0 cannot read text with five segments. |
| `NativePoint.Offset`, `NativePointFloat.Offset` | A coordinate whose offset is left out keeps its value. 2.0.0 set it to 0. | Set the coordinate to 0 yourself if you relied on that. |
| `NativeRect.Intersect2` | Returns the shared area, or an empty rectangle when there is none. | Remove your own correction of the result. |
| `NativeRectFloat.Contains` | Compares the exact floating-point values. The right and bottom edges are outside. | Check calls that test points on an edge. |
| Equality of `NativePointFloat`, `NativeSizeFloat`, `NativeRectFloat` | Compares exact values. Values with infinite parts are equal to themselves. | Compare with your own tolerance when you need one. |
| Hash codes of the point, size, and rectangle types | Have different values. | Do not store hash codes. |
| Hash codes, `IsEmpty`, and `NativeSize.CompareTo` | Do not throw `OverflowException` for large or negative values. | Remove handlers for that exception. |
| `NativeRect` to `System.Drawing` and WPF rectangles | Keeps large coordinates exactly. | Nothing. |
| `Win32.GetHResult(Win32Error)` | Returns 0 for `Win32Error.Success`. | Remove a special case for success. |
| `Win32.GetMessage` | Returns the complete message. 2.0.0 stopped at 256 characters or at the first unusual character. | Check code that compares message text. |
| `GetAttributeOfType`, `GetEnumDescription` | Return `null` for an undefined or combined enumeration value. 2.0.0 threw an exception. | Test the result for `null`. |
| `Msg.Time` | Is correct when Windows has run for more than 24.9 days. | Remove your own correction. |
| `WindowsVersion` | Reports the real Windows version on .NET Framework, also without a compatibility manifest. | Check version tests that relied on the lower version. |

Correct a size that 2.0.0 saved as text one time, before you save it again:

```csharp
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.TypeConverters;

string savedText = "600,800"; // 2.0.0 wrote height,width.
NativeSizeTypeConverter converter = new();
NativeSize saved = (NativeSize)converter.ConvertFromInvariantString(savedText)!;
NativeSize corrected = new(saved.Height, saved.Width); // 800 wide, 600 high
string newText = converter.ConvertToInvariantString(corrected)!; // "800,600"
```

**New exceptions**

| Member | Exception |
| --- | --- |
| `GetAttributeOfType`, `GetEnumDescription` | `ArgumentNullException` for a `null` value or attribute type. |
| `WindowPlacementTypeConverter` | `NotSupportedException` for text with unknown flags. |

## User32

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `MonitorFrom` | Has the Windows SDK values and is not a flags enumeration. | Choose the member again, as shown below. |
| `ScrollBarInfo.ThumbTop`, `ThumbBottom` | Return the right edge. 2.0.0 exchanged them. | Remove code that exchanged them. |
| `User32Api.GetText` | Returns captions longer than 260 characters completely. | Nothing. |
| `User32Api.GetTextFromWindow` | Returns only the characters that the window copied, and `null` when it copied none. | Test the result for `null`. |
| `User32Api.GetTitleBarInfoEx` | Returns empty information when the window does not answer within one second. 2.0.0 waited without a limit. | Test `Bounds` for an empty rectangle. |
| `User32Api.SendMessage` with `int` parameters | Keeps the sign of negative values in a 64-bit process. | Nothing. |
| `User32Api.SystemParametersInfo` with `SPI_GETDESKWALLPAPER` | Grows the text buffer to the size that you pass. | Nothing. |
| `SafeCurrentInputDesktopHandle` | Gives the thread its previous desktop back when you dispose the handle on the thread that created it. | Create and dispose the handle on the same thread. Keep it open while you need the input desktop. |

In 2.0.0 two members had the number of another option. `DefaultToPrimary` returned the nearest monitor, and `DefaultToNull` returned the primary monitor. Keep the member when its name says what you want. To keep the result of 2.0.0, change the member:

```diff
 using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
 using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

 IntPtr windowHandle = myForm.Handle;
 IntPtr nearestMonitor = User32Api.MonitorFromWindow(
     windowHandle,
-    MonitorFrom.DefaultToPrimary);
+    MonitorFrom.DefaultToNearest);

 IntPtr primaryMonitor = User32Api.MonitorFromWindow(
     windowHandle,
-    MonitorFrom.DefaultToNull);
+    MonitorFrom.DefaultToPrimary);
```

`MonitorFrom.None` still returns no monitor when the window is on none. It is another name for `DefaultToNull`.

**New exceptions**

| Member | Exception |
| --- | --- |
| `User32Api.EnumWindows`, `User32Api.EnumChildWindows` | `ArgumentNullException` for a `null` callback. |

## Kernel32, Packages, Restart Manager, And Registry

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `Kernel32Api.GetProcessPath` | Returns the path of elevated and protected processes too, and paths longer than 511 characters. | Remove your own fallback. |
| `PsApi.GetModuleFilename`, `PsApi.GetProcessImageFileName` | Return paths longer than 511 characters completely. | Nothing. |
| `PackageInfo.CurrentPackageFullName` | Does not end with a null character. Is `null`, and `IsRunningOnUwp` is `false`, when the package query fails for any reason. | Remove code that trims the null character. |
| `Kernel32Api.GetPackageFullName` | Limits the passed length to the capacity of the builder. A builder that is too small gives `ERROR_INSUFFICIENT_BUFFER` and the needed length. | Handle that result: enlarge the builder and call again. |
| `RestartManagerApi.RmGetList` | Reduces the requested count to the length of the array. | Pass an array that is large enough. |
| `RestartManager.GetProcessesUsingResources` | Reads the list again while it grows, up to eight times. | Nothing. |
| Restart Manager progress callbacks | An exception from the callback is thrown after the native call has returned. The callback gets no more reports after its first exception. That exception takes precedence over a native error. | Catch the exception of your callback at the call that shuts down or restarts applications. |
| `RegistryMonitor` | Reports the error code of the registry function, for example 2 for a missing key. | Check code that compares error codes. |
| `RegistryMonitor` | Reports no change when the thread that subscribed ends (Windows 8 and later). | Nothing. |

**New exceptions**

| Member | Exception | What to do |
| --- | --- | --- |
| `Kernel32Api.GlobalSize` | `OverflowException` for a memory object larger than `int.MaxValue`. | Use `Kernel32Api.GlobalSizeNative`, which returns `nuint`. |
| `RestartManagerApi.RmRegisterResources` | `ArgumentOutOfRangeException` when a count is greater than the length of its array. | Pass the real length. |

## GDI And Bitmaps

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `BitmapInfoHeader`, `BitmapV4Header`, `BitmapV5Header` | Compute the image size from rows that are aligned to 4 bytes. | Remove your own padding of the size. |
| `BitmapFileHeader` | Computes the file size and the pixel offset from the real header size. Counts the palette of 1 to 8 bit images when `ColorsUsed` is 0. | Remove your own correction of the offset. |
| `BitfieldColorMask` | Has the red, green, and blue masks in the order and at the bit positions of a device-independent bitmap. | Remove code that exchanged the colors. |
| `BitmapAccessor` | Reads the rows of bottom-up bitmaps correctly. You can dispose it more than once. | Remove code that turned the rows around. |
| `Bgra32.AlphaBlend` | Combines the alpha of both pixels. 2.0.0 treated the target as opaque. | Set the alpha to 255 when you need an opaque result. |
| `AreRectangleCornersVisisble` | Tests the corners inside the rectangle, and returns `false` for an empty rectangle. | Use the correctly spelled `AreRectangleCornersVisible`. The old name calls it. |
| `SafeGraphicsDcHandle` | Does not throw when the device context cannot be released. | Remove handlers for that exception. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `BitmapAccessor.GetRowSpan`, `ProcessRows`, `PaletteSpan` | `ObjectDisposedException` after `Dispose`. |
| `BitBlt`, `StretchBlt`, `SafeHBitmapHandle`, `SafeIconHandle`, and the `Gdi32Api` methods that take a safe handle | `ArgumentNullException` for a `null` argument. |

## COM Contracts

**Compile errors**

`IOleCommandTarget.QueryStatus` and `IOleCommandTarget.Exec` take a pointer to the command group in place of a `Guid`. `IntPtr.Zero` means the standard command group. In 2.0.0 the call did not match the native interface.

Change your implementation, and read the group from the pointer. The attribute and the `partial` keyword are for .NET 10 and later. The attribute needs `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` in your project file.

```diff
+using System.Runtime.InteropServices;
+using System.Runtime.InteropServices.Marshalling;
 using CP.ReactiveUI.Primitives.Windows.Interop.Com;

-public sealed class CommandTarget : IOleCommandTarget
+[GeneratedComClass]
+public sealed partial class CommandTarget : IOleCommandTarget
 {
     private const int NotSupported = unchecked((int)0x80040100); // OLECMDERR_E_NOTSUPPORTED

-    public int QueryStatus(Guid commandGroup, int commandCount, IntPtr commands, IntPtr commandText) => NotSupported;
+    public int QueryStatus(IntPtr commandGroup, int commandCount, IntPtr commands, IntPtr commandText) => NotSupported;

-    public int Exec(Guid commandGroup, int commandId, int commandOptions, IntPtr input, IntPtr output)
+    public int Exec(IntPtr commandGroup, int commandId, int commandOptions, IntPtr input, IntPtr output)
     {
-        Console.WriteLine($"{commandGroup}: {commandId}");
+        Guid? group = commandGroup == IntPtr.Zero ? null : Marshal.PtrToStructure<Guid>(commandGroup);
+        Console.WriteLine($"{group}: {commandId}");
         return NotSupported;
     }
 }
```

A caller passes the address of the GUID:

```diff
+using System.Runtime.InteropServices;
 using CP.ReactiveUI.Primitives.Windows.Interop.Com;

 static int Execute(IOleCommandTarget target, Guid commandGroup, int commandId)
 {
-    return target.Exec(commandGroup, commandId, 0, IntPtr.Zero, IntPtr.Zero);
+    IntPtr group = Marshal.AllocHGlobal(Marshal.SizeOf<Guid>());
+    try
+    {
+        Marshal.StructureToPtr(commandGroup, group, fDeleteOld: false);
+        return target.Exec(group, commandId, 0, IntPtr.Zero, IntPtr.Zero);
+    }
+    finally
+    {
+        Marshal.FreeHGlobal(group);
+    }
 }
```

**Different results**

On .NET 10 and later, `IOleCommandTarget` and `IOleWindow` are source-generated COM interfaces. A class of yours that you hand to native code through generated COM must be `partial` and have the attribute `[GeneratedComClass]`, as in the sample above.

## Icons, Cursors, And Shell32

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `IconInfo`, `IconInfoEx`: `BitmaskBitmapHandle`, `ColorBitmapHandle` | Return handles that do not own the bitmap. Disposing them does not delete it. | Take ownership with `CreateBitmaskBitmapHandle` and `CreateColorBitmapHandle`, as shown below. |
| `IconInfoEx.Dispose` | Deletes each bitmap once and clears the handles. | Dispose the structure, or use the two `Create` methods, but not both. |
| `IconHelper.CountAssociatedIcons` | Returns the number of icons in the file, or 0 when the file cannot be read. | Remove your own correction of the number. |
| Window icon lookup (`GetIconForWindowHandle`, `GetIconFromWindow`) | Returns the icon of the window class when the window has no icon of its own. | Nothing. |
| `ExtractVistaIcon`, `IconHelper.GetAppLogo` | Return a 32-bit ARGB bitmap that does not depend on the source stream. | Remove code that keeps the stream open for the bitmap. |
| `IconHelper.GetAppLogo`, and `GetIcon` for the window of a Store app | Can also return an `Icon`. 2.0.0 returned `null` for this type. | Dispose the icon. |
| `ExtractVistaIcon` | Reads the stream to its end, and returns `null` for incomplete icon data. | Test the result for `null`. |
| `CursorHelper.DrawCursorOnGraphics` | Applies the translation and scale of the graphics to every cursor. | Remove your own correction for masked cursors. |
| `CursorHelper.DrawCursorOnBitmap` | Leaves the pixels and their alpha unchanged where the cursor is transparent. | Remove code that repaired the alpha. |
| `CapturedCursor.ColorLayer`, `MaskLayer` | Have the size of the captured cursor. 2.0.0 used the scaled system cursor size. | Take the size from `CapturedCursor.Size`. |
| `Shell32Api.SHGetFileInfo` | Sends your requested attributes to the shell when `ShellGetFileInfoFlags.AttributeSpecified` is set. | Create the structure with `ShellFileInfo.ForAttributes`. |

Dispose the bitmaps of an icon with handles that own them. Call each `Create` method at most once.

```diff
 using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
 using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.Structs;
 using CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles;
 using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

 using System.Drawing.Bitmap bitmap = new(32, 32);
 using SafeIconHandle iconHandle = new(bitmap);
 if (NativeIconMethods.GetIconInfo(iconHandle, out IconInfo iconInfo))
 {
-    using SafeHBitmapHandle mask = iconInfo.BitmaskBitmapHandle;
-    using SafeHBitmapHandle color = iconInfo.ColorBitmapHandle;
+    using SafeHBitmapHandle mask = iconInfo.CreateBitmaskBitmapHandle();
+    using SafeHBitmapHandle color = iconInfo.CreateColorBitmapHandle();
 }
```

**New exceptions**

| Member | Exception |
| --- | --- |
| `Shell32Api.ExtractIconEx` with two `out` handles | `ArgumentOutOfRangeException` when `amountIcons` is not 0 or 1. |
| `IconHelper.CountAssociatedIcons` | `ArgumentNullException` for a `null` path. |
| `CursorHelper.DrawCursorOnGraphics` | `ArgumentNullException` for `null` graphics. |

Use the overload with arrays to extract several icons. You own the returned handles.

```diff
 using CP.ReactiveUI.Primitives.Windows.Native.Shell;
+using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

 string path = @"C:\Windows\System32\shell32.dll";
-int count = Shell32Api.ExtractIconEx(path, 0, out IntPtr large, out IntPtr small, 4);
+IntPtr[] largeIcons = new IntPtr[4];
+int count = Shell32Api.ExtractIconEx(path, 0, largeIcons, null);
+foreach (IntPtr handle in largeIcons)
+{
+    using SafeIconHandle icon = new(handle); // Destroys the icon.
+}
```

## File Dialogs

**Different results**

| What changed | What to do |
| --- | --- |
| The dialogs keep the default options of Windows, return only file system items, and accept only existing folders. | Remove your own checks for virtual items. |
| The dialogs ignore an initial directory or a place that the shell rejects. 2.0.0 threw an exception when the dialog was shown. | Check the folder yourself before you show the dialog, if a missing folder matters to you. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `FileOpenDialogBuilder.AddFilter`, `FileSaveDialogBuilder.AddFilter` | `ArgumentNullException` for a `null` name or pattern. |

## Clipboard

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `ClearContents` | Works. 2.0.0 always threw `EntryPointNotFoundException`. | Remove your replacement. |
| Clipboard text | Ends at its first null character. | Remove code that trims it. |
| `SetExcludeClipboardContentFromMonitorProcessing`, `SetCloudClipboardOptions` | Write nothing when the content must not be excluded. In 2.0.0 passing `false` excluded the content too. | Call `ClearContents` to remove an exclusion that is already on the clipboard. |
| `SetAsStream` | Copies a stream without seek support only up to the given size. A stream that fails leaves the clipboard unchanged. | Pass the right size. |
| `ClipboardNative.ClipboardUpdateEvents` | Skips and logs an update while another application keeps the clipboard open. 2.0.0 ended the stream with an error. | Remove code that subscribed again after that error. |
| `ClipboardUpdateEvents`, `ClipboardRenderFormatRequests` | Can be subscribed to again after they failed or completed. | Nothing. |
| `ClipboardRenderFormatRequest.RenderAllFormats` | Is `false` when `IsDestroyClipboard` is `true`. `AccessToken` is `null` then. | Test `IsDestroyClipboard` on its own. |
| `ClipboardNative.AccessAsync` | Cancellation ends all waits, including the wait for the message window. | Nothing. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `ClearContents` | `Win32Exception` when Windows cannot empty the clipboard. |
| `SetDelayedRenderedContent` | `Win32Exception` when Windows rejects the format. |
| `RegisterFormat`, `MapFormatToId` | `Win32Exception` when Windows cannot register the format. 2.0.0 returned 0. |
| `SetAsBytes`, `SetFileNames`, `SetAsStream` | `ArgumentNullException` for missing content. |
| `ClipboardNative.Access`, `ClipboardNative.AccessAsync` | `ArgumentOutOfRangeException` for a negative number of retries or a negative retry interval. |

## Keyboard And Mouse

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `KeyboardHookEventArgs.IsSystemKey` | Is `true` for every system key message, including combinations with Alt. | Check conditions that expect `false` for Alt combinations. |
| `KeyboardHookEventArgs.IsLeftAlt` | Is not set for F10 without Alt, or for the release of an Alt key. | Check code that waits for the release of Alt. |
| `KeyboardHookEventArgs.EventTime` | Is correct when Windows has run for more than 24.9 days. | Remove your own correction. |
| `KeyHelper.VirtualCodeToLocaleDisplayText` | Returns the right names for the right-hand keys, the Windows keys, and Print Screen. | Check code that compares the names. |
| `KeySequenceHandler` | Treats the first key after a timeout as the start of a new sequence. Accepts modifier keys that stay down between two steps. | Remove code that sent the first key again. |
| Generated absolute mouse positions | Are rounded up, so the pointer reaches the requested pixel. | Remove corrections of one pixel. |

**New exceptions**

| Member | What changed | What to do |
| --- | --- | --- |
| `KeyboardHook.KeyboardHookEvents`, `MouseHook.MouseHookEvents` | End with a `Win32Exception` through `OnError` when Windows does not install the hook. A later subscription tries again. | Pass an `onError` handler. Subscribe on a thread that has a message loop. |
| Exceptions from your hook subscriber | End only that subscription. They are logged with event id 2300 and passed to `OnError`. The next hook still receives the event. | Handle exceptions inside your subscriber. |
| `KeySequenceHandler` without keys | `ArgumentException` when you create or configure it. | Pass at least one key. |
| The key handlers, `KeyboardHookExtensions.Where`, `KeyboardInputGenerator`, `NativeInput.SendInput`, `Input.CreateMouseInputs`, `Input.CreateKeyboardInputs` | `ArgumentNullException` for a `null` argument. | Pass a value. |

```csharp
using System.IO;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

// Subscribe on a thread that runs a message loop, and keep the subscription while you need the keys.
IDisposable keys = KeyboardHook.KeyboardHookEvents.Subscribe(
    key =>
    {
        try
        {
            Console.WriteLine(key.Key);
        }
        catch (IOException error)
        {
            Console.Error.WriteLine(error.Message);
        }
    },
    error => Console.Error.WriteLine($"The hook is not installed: {error.Message}"));
```

## Raw Input

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `RawInputMonitor.ObserveRawInput`, `RawInputDeviceMonitor.ObserveDeviceChanges` | Deliver only events of the devices that you name. In 2.0.0 every call returned the stream of the first call. | Name every device that you want to observe, as shown below. |
| Device registration | Ends when the last subscriber leaves. | Keep the subscription while you need `WM_INPUT` messages. |
| `RawInputDeviceMonitor.ObserveDeviceChanges` | Reports a device that Windows cannot describe with only its handle. 2.0.0 ended the stream with an error. | Accept events without device details. |
| `WM_INPUT` messages | Are not marked as handled, so other handlers of the shared message window receive them. | Ignore them in handlers that do not expect them. |
| `RawInputEventArgs.IsForeground` | Looks only at the input code in the message. | Nothing. |
| `RawHID.GetData` | Returns at most the first 16 bytes of the reports. | Read `RawInputEventArgs.HidData` for all bytes. `RawHID.ReportSize` and `RawHID.ReportCount` give the layout. |
| `RawMouse.State`, `RawMouse.ButtonState` | Contain only their flags. `ButtonState` does not include the wheel distance. | Remove code that masked the value. |
| `RawInputApi.GetAllDevices`, `RawInputDeviceMonitor.GetDevicesSnapshot` | Skip devices that are removed while the list is read. | Nothing. |
| `RawInputApi.GetRawInputData` | Limits the size to the size of `RawInput`, and returns -1 for larger HID input. | Use `ObserveRawInput` and `HidData` for HID devices. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

// One stream with the events of both devices.
IDisposable input = RawInputMonitor
    .ObserveRawInput(RawInputDevices.Keyboard, RawInputDevices.Mouse)
    .Subscribe(
        args => Console.WriteLine($"{args.RawInput.Header.Type}: {args.HidData.Length} HID bytes"),
        error => Console.Error.WriteLine(error.Message));
```

**New exceptions**

| Member | Exception |
| --- | --- |
| `ObserveRawInput`, `ObserveDeviceChanges` | At the call: `ArgumentNullException` for `null`, `ArgumentException` for an empty list, and `NotSupportedException` for an unknown device. |
| `RawInputApi.GetAllDevices`, `RawInputDeviceMonitor.GetDevicesSnapshot` | `Win32Exception` when Windows cannot count the devices. 2.0.0 returned an empty list. |
| `RawInputApi.RegisterRawInput` | `ArgumentNullException` for a `null` argument. |

## Windows And Window Events

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `GetCaption` | Returns the title of a window of the calling thread. 2.0.0 returned an empty string. | Remove your own code for these windows. |
| `IsTopLevel`, `GetTopLevelWindows`, `GetLinkedWindows` | Include the windows of the calling thread, such as your own main window. | Compare the handle or the process ID to leave them out. |
| `GetInfo` | Cuts the bounds only for child windows. Owned pop-up windows keep their full bounds. | Remove your own correction. |
| `PrintWindow` | Captures the whole window rectangle, including the invisible borders. Returns `null` for an empty window. | Crop the bitmap if you need only the visible part. Test the result for `null`. |
| `GetVisibleLocation` | Returns the origin of the working area when the window has to move. 2.0.0 returned the origin of the display. | Remove your own correction for the taskbar. |
| `GetChildren` | Sets `ParentWindow` only on direct children. Deeper windows report their real parent. | Check code that expects the queried window as the parent of every result. |
| `Maximize`, `Minimize`, `Restore` | Clear the cached information and placement of the window. | Remove your own refresh. |
| `SetPlacement` | Clears the cached information, and the cached maximized and minimized state. | Remove your own refresh. |
| `WindowScroller.Start`, `WindowScroller.End` | Return `false` in mouse wheel mode when the window does not reach the boundary, and in keyboard mode when Windows does not accept the key input. | Test the result. |
| `WindowScroller.WheelDelta` | `GetWindowScroller` sets a value from 120 to 32767. | Remove your own limit. |
| `WindowScroller.ScrollWheelLinesFromRegistry` | Is -1 when Windows scrolls one page at a time. | Handle the negative value. |
| `EnvironmentMonitor.EnvironmentChangeEvents` | Can be subscribed to again after the stream ended. | Nothing. |

**New exceptions**

| Member | What changed | What to do |
| --- | --- | --- |
| `WinEventHook` observers | An exception from your observer ends only that subscription. It is logged with event id 2300 and passed to `OnError`. | Handle exceptions inside your observer. |
| `WindowsEnumerator` streams | Send `OnError` when a callback fails. | Pass an `onError` handler. |
| `WindowsEnumerator` predicates | An exception from your predicate reaches the caller after the enumeration has ended. | Catch it at the call. |
| The interop window extensions, `AsInteropWindow`, `ApplyPlacement`, `RetrievePlacement`, and `Handle` of a WPF window | `ArgumentNullException` for a `null` argument. | Pass a value. |

## DPI And Display

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `NativeDpiMethods.EnableDpiAware` | Returns `false` when Windows refuses the change, for example because the manifest already sets the DPI awareness. | Do not treat `false` as an error when you use a manifest. |
| `NativeDpiMethods.GetThreadDpiAwarenessContext`, `SetThreadDpiAwarenessContext` | Return a member of `DpiAwarenessContext`, or `None` when the context is unknown or the call fails. | Compare with the members and remove casts from handles. |
| `NativeDpiMethods.ScopedThreadDpiAwarenessContext` | Restores the earlier context only when you dispose the scope on the thread that created it. | Dispose the scope on the same thread, and do not keep it across an `await`. |
| `DpiHandler` scale and unscale methods | Use 96 DPI until the DPI is known. 2.0.0 used 0. `CurrentDpi` stays 0 until then. | Remove a special case for size 0. |
| `DpiHandler` of a form | Follows the form when its handle is created again. Completes when the form is disposed. | Remove code that attached the handler again. |
| `DpiHandler` of a context menu | Is disposed when the menu handle is destroyed. | Create a new handler for a new menu. |
| `AttachDpiHandler` | Creates the handle at once when the form, menu, or WPF window has none. WPF raises `SourceInitialized` during the call. | Set `AllowsTransparency` and subscribe to `SourceInitialized` before the call. |
| `AttachDpiHandler` | Leaves the DPI awareness of the thread as it was. 2.0.0 changed it until the handler was disposed. | Set the DPI awareness of the thread yourself if later windows need it. |
| `DpiHandler` constructors | Leave the DPI awareness of the thread as it was. 2.0.0 changed it until the handler was disposed. | Construct your window inside `DpiHandler.CreatePerMonitorWindow`, or inside a `NativeDpiMethods.ScopedThreadDpiAwarenessContext` scope. |
| `AttachDpiHandler` for a WPF window | Scales the content once. 2.0.0 applied the DPI on top of the scale of WPF after a DPI change. | Remove your own transform that corrected the size. |
| `DpiHandler.ObserveDpiChanges` | Starts with the last change when the DPI is already known. | Accept an earlier first report. |
| `DpiHandler.ObserveDpiChanges` of a handler that ended | A new subscription completes at once without a change. 2.0.0 threw an `ObjectDisposedException` when the handler was disposed. | Remove code that catches the exception. |
| `BitmapScaleHandler` | Requests bitmaps for 96 DPI while the DPI is unknown. Runs a new action at once when the DPI is known. | Accept an earlier first call of the action. |
| `BitmapScaleHandler` with a scaler | Disposes the bitmap of the provider when the scaler returns a different bitmap. | Return a new bitmap from each call of the provider. |
| `BitmapScaleHandler.SimpleBitmapScaler` | Returns a 32-bit ARGB bitmap for indexed formats and other formats that cannot be drawn on. | Check code that expects the source format. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `AttachDpiHandler`, `BitmapScaleHandler.Create`, `BitmapScaleHandler.WithComponentResourceManager` | `ArgumentNullException` for a `null` argument. |
| `AttachDpiHandler` for a form | `ObjectDisposedException` for a disposed form. |
| `AttachDpiHandler` for a WPF window | `InvalidOperationException` for a closed window. |

## App Windows And Composition

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `GetAppLauncher` | Returns the app launcher whether it is visible or not. | Test `IsLauncherVisible` if you need a visible launcher. |
| Search for app windows on Windows 8.1 | Finds windows of the class for that Windows version. | Nothing. |
| `DwmApi.GetSharedSurface`, `DwmApi.UpdateWindowShared` | Always return the `HRESULT` of `ERROR_NOT_SUPPORTED`, because Windows has no documented function for them. | Remove the calls. |
| `DwmApi.DwmpStartOrStopFlip3D` | Always returns `false`, for the same reason. | Remove the call. |

## Window Messages And Sessions

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `SharedMessageWindow` streams | Complete when the message window was destroyed. The next subscription creates a new window. | Subscribe again when you need messages after completion. |
| `SharedMessageWindow` | Ignores `WM_CLOSE` from other processes, but still publishes the message. | Dispose your subscriptions to close the window. |
| `ObserveWindowMessages` for a Windows Forms control | Attaches to the control when you subscribe. Continues when the control creates its handle again, can be subscribed again, and completes when the control is disposed. | Subscribe before the first message that you need. |
| `WindowsSessionListener.Stop` | Holds back events until you call `Start` again. | Call `Start` after `Stop`. |
| `WindowsSessionListener.Dispose` | Completes the subscribers. | Use the completion to clean up. |
| `WinProcHandler` | Disposes the `Disposable` of its hooks when the message window is destroyed. | Do not use the object of a hook after that. |

**New exceptions**

| Member | What changed | What to do |
| --- | --- | --- |
| `SharedMessageWindow` streams | End with a `Win32Exception` through `OnError` when the window cannot be created. | Pass an `onError` handler. |
| An observer of `SharedMessageWindow`, or of a stream that uses it, that throws | Is removed from the stream. The exception is logged with event id 2300 and passed to `OnError`. 2.0.0 ended the process. | Handle exceptions inside your observer, and subscribe again if you need more messages. |
| `SharedMessageWindow.ObserveWindowMessages` | An exception from the setup or teardown callback ends that stream with `OnError`. `ArgumentNullException` for a `null` callback. | Pass an `onError` handler and both callbacks. |
| `WindowsSessionListener` | A failed registration arrives as an `InvalidOperationException`. Its inner exception is the `Win32Exception` of Windows. | Read the inner exception for the reason. |
| `WinProcHandler.Subscribe` | `ArgumentNullException` for a `null` hook. | Pass a hook. |
| `ObserveWindowMessages` for a Windows Forms control | `ArgumentNullException` for `null`. `ObjectDisposedException` for a disposed control. | Subscribe before you dispose the control. |

## Restart And End Of Session

**Compile errors**

`EndSessionMessage` is a sealed class in place of a record struct, so an observer can answer the system through it. All observers of a stream get the same object.

| Member | What changed | What to do |
| --- | --- | --- |
| `Handled` and `Result` of `EndSessionMessage` | Can be set at any time, not only in an object initializer. | Set them on the message that your observer gets. |
| `with` expression, deconstruction, `==`, and `!=` | `with` and deconstruction do not compile. `==`, `!=`, and `Equals` compare the reference, not the values. | Set the properties, and compare `Msg` and `EndSessionReason`. |
| Constructor of `EndSessionMessage` | The parameters are named `msg` and `endSessionReason`. | Change named arguments. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

bool hasUnsavedChanges = true;
IDisposable endSession = ApplicationRestartManager.ObserveEndSessionMessages().Subscribe(message =>
{
    if (message.Msg == WindowsMessages.WM_QUERYENDSESSION && hasUnsavedChanges)
    {
        message.Handled = true;
        message.Result = 0; // Refuses the end of the session.
    }
});
```

**Different results**

In 2.0.0, `ApplicationRestartManager.ObserveEndSessionMessages` never delivered an event and never called a handler. Both work, so check code that did not run before.

| Member | What changed | What to do |
| --- | --- | --- |
| `onQuerySession` | `true` lets the session end and `false` refuses. The code of 2.0.0 had the opposite meaning. When several handlers answer, one refusal is final. | Check the value that you return, as shown below. |
| `onEndSession` | Is not called when the end of the session was cancelled. Windows ignores the returned value. | Do not use the return value to refuse. |
| `Handled` and `Result` of `EndSessionMessage` | Answer the system. Nothing read them in 2.0.0. `Result` starts at 1 for `WM_QUERYENDSESSION`, and 0 refuses. One refusal is final. | Set them before your observer returns, not after an operator such as `ObserveOn`. |
| `ObserveEndSessionMessages` with a handler | Returns an independent stream for each call. The handlers run only while the stream has a subscriber. A message that a handler answers is not emitted. | Subscribe to the returned stream and keep the subscription. |

```diff
 using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
 using ReactiveUI.Primitives;

 bool hasUnsavedChanges = true;
 IDisposable endSession = ApplicationRestartManager
-    .ObserveEndSessionMessages(reason => hasUnsavedChanges)
+    .ObserveEndSessionMessages(reason => !hasUnsavedChanges) // true lets the session end.
     .Subscribe(message => Console.WriteLine(message.EndSessionReason));
```

## Devices

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `DeviceNotification.DeviceNotificationEvents` | Also emits events that have no device structure, such as `DevNodesChanged` and `ConfigChanged`. The `TryGet` methods return `false` for them. | Test the result of the `TryGet` method, as shown below. |
| `DeviceNotification.ObserveDeviceNotifications(deviceClass)` | Has no device interfaces of other classes, and has each event once, also while other device streams are active. | Nothing. |
| `DeviceNotificationEvent` | Copies its data, so you can keep it after the message. | Remove your own copy. |
| `DeviceInterfaceClass.Keyboard` | Has the identifier of the keyboard class, `884B96C3-56EF-11D1-BC8C-00A0C91405DD`. 2.0.0 used the identifier of the HID class. | Use `DeviceInterfaceClass.Hid` to keep the earlier result. |
| `DeviceInterfaceClass.BluetoothLeDevice` | Has the identifier `781AEE18-7733-4CE4-ADD0-91F41C67B592`. | Replace a stored identifier. |
| `DevBroadcastDeviceInterface.DisplayName` | Does not start with a backslash. | Remove code that trims it. |
| `DevBroadcastHandle` equality | Compares all event data. | Compare the properties that you need. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
using ReactiveUI.Primitives;

IDisposable devices = DeviceNotification.DeviceNotificationEvents.Subscribe(change =>
{
    if (change.TryGetDevBroadcastDeviceInterface(out var device))
    {
        Console.WriteLine($"{change.EventType}: {device.DisplayName}");
    }
});
```

## Sound

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `WinMm.PlaySystemSound` | Plays the requested sound. | Check that the sound is the one you want to hear. |
| `WinMm.Play(byte[])` | Plays a copy of the array. `StopPlaying`, or the next call that plays an array, releases the copy. | Remove code that pins the array or keeps it alive. |

## Power And Timers

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `PowerBroadcastListener` | Can be subscribed to again after the message window was destroyed. | Nothing. |
| `PowerManagementApi.Shutdown`, `Restart`, `Sleep`, `Hibernate` | Enable the shutdown privilege first. The privilege stays enabled until the process ends. | Remove your own privilege code. The account must hold the privilege. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `WaitableTimer` | `ObjectDisposedException` when the timer is disposed before or during a wait. |
| `SystemStateApi.OpenWaitableTimer` | `ArgumentException` for a `null` or empty name. |
| `SystemStateApi.SetWaitableTimer`, `SystemStateApi.CancelWaitableTimer` | `ArgumentNullException` for a `null` handle. |

## Installed Software

**Different results**

`InstallationInformation.InstalledSoftware` returns 64-bit programs, 32-bit programs, and programs of the current user. The list is longer than in 2.0.0, and a program can be in it more than once. Entries that cannot be read are skipped and logged. Remove duplicates if your application shows the list:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Software;

List<SoftwareDetails> programs = InstallationInformation.InstalledSoftware()
    .Where(program => !string.IsNullOrEmpty(program.DisplayName))
    .GroupBy(program => (program.DisplayName, program.DisplayVersion))
    .Select(group => group.First())
    .ToList();
```

## System Monitoring And WMI

**Compile errors**

`ManagementException` and the other types of System.Management come from a package that is not installed any more. Remove the `using System.Management;` line, or add your own reference if you call that library directly.

`WindowsManagement.ObserveChanges` reports failures as `WindowsManagementException` or `UnauthorizedAccessException`, through `OnError`. `WindowsManagementException.Status` gives the reason and `HResult` the WMI error code.

```diff
-using System.Management;
 using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
 using ReactiveUI.Primitives;

 IDisposable processes = WindowsManagement
     .ObserveChanges(@"root\CIMV2", "SELECT * FROM Win32_ProcessStartTrace")
     .Subscribe(
         row => Console.WriteLine(row.Properties["ProcessName"]),
         error =>
         {
-            if (error is ManagementException failure)
+            if (error is WindowsManagementException failure)
             {
-                Console.Error.WriteLine(failure.ErrorCode);
+                Console.Error.WriteLine(failure.Status);
             }
         });
```

`WindowsManagement.Query` does not throw for a WMI failure. It returns a `WmiQueryResult` with `Status`, `Rows`, and `Error`, as in 2.0.0.

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `WithProcesses()` | Clears an earlier `WithProcesses(processId)`. | Call only the one that you want, or call it last. |
| Polling subscriptions | `Dispose` does not wait for a capture that is running. | Do not dispose your `IThermalSensorProvider` right after the subscription. A running capture can still use it. |
| `NetworkMonitoring.ObserveAddressChanges`, `ObserveAvailabilityChanges` | Share one registration with Windows, and skip a capture that fails. An exception from your observer ends only that subscription, and is logged. | Handle exceptions inside your observer. |
| `WindowsManagement` | Accepts `root` and the namespaces below it on the local computer. | Nothing. |
| `ServiceTarget` operations | Have a timeout of 40 seconds. 2.0.0 used 10 seconds. | Do not call them on the UI thread. |
| `ProcessInfo.Architecture` | Is x64 for an emulated x64 process on Arm64. | Check code that expects another value. |
| `ProcessInfo.UserName` | Is the security identifier (SID) when the account has no name. | Accept a SID where you show the name. |
| `PerformanceCounterSample.InstanceName` | Is complete when another part of the path has parentheses. | Remove your own parser. |

**New exceptions**

| Member | What changed | What to do |
| --- | --- | --- |
| Observers of polling and WMI event streams | An exception from your `onNext` handler is not swallowed. Unhandled, it ends the process. | Handle exceptions inside your observer. |
| `BrightnessPanel.SetBrightness` | `InvalidOperationException` when the display has no brightness control. `UnauthorizedAccessException` or `WindowsManagementException` when WMI fails. | Catch these exceptions where you caught `ManagementException`. |

## Citrix And Internet Explorer

**Different results**

| Member | What changed | What to do |
| --- | --- | --- |
| `WinFrame.IsAvailabe` | Is `false` when WFAPI cannot answer a query about the current session. | Use the correctly spelled `WinFrame.IsAvailable`. The old name returns the same value. |
| `WinFrame` | Works in 64-bit processes: it loads `WFAPI64.dll` there and `WFAPI.dll` in 32-bit processes. The DLL is found in the Windows system directory or in a folder of the `PATH` variable of the computer. | If your application added the Citrix folder to its own `PATH`, add it to the `PATH` of the computer. |
| `WinFrame.GetClientIpAddress` | Returns `null` when the query fails or the address is not IPv4. | Test the result for `null`. For an IPv6 client, use `WinFrame.QueryClientAddress` and `ClientAddress.ToIPAddress`. |
| `ClientAddress.ToString`, `ClientInfo.ToString` | Contain the IPv6 address of an IPv6 client. 2.0.0 showed four of its bytes as an IPv4 address. For another address family, the text has no address. | Nothing. |
| `ClientLatency.Avarage`, `ClientLatency.Derivation`, `UserInfo.Domainname` | Return the values of the correctly named `Average`, `Deviation`, and `Domain`. | Use the new names. The old names still work. |
| `ClientDisplay.ColorDepth` | Returns 15 for the native code 16. 2.0.0 returned 32. Citrix does not document this code. Microsoft documents it as 15 bits per pixel for the same structure of Remote Desktop Services. | Accept 15 if you compare the value. |
| `SessionTime.ConnectTime`, `DisconnectTime`, `LastInputTime`, `LogonTime`, `CurrentTime` | Are `DateTimeOffset?` in UTC. 2.0.0 had `double` properties that did not hold a time. The value is `null` when WFAPI gives no valid time. | Use the time directly. Test it for `null`. |
| `CitrixWinFrameLifecycleEventSource.ObserveLifecycleEvents` | Also emits a `CitrixLogoffEvent` when a user logs off. | Accept the new event type if you handle all events. |
| `AppInfo`, `ClientInfo`, `UserInfo` | A missing text is an empty string instead of `null`. | Test it with `string.IsNullOrEmpty`. |
| `NativeCitrixCcmHostSessionApi` | Uses the calling convention of the CCM SDK in 32-bit processes, and UTF-8 for all texts. An installation for all users is used before one of the current user. | Nothing. To choose the module, pass its path to the constructor. |
| Citrix virtual channels | A channel that opens after you disposed the subscription is closed. | Nothing. |
| `InternetExplorerVersion.GetEmbVersion` | Returns 8000 for Internet Explorer 8 and 9000 for Internet Explorer 9. 2.0.0 returned 8888 and 9999. | Pass `ignoreDoctype: true` to keep the earlier numbers. |
| `InternetExplorerVersion.ChangeEmbeddedVersion` without an application name | Uses the name of the running process. 2.0.0 used the name of the entry assembly. | Nothing. Windows looks up the setting by the process name. |

**New exceptions**

| Member | Exception |
| --- | --- |
| `WinFrame.WaitSystemEvent` | `Win32Exception` with the real WFAPI error code. |
| Citrix virtual channels | `InvalidOperationException` through `OnError` when the driver has no streams for the channel. The channel is closed. |

## New Members

You do not have to change code for these.

### Since 2.1.0

| Area | What is new | Guide |
| --- | --- | --- |
| Appearance and windows | Theme, accent color, accessibility settings, title bar and Mica, foreground window, safe restore of a placement, virtual desktops, topmost windows, and screen captures | [Appearance, accessibility and windows](appearance-and-windows.md) |
| Notifications | Notification icon with menu and balloons, flashing windows, and app bars | [Notifications, window attention and app bars](notifications-and-app-bars.md) |
| Taskbar | Progress, small icons, thumbnail buttons, jump lists, and application identity | [Taskbar and jump lists](taskbar-and-jump-lists.md) |
| Application lifecycle | Single instance, start at sign-in, crash dumps, power requests, more power settings, time and region changes, and consoles | [Application lifecycle](application-lifecycle.md) |
| Processes | Opening files and web pages, commands, process jobs, elevation, and the start and end of processes | [Processes](processes.md) |
| Input | Global hot keys, lock keys, keyboard layouts, user activity, touch, pen, application commands, and game controllers | [Input](input.md) |
| Files and shell | Watching folders, file operations, Recycle Bin, known folders, free space, shortcuts, file types, file properties, and previews | [Files and shell](files-and-shell.md) |
| Audio and networks | Audio devices, volume, sound of single applications, internet access, connected networks, and Wi-Fi | [Audio and networks](audio-and-networks.md) |
| System and security | Status of one service, event logs, sessions, credentials, Security Center, and printers | [System and security](system-and-security.md) |

### Since 2.0.0

| Area | Members |
| --- | --- |
| Logging | `WindowsLogging.LoggerFactory` |
| Native values | `NativeRectFloat.Contains(NativePointFloat)`, `ScrollInfo` setters for `Minimum`, `Maximum`, and `PageSize`, `AnimationInfo.IsAnimationEnabled`, more members of `Win32Error`, `WindowsMessages`, `SystemMetric`, `SystemParametersInfoActions`, and `WindowsProducts` |
| User32 | `MonitorFrom.DefaultToNearest`, `User32Api.GetThreadDesktop`, `User32Api.GetFocus`, `User32Api.GetCapture`, `WindowDisplayAffinity.ExcludeFromCapture`, `WindowLongIndex.GWLP_HWNDPARENT` |
| Kernel32 and Restart Manager | `Kernel32Api.GlobalSizeNative`, `Kernel32Api.GlobalFree`, `Kernel32Api.FreeConsole`, `RestartManager.JoinSession`, `RestartManager.CancelCurrentTask`, `RestartManagerApi.RmJoinSession`, `RestartManagerApi.RmCancelCurrentTask` |
| GDI | `AreRectangleCornersVisible`, `GdiBitmap.WidthBytes`, `GdiBitmap.Planes`, `GdiBitmap.BitsPixel`, `GdiBitmap.ToBitsPointer`, `SafeHBitmapHandle(IntPtr, bool)` |
| Shell | `Shell32Api.GetIconCount`, `Shell32Api.ExtractIconEx` with arrays, `Shell32Api.TaskbarState`, `Shell32Api.SetTaskbarState`, `Shell32Api.RegisterAppBar`, `Shell32Api.UnregisterAppBar`, `Shell32Api.SendAppBarMessage`, `ShellFileInfo.ForAttributes`, `AppBarStates.AlwaysOnTop`, `AppBarData.ToWindowHandle`, setters for the bitmap handles of `IconInfo` |
| Message loop | `MessageLoop.ProcessMessages(CancellationToken)` |
| Hooks | `ExtendedKeyFlags.LowerIntegrityInjected` and `ExtendedMouseFlags.LowerIntegrityInjected`, the correct spelling of `LowerIntegretyInjected` |
| Mouse | `MouseHookEventArgs.WheelDelta`, `XButton`, `Flags`, `TimeStamp`, `EventTime`, `GetEventTime`, `IsInjectedByProcess`, `IsInjectedByLowerIntegrityLevelProcess`; `MoveMouseHorizontalWheel` on `MouseInput`, `MouseInputGenerator`, and `InputOperations`; `MouseButtonStates.HorizontalWheel`, `MouseStates.NoCoalesce` |
| Raw input | `RawInputEventArgs.HidData`, `RawHID.ReportSize`, `RawHID.ReportCount` |
| Window events | `WinEventHook.ObserveWinEvents` with `WinEventHookFlags` |
| DPI and composition | `DpiHandler.HandleWindowMessages`, `HandleContextMenuMessages`, `CreatePerMonitorWindow` for your own window procedure; `NativeDpiMethods.GetWindowDpiAwarenessContext`, `AreDpiAwarenessContextsEqual`, `SetDialogDpiChangeBehavior`, `GetDialogDpiChangeBehavior`; `DpiAwarenessContext.UnawareGdiScaled`, `DwmWindowAttributes.SystemBackdropType` |
| Devices | `DeviceNotificationEvent.TryGetDevBroadcastPort`, `TryGetDevBroadcastHandle`; `DevBroadcastHandle.Handle`, `DeviceNotificationHandle`, `EventGuid`, `NameOffset`, `GetData` |
| Sound | `WinMm.Play(string, SoundSettings)`, `WinMm.TryPlay`, `WinMm.TryPlaySystemSound` |
| Power | `PowerManagementApi.EnableShutdownPrivilege` |
| End of session | Setters for `EndSessionMessage.Handled` and `EndSessionMessage.Result`; `ShutdownBlockReason.Create` and `ShutdownBlockReason.Query` for the reason that Windows shows to the user |
| WMI | `WindowsManagementException` |
| Citrix | `WinFrame.IsAvailable`, `WinFrame.QueryClientAddress`, `ClientAddress.ToIPAddress`, `WinFrame.QueryClientDisplay`, `WinFrame.QueryClientLatency`, `WinFrame.QueryAppInfo`, `WinFrame.QueryClientInfo`, `WinFrame.QueryUserInfo`, `WinFrame.QuerySessionTime`, `WinFrame.QueryOsVersion`, `WinFrame.FlushSystemEvents`, `OnLogoff` for Citrix lifecycle events, `ClientLatency.Average`, `ClientLatency.Deviation`, `UserInfo.Domain` |

The [API reference](https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/blob/main/docs/api-reference-generated.md) has the signatures.
