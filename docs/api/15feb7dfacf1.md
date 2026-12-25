<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle)](#api-211096d2fb8a)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle,System.Guid)](#api-4a8cc86fade8)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Dispose](#api-54f490f7db03)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Hide](#api-50f2c513f0c5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.HideBalloon](#api-684b916ee881)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveContextMenuRequests](#api-8cd0fb9ea45d)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveEvents](#api-c6235bf3ca9d)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveMenuSelections](#api-65030024e396)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveSelections](#api-bba9decc85d3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveShown](#api-c925478a5b38)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ReturnFocus](#api-9952f1af82c2)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetIcon(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle)](#api-3862f0728509)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetMenu(System.Collections.Generic.IReadOnlyList{CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem})](#api-98bc257585b2)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetToolTip(System.String)](#api-fefdbd7f4fe5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Show](#api-304c802477ee)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ShowBalloon(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon)](#api-642d9823e15c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.TryGetBounds(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@)](#api-9d39769d9250)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.IsShown](#api-d58d73503a4d)

<a id="api-211096d2fb8a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon class that Windows identifies by its window and a number.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.NotificationIcon(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle icon)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:121`.

- `icon` (`CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle`): The icon to show. The instance keeps a copy, so the caller can close it.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle @icon)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon(@icon);
    }
}
```

<a id="api-4a8cc86fade8"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle,System.Guid)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon class that Windows identifies by a GUID. Windows then keeps the choice of the user whether the icon is always visible.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.NotificationIcon(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle icon, System.Guid identity)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:138`.

- `icon` (`CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle`): The icon to show. The instance keeps a copy, so the caller can close it.
- `identity` (`System.Guid`): The GUID of this icon. Windows ties it to the path of the executable and refuses the icon after the file was moved, unless both files have an Authenticode signature of the same company. Use the GUID for one icon at a time, also across processes. A second icon with the same GUID can remove the first one.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle @icon, global::System.Guid @identity)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon(@icon, @identity);
    }
}
```

<a id="api-54f490f7db03"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Dispose`

Removes the icon from the taskbar and completes the streams. Further calls do nothing.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Dispose()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:370`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Dispose()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-50f2c513f0c5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Hide`

Removes the icon and its balloon from the taskbar until the next call of M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Show.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Hide()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:185`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Hide()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-684b916ee881"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.HideBalloon`

Removes the balloon of the icon, also one that waits for the icon.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.HideBalloon()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:285`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@HideBalloon()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8cd0fb9ea45d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveContextMenuRequests`

Observes the requests for a context menu by mouse or keyboard. An application with its own menu shows it at the position of the event. The menu of M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetMenu(System.Collections.Generic.IReadOnlyList{CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem}) opens after the observers returned, so they can still change its items.

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveContextMenuRequests()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:361`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent>)(receiver.@ObserveContextMenuRequests())).Subscribe(operationObserver);
    }
}
```

<a id="api-c6235bf3ca9d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveEvents`

Observes everything that the user does with the icon and its balloons. Subscribing does not show the icon.

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveEvents()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:344`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent>)(receiver.@ObserveEvents())).Subscribe(operationObserver);
    }
}
```

<a id="api-65030024e396"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveMenuSelections`

Observes the items that the user chooses in the menu of M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetMenu(System.Collections.Generic.IReadOnlyList{CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem}).

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveMenuSelections()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:367`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem>)(receiver.@ObserveMenuSelections())).Subscribe(operationObserver);
    }
}
```

<a id="api-bba9decc85d3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveSelections`

Observes the selections of the icon by mouse or keyboard, which open the main user interface of the application. A double-click also selects the icon, so use either this stream or F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEventKind.DoubleClick.

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveSelections()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:352`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEvent>)(receiver.@ObserveSelections())).Subscribe(operationObserver);
    }
}
```

<a id="api-c925478a5b38"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveShown`

Observes P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.IsShown. Later values arrive on a thread pool thread, on the thread that hides the icon, or on the thread of the shared window when that window ends.

```csharp
public System.IObservable<bool> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveShown()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:336`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return ((global::System.IObservable<global::System.Boolean>)(receiver.@ObserveShown())).Subscribe(operationObserver);
    }
}
```

<a id="api-9952f1af82c2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ReturnFocus`

Returns the keyboard focus to the taskbar. Call it after the user cancelled a window or a menu that the icon opened, so that keyboard users can continue there.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ReturnFocus()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:321`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ReturnFocus()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-3862f0728509"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetIcon(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle)`

Changes the icon.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetIcon(CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle icon)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:196`.

- `icon` (`CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle`): The icon to show. The instance keeps a copy, so the caller can close it.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle @icon, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@SetIcon(@icon)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-98bc257585b2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetMenu(System.Collections.Generic.IReadOnlyList{CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem})`

Sets a simple menu that opens at the icon when the user asks for the context menu. The menu runs on the thread of the shared window with its own message loop, so it needs no window and no message loop of the application. While it is open, the shared window still receives messages, and only the observers that are called after this icon wait for the message that opened the menu. The menu closes when the icon is hidden or disposed. An application with Windows Forms or WPF can show its own menu for M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ObserveContextMenuRequests on its own thread instead, and then does not call this method.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetMenu(System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem> items)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:240`.

- `items` (`System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem>`): The items from top to bottom, or an empty list for no menu. The list is copied. The properties of the items are read when the menu opens, so a later change of an item is visible the next time.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.Collections.Generic.IReadOnlyList<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationMenuItem> @items, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@SetMenu(@items)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-fefdbd7f4fe5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetToolTip(System.String)`

Changes the text that Windows shows when the pointer rests on the icon. A text that is too long is cut.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.SetToolTip(string toolTip)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:215`.

- `toolTip` (`string`): The text, or an empty string when the application shows its own window for F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIconEventKind.PopupOpen. The first tooltip is empty.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.String @toolTip, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@SetToolTip(@toolTip)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-304c802477ee"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Show`

Asks the taskbar to show the icon, now and whenever the taskbar starts again. It does nothing when the icon is already requested.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Show()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:165`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Show()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-642d9823e15c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ShowBalloon(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon)`

Shows a balloon, which Windows 10 and later show as a banner. While the taskbar does not have the icon, the last balloon waits for it. A real-time balloon does not wait and is dropped.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.ShowBalloon(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon balloon)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:264`.

- `balloon` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon`): The balloon to show.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon @balloon, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ShowBalloon(@balloon)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-9d39769d9250"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.TryGetBounds(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@)`

Gets the position of the icon on the screen, for example to open a window next to it.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.TryGetBounds(out CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect bounds)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:299`.

- `bounds` (`CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect`): The bounds in screen coordinates, or an empty rectangle.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver, out global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect @bounds)
    {
        _ = receiver.@TryGetBounds(out @bounds);
    }
}
```

<a id="api-d58d73503a4d"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.IsShown`

Gets a value indicating whether the taskbar has the icon now. It is usually still false when M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.Show returns, and it is also true while the taskbar hides the icon in its overflow area.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon.IsShown { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationIcon.cs:161`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationIcon receiver)
    {
        _ = receiver.@IsShown;
    }
}
```
