<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Hot keys, touch, pen and controllers

This guide describes global hot keys, the lock keys, keyboard layouts, the activity of the user, touch and pen input, media keys, and game controllers. The namespaces are `CP.ReactiveUI.Primitives.Windows.Desktop.Input`, `.Input.Keyboard`, `.Input.Pointers`, `.Input.Controllers`, `.Input.Enums`, and `.Input.Structs`. The `.Reactive` package has the same API below `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop`.

- [Global hot keys](#global-hot-keys)
- [Keyboard and mouse hooks](#keyboard-and-mouse-hooks)
- [Raw input and device changes](#raw-input-and-device-changes)
- [Send keyboard and mouse input](#send-keyboard-and-mouse-input)
- [Lock keys and keyboard layouts](#lock-keys-and-keyboard-layouts)
- [User activity](#user-activity)
- [Touch and pen in Windows Forms](#touch-and-pen-in-windows-forms)
- [Application commands](#application-commands)
- [Game controllers](#game-controllers)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

The samples need implicit usings, as described in the [Quick start](getting-started.md#quick-start). `using ReactiveUI.Primitives;` provides the `Subscribe` overloads that take delegates. With the `.Reactive` package, import `System` and `System.Reactive.Linq` instead.

The linked guide describes [keyboard and mouse hooks](input-recipes.md#keyboard-and-mouse-hooks), [raw input](input-recipes.md#devices-and-raw-input), and how to send input.

## Global hot keys

`HotKeys` tells when the user presses a key combination, also while another application is in the foreground. Use it when you need only a few combinations. Use the shared `KeyboardHook` when you need all keys.

| Member | Purpose |
| --- | --- |
| `HotKeys.Observe(hotKey)` | Observe a key combination. Holding the keys gives one value. |
| `HotKeys.Observe(hotKey, allowRepeat)` | The same. With `true`, the value repeats while the user holds the keys. |
| `HotKey` | A `Key` with its `Modifiers`. `IsValid` tells whether `HotKeys` accepts it. |
| `HotKey.Parse(text)`, `TryParse(text, out hotKey)` | Read a hot key from text, for example `Ctrl+Alt+F5`. |
| `ToString()` | Write the hot key as text for your settings. `Parse` reads it again. |
| `ToDisplayText()` | Write the hot key with the key names of the user's keyboard, for example `Strg+Alt+F5`. |
| `HotKeyModifiers` | `None`, `Alt`, `Control`, `Shift`, and `Windows`. You can combine them. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

HotKey show = HotKey.Parse("Ctrl+Alt+F5");

using IDisposable subscription = HotKeys.Observe(show).Subscribe(
    pressed => Console.WriteLine($"{pressed.ToDisplayText()} pressed"),
    error => Console.Error.WriteLine($"{show.ToDisplayText()} is not available: {error.Message}"));

Console.WriteLine("Press Enter to release the keys.");
Console.ReadLine();
```

Let the user choose the keys. `VirtualKeyCode` has the numbers of Windows, so you can create a hot key from a key event:

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;

public sealed class HotKeyBox : TextBox
{
    public HotKey HotKey { get; private set; }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        HotKeyModifiers modifiers = HotKeyModifiers.None;
        modifiers |= (keyData & Keys.Control) != 0 ? HotKeyModifiers.Control : HotKeyModifiers.None;
        modifiers |= (keyData & Keys.Alt) != 0 ? HotKeyModifiers.Alt : HotKeyModifiers.None;
        modifiers |= (keyData & Keys.Shift) != 0 ? HotKeyModifiers.Shift : HotKeyModifiers.None;

        HotKey pressed = new(modifiers, (VirtualKeyCode)(int)(keyData & Keys.KeyCode));
        if (modifiers == HotKeyModifiers.None || !pressed.IsValid)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        HotKey = pressed;
        Text = pressed.ToDisplayText();
        return true;
    }
}
```

In WPF, use `(VirtualKeyCode)KeyInterop.VirtualKeyFromKey(e.Key == Key.System ? e.SystemKey : e.Key)`. While the user holds Alt, `e.Key` is only `Key.System`.

- Windows gives each combination to one owner. When another application has it, the stream ends with a `Win32Exception` with error 1409. `Subscribe` returns before Windows answers, so pass an error handler. You can subscribe again later.
- All observers of the same hot key share one registration. Windows releases the keys after the last observer leaves.
- Do not observe the same keys with both values of `allowRepeat`. Windows rejects the second registration with error 1409.
- You need no window and no message loop.
- The other applications do not get the keys while your registration is active.
- Do not use F12, which Microsoft reserves for debuggers, or combinations with the Windows key, which it reserves for Windows. `HotKeys` does not reject them.
- A key without modifier keys works too, for example `new HotKey(HotKeyModifiers.None, VirtualKeyCode.MediaPlayPause)`. Modifier keys, Caps Lock, Num Lock, and Scroll Lock are not valid keys.
- The text for `Parse` has the modifiers `Ctrl`, `Alt`, `Shift`, and `Win`, and one key: a letter, a digit, a name of `VirtualKeyCode`, or the number of a virtual key with at least two digits. The order, and upper and lower case, do not matter.
- Do not store the result of `ToDisplayText()`, because it depends on the language of the keyboard.

## Keyboard and mouse hooks

`KeyboardHook.KeyboardHookEvents` and `MouseHook.MouseHookEvents` observe low-level keyboard and mouse events across applications. Their namespaces are `.Desktop.Input.Keyboard` and `.Desktop.Input.Mouse`. Subscriptions share each hook, and disposing the last subscription releases it.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using ReactiveUI.Primitives;

using IDisposable keyboard = KeyboardHook.KeyboardHookEvents.Subscribe(
    input => Console.WriteLine($"{input.Key}: {(input.IsKeyDown ? "down" : "up")}"),
    error => Console.Error.WriteLine(error.Message));
Console.ReadLine();
```

Keyboard events include modifier state, lock state, timestamps, and injection flags. Mouse events describe position, button and wheel activity. Setting `Handled` during the synchronous callback suppresses forwarding to later hook handlers. Keep callbacks short: hook delivery is time sensitive, and Windows can remove a slow hook. Move lengthy work or UI updates to an appropriate scheduler; a later scheduled callback cannot suppress the original event. Prefer `HotKeys` when you only need named shortcuts.

## Raw input and device changes

Raw input distinguishes physical devices and exposes HID reports. It does not suppress ordinary keyboard or mouse events.

| API | Purpose |
| --- | --- |
| `RawInputMonitor.ObserveRawInput(devices)` | Observe selected `RawInputDevices`, including `Keyboard`, `Mouse`, and `GamePad`. Equivalent device sets share a stream and registration. |
| `RawInputDeviceMonitor.GetDevicesSnapshot()` | Read a snapshot keyed by native device handle. |
| `RawInputDeviceMonitor.ObserveDeviceChanges(devices)` | Observe arrival and removal for selected device types. |
| `RawInputApi` | Read raw input, device lists, names and device information directly. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

using IDisposable gamepad = RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad).Subscribe(
    input => Console.WriteLine($"HID bytes: {input.HidData.Length}; foreground: {input.IsForeground}"),
    error => Console.Error.WriteLine(error.Message));
Console.ReadLine();
```

`RawInputEventArgs.RawInput` holds the native header and keyboard, mouse, or HID description. `HidData` contains consecutive HID reports; the report size and count describe their boundaries. Decode those bytes using the device's report format. Device handles identify the current attachment, so refresh information after removal and reconnection. Removal events can contain only the handle when Windows can no longer describe the device.

The monitor owns a background message window, so your application does not need its own message loop. Observers run on that shared window's thread; marshal UI updates and return quickly. Windows raw-input registrations are process wide, so coordinate these monitors with other raw-input libraries in the same application.

## Send keyboard and mouse input

`KeyboardInputGenerator` and `MouseInputGenerator` send input through `NativeInput.SendInput`. Input goes to Windows' current input target, so choose the foreground window before sending it.

| API | Purpose |
| --- | --- |
| `KeyboardInputGenerator.KeyPresses(keys)` | Press and release each key in order. |
| `KeyCombinationPress(keys)` | Press all keys and then release them, for a combination such as Ctrl+C. |
| `KeyDown(keys)`, `KeyUp(keys)` | Send separate transitions. Release every key your application holds down. |
| `MouseInputGenerator.MouseClick(buttons)`, `MouseDown(buttons)`, `MouseUp(buttons)` | Send mouse button transitions, optionally at a location and with a timestamp. |
| `MoveMouse(location)` | Move to a screen position. |
| `MoveMouseWheel(delta)`, `MoveMouseHorizontalWheel(delta)` | Send vertical or horizontal wheel movement. |
| `NativeInput.SendInput(inputs)` | Send custom keyboard, mouse or hardware input records. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;

// Call from an explicit user action after selecting the destination window.
uint sent = KeyboardInputGenerator.KeyCombinationPress(VirtualKeyCode.Control, VirtualKeyCode.KeyC);
Console.WriteLine($"Inserted {sent} of 4 input records.");
```

The return value is the number of records inserted, not confirmation that the destination application processed them. Windows can block input across integrity levels, so check the count. Physical modifier keys that the user holds also affect generated input.

## Lock keys and keyboard layouts

`LockKeys` tells whether Caps Lock, Num Lock, and Scroll Lock are on, for example for a hint next to a password box. `KeyboardLayouts` lists the layouts of the user, and follows the layout of the application that the user works with.

| Member | Purpose |
| --- | --- |
| `LockKeys.GetState()` | Read a `LockKeyState` with `CapsLock`, `NumLock`, and `ScrollLock`. |
| `LockKeys.Observe()`, `Observe(interval)` | Observe the current state and each change. |
| `KeyboardLayouts.GetInstalled()` | Get the layouts of the user. |
| `KeyboardLayouts.TryGetActive(out layout)` | Get the layout of the window in the foreground. It returns `false` when Windows reports none. |
| `KeyboardLayouts.ObserveActive()`, `ObserveActive(interval)` | Observe the current layout of the window in the foreground and each change. |
| `KeyboardLayout` | One layout, with its `LanguageId`, its `Culture`, and its `Handle`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs;
using ReactiveUI.Primitives;

foreach (KeyboardLayout layout in KeyboardLayouts.GetInstalled())
{
    Console.WriteLine(layout.Culture?.NativeName ?? $"Language 0x{layout.LanguageId:X4}");
}

using IDisposable lockKeys = LockKeys.Observe().Subscribe(
    keys => Console.WriteLine(keys.CapsLock ? "Caps Lock is on" : "Caps Lock is off"),
    error => Console.Error.WriteLine(error.Message));

using IDisposable language = KeyboardLayouts.ObserveActive().Subscribe(
    layout => Console.WriteLine($"Input language: {layout.Culture?.Name}"),
    error => Console.Error.WriteLine(error.Message));

Console.ReadLine();
```

- Both streams check four times a second. Pass an interval to change this. They never complete.
- They need no window and no message loop.
- `ObserveActive()` has no value while Windows reports no layout: when no window is in the foreground, and possibly while a console window is.
- `Culture` is `null` for a language that .NET does not know, and in an application with invariant globalization.
- `Handle` is a number that is valid only in the session of the user. Do not store it, and do not close it.

## User activity

`NativeInput.ObserveUserActivity` tells when the user leaves the computer and when the user is back. Use it to lock a view, to set a status to away, or to work while nobody needs the computer.

| Member | Purpose |
| --- | --- |
| `NativeInput.ObserveUserActivity(idleAfter)`, `ObserveUserActivity(idleAfter, interval)` | Observe the current `UserActivityState` and each change. |
| `UserActivityState` | `Active`, or `Idle` when the last input is at least `idleAfter` ago. |
| `NativeInput.LastInputTimeSpan`, `LastInputDateTime` | Read the elapsed time or estimated date of the last input once. |
| `NativeInput.ObserveIdleTime(interval)` | Observe the time since the last input, at once and then after every interval. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

using IDisposable activity = NativeInput.ObserveUserActivity(idleAfter: TimeSpan.FromMinutes(5)).Subscribe(
    state => Console.WriteLine(state == UserActivityState.Idle ? "The user is away" : "The user is active"),
    error => Console.Error.WriteLine(error.Message));

Console.ReadLine();
```

- `ObserveUserActivity` checks once a second. Pass an interval to change this.
- `idleAfter` must be positive and at most about 49.7 days.
- The value of `ObserveIdleTime` is `TimeSpan.MaxValue` when Windows does not report the last input.
- Keyboard, mouse, touch, and pen count as input, and so does input that a program sends.
- The value belongs to the session of your process. A locked session continues to count.
- To react to the display or to the presence that Windows reports, see [React to power, display, and presence](application-lifecycle.md#react-to-power-display-and-presence).

## Touch and pen in Windows Forms

`ObservePointerInput` reports each finger and pen on a control with its position, pressure, tilt, and buttons. Windows Forms has no events for this. WPF has its own ones, so use the `Stylus` and `Touch` events or `InkCanvas` there.

| Member | Purpose |
| --- | --- |
| `control.ObservePointerInput()` | Observe the pointers on a control. This extension method is in `PointerInputFormsExtensions`. |
| `PointerInput` | One value, see below. |
| `PointerAction` | `Down`, `Update`, `Up`, `Enter` (the pointer comes into range), `Leave` (it goes out of range), and `CaptureLost` (another window took the pointer). |
| `PointerDeviceKind` | `Touch`, `Pen`, `Touchpad`, `Mouse`, and `Unknown` when Windows does not report the device. |
| `PenButtons` | `None`, `Barrel` (the button on the side), `Inverted` (the pen is upside down), and `Eraser`. You can get several at the same time. |

| Property of `PointerInput` | Meaning |
| --- | --- |
| `PointerId` | The number of the finger or pen. It stays the same until the pointer goes out of range. |
| `Action`, `Device`, `Timestamp` | What the pointer did, the kind of device, and the local time. |
| `Position` | The position on the screen, in pixels. |
| `IsInContact` | Whether the pointer touches the screen. A pen can also hover. |
| `IsPrimary` | Whether Windows also translates this pointer to mouse input. |
| `IsConfident` | Whether the device is sure that the user wanted this input. It is `false` for a palm, for example. |
| `IsCanceled` | Whether the input ended in an abnormal way. Undo its effects. |
| `Pressure` | From 0 to 1. |
| `Rotation` | From 0 to 359 degrees, clockwise. |
| `TiltX`, `TiltY` | The tilt of a pen to the right and toward the user, from -90 to 90 degrees. |
| `ContactArea` | The area of the screen that a finger covers, in pixels. |
| `PenButtons` | The buttons of the pen. |

```csharp
using System.Drawing;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
using ReactiveUI.Primitives;

public sealed class SignatureBox : Control
{
    private readonly Dictionary<uint, Point> _strokes = [];
    private IDisposable? _input;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _input ??= this.ObservePointerInput().Subscribe(
            Draw,
            error => Console.Error.WriteLine(error.Message));
    }

    protected override void Dispose(bool disposing)
    {
        _input?.Dispose();
        base.Dispose(disposing);
    }

    private void Draw(PointerInput input)
    {
        if (!input.IsInContact || input.IsCanceled || input.Action is PointerAction.Leave or PointerAction.CaptureLost)
        {
            _strokes.Remove(input.PointerId);
            return;
        }

        Point position = PointToClient(new Point(input.Position.X, input.Position.Y));

        if (_strokes.TryGetValue(input.PointerId, out Point previous))
        {
            using Graphics graphics = CreateGraphics();
            using Pen pen = new(Color.Black, 1 + (float)(4 * (input.Pressure ?? 0.5)));
            graphics.DrawLine(pen, previous, position);
        }

        _strokes[input.PointerId] = position;
    }
}
```

- Subscribe on the UI thread. The stream completes when the control is disposed.
- Use `PointToClient` to get the position in the control.
- `Pressure`, `Rotation`, `TiltX`, `TiltY`, and `ContactArea` are `null` when the device does not report them.
- `Down` and `Up` are not always paired. End a stroke when `IsInContact` is `false`, and after `Leave`, `CaptureLost`, and `IsCanceled`. `IsInContact` can still be `true` for `CaptureLost`.
- When Windows no longer knows the pointer, `Device` is `Unknown`. The `Position` of `CaptureLost` can then be empty.
- Observe the control that you draw on. Each child control has a window of its own and gets the pointers over it.
- The control still gets mouse events for the first finger or the pen. Ignore them when you handle both.
- The input of a mouse arrives only when your application turned on pointer messages for the mouse.

## Application commands

`ObserveAppCommands` reports the media keys, the back and forward buttons of a mouse, and the keys of a remote control that a window gets. WPF maps them to `MediaCommands` and `NavigationCommands`.

| Member | Purpose |
| --- | --- |
| `control.ObserveAppCommands()` | Observe the commands that a control gets. This extension method is in `AppCommandFormsExtensions`. |
| `AppCommandInput` | One value, with its `Command` and its `Source`. |
| `AppCommand` | The command, see below. |
| `AppCommandSource` | `Keyboard`, `Mouse`, or `Unknown`. |

| Group | Values of `AppCommand` |
| --- | --- |
| Media | `MediaPlayPause`, `MediaPlay`, `MediaPause`, `MediaStop`, `MediaNextTrack`, `MediaPreviousTrack`, `MediaFastForward`, `MediaRewind`, `MediaRecord`, `MediaChannelUp`, `MediaChannelDown` |
| Sound | `VolumeUp`, `VolumeDown`, `VolumeMute`, `BassUp`, `BassDown`, `BassBoost`, `TrebleUp`, `TrebleDown` |
| Microphone and speech | `MicrophoneVolumeUp`, `MicrophoneVolumeDown`, `MicrophoneVolumeMute`, `MicrophoneOnOffToggle`, `DictateOrCommandControlToggle`, `CorrectionList` |
| Browser | `BrowserBackward`, `BrowserForward`, `BrowserRefresh`, `BrowserStop`, `BrowserSearch`, `BrowserFavorites`, `BrowserHome` |
| Applications | `LaunchMail`, `LaunchMediaSelect`, `LaunchApp1`, `LaunchApp2` |
| Documents | `New`, `Open`, `Close`, `Save`, `Print`, `Undo`, `Redo`, `Cut`, `Copy`, `Paste`, `Find`, `SpellCheck`, `Help` |
| Mail | `SendMail`, `ReplyToMail`, `ForwardMail` |
| No command | `None` |

```csharp
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
using ReactiveUI.Primitives;

public sealed class PlayerForm : Form
{
    private readonly IDisposable _commands;

    public PlayerForm() => _commands = this.ObserveAppCommands().Subscribe(
        input => Text = input.Command switch
        {
            AppCommand.MediaPlayPause => "Play or pause",
            AppCommand.MediaNextTrack => "Next track",
            AppCommand.BrowserBackward when input.Source == AppCommandSource.Mouse => "Back",
            _ => input.Command.ToString(),
        },
        error => Text = error.Message);

    protected override void Dispose(bool disposing)
    {
        _commands.Dispose();
        base.Dispose(disposing);
    }
}
```

- Subscribe on the UI thread. The stream completes when the control is disposed.
- Observe the form. Windows passes a command that a control does not handle to its parent.
- A window gets the commands of keys only while it has the focus. To get a media key while another application has the focus, use [`HotKeys`](#global-hot-keys) with `VirtualKeyCode.MediaPlayPause`.
- The stream only observes. Windows still does its own action, so a volume key changes the volume.
- A command that is newer than the library arrives as a number without a name.

## Game controllers

`GameControllers` reads up to four controllers with XInput, such as the Xbox controllers, and sets the speed of their motors. The sticks and triggers use the dead zones that Microsoft recommends.

| Member | Purpose |
| --- | --- |
| `GameControllers.GetState(index)` | Read the state of a controller once. |
| `GameControllers.Observe(index)`, `Observe(index, interval)` | Observe the current state and each change. |
| `GameControllers.TrySetVibration(index, lowFrequency, highFrequency)` | Set the speed of the left, slow motor and of the right, fast motor, from 0 to 1. |
| `GameControllers.TryGetBattery(index, out battery)` | Read the battery. |
| `GameControllers.MaximumCount` | The number of controllers, 4. The `index` is from 0 to 3. |
| `GameControllerState` | `IsConnected`, `Buttons`, `LeftTrigger` and `RightTrigger` from 0 to 1, `LeftStick`, and `RightStick`. |
| `GameControllerStick` | The position of a stick: `X` from -1 (left) to 1 (right), and `Y` from -1 (down) to 1 (up). |
| `GameControllerButtons` | The pressed buttons: `A`, `B`, `X`, `Y`, `Start`, `Back`, `DPadUp`, `DPadDown`, `DPadLeft`, `DPadRight`, `LeftShoulder`, `RightShoulder`, `LeftStick`, and `RightStick`, or `None`. You can get several at the same time. |
| `GameControllerBattery` | The `Type` (`GameControllerBatteryType`) and the `Level` (`GameControllerBatteryLevel`) of a battery. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
using ReactiveUI.Primitives;

using IDisposable controller = GameControllers.Observe(index: 0).Subscribe(
    state => Console.WriteLine(state.IsConnected
        ? $"{state.Buttons}, left stick {state.LeftStick.X:F2}/{state.LeftStick.Y:F2}"
        : "Connect a controller"),
    error => Console.Error.WriteLine(error.Message));

if (GameControllers.TryGetBattery(index: 0, out GameControllerBattery battery)
    && battery.Type is GameControllerBatteryType.Alkaline or GameControllerBatteryType.NickelMetalHydride)
{
    Console.WriteLine($"Battery: {battery.Level}");
}

if (GameControllers.TrySetVibration(index: 0, lowFrequency: 0.5, highFrequency: 0.2))
{
    await Task.Delay(TimeSpan.FromMilliseconds(200));
    GameControllers.TrySetVibration(index: 0, lowFrequency: 0, highFrequency: 0);
}

Console.ReadLine();
```

- Since Windows 10, a controller works only while a window of your application has the focus. Without the focus it is connected, and no button is pressed.
- The stream reads a connected controller about 60 times a second, and looks for a missing one every two seconds. It never completes.
- A controller that is not connected has a state with `IsConnected` set to `false` and all other values at zero. `TrySetVibration` and `TryGetBattery` return `false`.
- The motors keep their speed until the next call. Set both to 0 to stop them.
- The type of a battery is `Disconnected`, `Wired` (no battery), `Alkaline`, `NickelMetalHydride`, or `Unknown`. The level is `Empty`, `Low`, `Medium`, or `Full`, and has a meaning only for a battery with a known type.
- For other controllers use `RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad)`, which reports the bytes of the device. See [raw input](input-recipes.md#devices-and-raw-input).

## Threads

No stream moves its values to your UI thread. See how to [continue on the UI thread](observables.md#threads).

| Source | Thread of the observer |
| --- | --- |
| `HotKeys` | The background thread of the shared message window, also for the error when Windows refuses the keys. Return quickly, because a slow observer delays all streams that use this window. When Windows cannot send the request to that thread, the error arrives on a thread pool thread. |
| `ObservePointerInput()`, `ObserveAppCommands()` | The UI thread of the control. |
| `LockKeys`, `KeyboardLayouts`, `ObserveUserActivity(...)`, `ObserveIdleTime(...)`, `GameControllers` | A thread pool thread. |

## Errors

| Member | Exceptions |
| --- | --- |
| `HotKeys.Observe` | `ArgumentException` when the hot key is not valid. The stream ends with a `Win32Exception` when Windows refuses the keys. |
| `HotKey.Parse` | `FormatException` for a text that is not a hot key, and `ArgumentNullException` for `null`. |
| `ObservePointerInput()`, `ObserveAppCommands()` | `ArgumentNullException` for `null`, and `ObjectDisposedException` for a control that is disposed already. |
| `ObserveUserActivity` | `ArgumentOutOfRangeException` for an `idleAfter` that is not allowed. |
| `GameControllers` | `ArgumentOutOfRangeException` for an index that is not from 0 to 3, and for a motor speed that is not from 0 to 1. |
| All methods with an interval | `ArgumentOutOfRangeException` for an interval that is shorter than one millisecond or too long for a timer. |

Catch exceptions in your own observer. This happens otherwise:

| Stream | When your observer throws |
| --- | --- |
| `HotKeys`, `ObservePointerInput()`, `ObserveAppCommands()` | Only your subscription ends. The exception is logged with event id 2300 and passed to your error handler. |
| `LockKeys`, `KeyboardLayouts`, `ObserveUserActivity(...)`, `ObserveIdleTime(...)`, `GameControllers` | The exception is unhandled and ends the process. |

## Log events

Event id 2300 (error) means that an observer of `HotKeys`, `ObservePointerInput()`, or `ObserveAppCommands()` threw an exception, or did not handle an error of its stream. The linked guide describes how to assign a [logger factory](observables.md#logging).

## Limits

- All features of this guide need the session of a user. A service has no keyboard and no user, so they are of no use there. A service can observe the sessions with [`WindowsSessionListener`](messages-and-clipboard.md#messaging-and-session-state).
- Touch and pen messages need Windows 8. On older versions, `ObservePointerInput()` has no values.
- `GameControllers` needs XInput 1.4, which is a part of Windows since Windows 8. Without it, no controller is connected.
