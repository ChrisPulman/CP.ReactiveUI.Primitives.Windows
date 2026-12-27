<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Input and device recipes

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Devices And Raw Input](#devices-and-raw-input)
- [Keyboard And Mouse Hooks](#keyboard-and-mouse-hooks)
- [Hot Keys, Touch, Pen, And Controllers](#hot-keys-touch-pen-and-controllers)

## Devices And Raw Input

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Devices`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input`

Observe devices and drives that are connected or removed, read raw keyboard, mouse, and HID input, and send input.

| API | Purpose |
| --- | --- |
| `DeviceNotification.DeviceNotificationEvents` | Observe all device notifications. |
| `DeviceNotification.ObserveDeviceNotifications(deviceClass)` | Observe the device interfaces of one `DeviceInterfaceClass`, and the events that belong to no class, such as those of drives. |
| `ObserveDeviceArrivals(...)`, `ObserveDeviceRemovals(...)` | Observe devices that are connected or removed. Without an argument they use `DeviceNotificationEvents`. |
| `ObserveVolumeChanges(...)`, `ObserveVolumeAdditions(...)`, `ObserveVolumeRemovals(...)` | Observe drives that are added or removed. |
| `RawInputMonitor.ObserveRawInput(devices)` | Observe the input of the given kinds of devices, also while your application is in the background. |
| `RawInputDeviceMonitor.GetDevicesSnapshot()` | Get the raw input devices by handle. |
| `RawInputDeviceMonitor.ObserveDeviceChanges(devices)` | Observe raw input devices that are connected or removed. |
| `RawInputApi` | Register raw input for a window of your own, and read raw input data and device information. |
| `NativeInput.SendInput(...)`, `LastInputTimeSpan`, `LastInputDateTime` | Send input records and return the number that were sent; get the time since the last user input. |
| `InputOperations` | [Deferred operations](observables.md#fluent-operations-and-observable-results) that send keys, move the mouse, or read the raw input devices. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Enums;
using ReactiveUI.Primitives;

IDisposable arrivals = DeviceNotification.ObserveDeviceArrivals().Subscribe(
    change => Console.WriteLine($"Arrived: {change.Device.DisplayName}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable usbRemovals = DeviceNotification
    .ObserveDeviceRemovals(DeviceNotification.ObserveDeviceNotifications(DeviceInterfaceClass.UsbDevice))
    .Subscribe(
        change => Console.WriteLine($"USB device removed: {change.Device.FriendlyDeviceName}"),
        error => Console.Error.WriteLine(error.Message));

IDisposable volumes = DeviceNotification.ObserveVolumeAdditions().Subscribe(
    change => Console.WriteLine($"Drive added: {change.Volume.Drives}"),
    error => Console.Error.WriteLine(error.Message));
```

A device can belong to several classes, so one device can cause several events. Use `ObserveDeviceNotifications(deviceClass)` to select a class, as in the sample. All device streams share one registration with Windows.

`DeviceNotificationEvents` also emits events that describe no device, such as `DevNodesChanged`. The `TryGetDevBroadcast...` methods of the event return `false` for them.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

foreach (RawInputDeviceInformation device in RawInputDeviceMonitor.GetDevicesSnapshot().Values)
{
    Console.WriteLine(device.DisplayName);
}

IDisposable keys = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).Subscribe(
    input => Console.WriteLine($"{input.RawInput.Device.Keyboard.VirtualKey}, foreground: {input.IsForeground}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable gamePad = RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad).Subscribe(
    input => Console.WriteLine($"{input.HidData.Length} bytes"),
    error => Console.Error.WriteLine(error.Message));

IDisposable keyboards = RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard).Subscribe(
    change => Console.WriteLine($"{(change.Added ? "Added" : "Removed")}: {change.DeviceInformation.DisplayName}"),
    error => Console.Error.WriteLine(error.Message));
```

- `ObserveRawInput` and `ObserveDeviceChanges` throw an `ArgumentNullException` for `null`, an `ArgumentException` when no device is given, and a `NotSupportedException` for an unknown device. A registration that Windows rejects reaches `OnError` as a `Win32Exception`.
- Calls with the same devices share one stream. The devices are registered for the first subscriber and released after the last one.
- Windows keeps one raw input registration per device kind and process. Don't combine these streams with your own `RawInputApi.RegisterRawInput` call for the same device.
- `HidData` holds all report bytes of a game pad, joystick, or other HID device. It is empty for a mouse or keyboard. `RawInput.Device.HID` tells the number and the size of the reports, and its `GetData()` returns at most the first 16 bytes.
- A removed device can be unknown to Windows. Its `DeviceInformation` then contains only the handle, and it is reported whatever devices you asked for.

## Keyboard And Mouse Hooks

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums` for the key and button names

See keyboard and mouse input of all applications, suppress it, react to key combinations, and generate input. For a few key combinations, use [`HotKeys`](#hot-keys-touch-pen-and-controllers), which needs no message loop.

| API | Purpose |
| --- | --- |
| `KeyboardHook.KeyboardHookEvents` | Observe all key presses and releases. |
| `KeyCombinationHandler`, `KeySequenceHandler`, `KeyOrCombinationHandler` | Detect keys that are pressed together, one after the other, or one of several combinations. |
| `KeyboardHookExtensions.Where(handler)` | Emit an event only when the handler detects its keys. |
| `MouseHook.MouseHookEvents` | Observe mouse moves, buttons, and the wheel. |
| `KeyboardInputGenerator` | Send keys: `KeyPresses`, `KeyCombinationPress`, `KeyDown`, `KeyUp`. |
| `MouseInputGenerator` | Send mouse input: `MouseClick`, `MouseDown`, `MouseUp`, `MoveMouse`, `MoveMouseWheel`, `MoveMouseHorizontalWheel`. |
| `KeyHelper` | Get the display name of a key in the language of the keyboard, and parse key names. |

Subscribe on a thread that runs a message loop, such as the UI thread of a WPF or Windows Forms application. The observer runs on that thread. Return quickly, because Windows waits for each hook before it delivers the input. All subscribers share one hook, which is removed after the last subscriber.

A console application runs the message loop itself:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using ReactiveUI.Primitives;

using CancellationTokenSource stop = new();
using IDisposable keyboard = KeyboardHook.KeyboardHookEvents.Subscribe(
    args =>
    {
        if (args.IsKeyDown && args.Key == VirtualKeyCode.F12)
        {
            // Hide the key from all other applications, and end the message loop.
            args.Handled = true;
            stop.Cancel();
        }
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press F12 to stop.");

// A WPF or Windows Forms application does not need this call.
MessageLoop.ProcessMessages(stop.Token);
```

React to key combinations and sequences:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

KeyCombinationHandler quickOpen = new(VirtualKeyCode.Control, VirtualKeyCode.Shift, VirtualKeyCode.KeyP);

IDisposable combination = KeyboardHook.KeyboardHookEvents.Where(quickOpen)
    .Subscribe(_ => Console.WriteLine("Ctrl+Shift+P"));

KeySequenceHandler copyLine = new(
    new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyK),
    new KeyCombinationHandler(VirtualKeyCode.Control, VirtualKeyCode.KeyC))
{
    Timeout = TimeSpan.FromSeconds(2),
};

IDisposable sequence = KeyboardHook.KeyboardHookEvents.Where(copyLine)
    .Subscribe(_ => Console.WriteLine("Ctrl+K, Ctrl+C"));
```

`Control`, `Shift`, and `Menu` (Alt) match the left and the right key. A `KeyCombinationHandler` has these options, which are all `false` unless noted:

- `IsPassThrough`: other applications also get the last key of the combination.
- `IgnoreInjected` (default `true`): ignore keys that a program generated, including those of `KeyboardInputGenerator`.
- `CanRepeat`: trigger again while the keys are held down.
- `TriggerOnKeyUp`: trigger when the first key of the combination is released.

A `KeySequenceHandler` starts again when the pause between two steps is longer than `Timeout`, which is one second by default. It goes on to the next step when the keys of a step are released. Modifier keys can stay down, so in the sample the user can hold or release Ctrl between Ctrl+K and Ctrl+C. It needs at least one step, otherwise it throws an `ArgumentException`.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

// WheelDelta is 120 for each click of the wheel, positive when it is turned away from the user.
IDisposable wheel = MouseHook.MouseHookEvents
    .Where(args => args.WindowsMessage == WindowsMessages.WM_MOUSEWHEEL)
    .Subscribe(
        args => Console.WriteLine($"{args.WheelDelta} at {args.Point.X}, {args.Point.Y}"),
        error => Console.Error.WriteLine(error.Message));

KeyboardInputGenerator.KeyCombinationPress(VirtualKeyCode.Control, VirtualKeyCode.KeyC);
```

- `IsInjectedByProcess` tells whether a program generated the event.
- The generators return the number of input events that Windows accepted. Windows ignores generated input for a window of an application with higher rights, and the number does not tell you that.
- A hook that Windows rejects ends the stream with a `Win32Exception`.

## Hot Keys, Touch, Pen, And Controllers

React to global hot keys, touch, pen, media keys, and game controllers, and know when the user is away.

Namespaces:

- `CP.ReactiveUI.Primitives.Windows.Desktop.Input` and `.Input.Enums`
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard` for hot keys, lock keys, and keyboard layouts
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers` for touch and pen
- `CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers` for game controllers

| API | Purpose |
| --- | --- |
| `HotKeys.Observe(hotKey)` | Observe a key combination in all applications. It needs no window and no message loop. |
| `HotKey.Parse(text)`, `ToString()`, `ToDisplayText()` | Read a hot key from your settings, store it, and show it with the key names of the user's keyboard. |
| `LockKeys.Observe()`, `KeyboardLayouts.ObserveActive()` | Observe Caps Lock, Num Lock, and Scroll Lock, or the active keyboard layout. |
| `NativeInput.ObserveUserActivity(idleAfter)`, `ObserveIdleTime(interval)` | Observe when the user leaves and comes back, or the time since the last input. |
| `control.ObservePointerInput()` | Observe touch and pen on a Windows Forms control, with pressure and tilt. |
| `control.ObserveAppCommands()` | Observe media keys, and the back and forward buttons of a mouse, in Windows Forms. |
| `GameControllers.Observe(index)`, `GetState(index)`, `TrySetVibration(...)` | Observe or read one of four controllers, and let it vibrate. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

HotKey show = HotKey.Parse("Ctrl+Alt+F5");

// The stream ends with a Win32Exception when another application has the keys.
using IDisposable hotKey = HotKeys.Observe(show).Subscribe(
    pressed => Console.WriteLine($"{pressed.ToDisplayText()} pressed"),
    error => Console.Error.WriteLine($"{show.ToDisplayText()} is not available: {error.Message}"));

using IDisposable activity = NativeInput.ObserveUserActivity(idleAfter: TimeSpan.FromMinutes(5)).Subscribe(
    state => Console.WriteLine(state == UserActivityState.Idle ? "The user is away" : "The user is active"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to release the keys.");
Console.ReadLine();
```

Touch, pen, and media keys belong to a control. Subscribe on its UI thread. Both streams complete when the control is disposed:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
using ReactiveUI.Primitives;

IDisposable pointers = myForm.ObservePointerInput().Subscribe(
    input => Console.WriteLine($"{input.Device} {input.PointerId}: {input.Action} at {input.Position}, pressure {input.Pressure}"),
    error => Console.Error.WriteLine(error.Message));

IDisposable commands = myForm.ObserveAppCommands().Subscribe(
    input => Console.WriteLine($"{input.Command} from {input.Source}"),
    error => Console.Error.WriteLine(error.Message));
```

The [input guide](input.md) describes a control in which the user chooses a hot key, a signature control, all commands, and game controllers.
