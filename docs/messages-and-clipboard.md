<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Window messages and the clipboard

[Feature guide](README.md) · [Sample setup](getting-started.md#quick-start) · [API reference](api-reference-generated.md)

- [Messaging And Session State](#messaging-and-session-state)
- [Clipboard](#clipboard)

## Messaging And Session State

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Messaging`

Receive window messages without a window of your own, listen to the messages of a WPF or Windows Forms window, and observe session changes such as lock and unlock.

| API | Purpose |
| --- | --- |
| `SharedMessageWindow.WindowMessageEvents` | Observe all messages of a hidden top-level window. The window is created for the first subscriber and destroyed after the last one. |
| `SharedMessageWindow.ObserveWindowMessages(onSetup, onTeardown)` | The same stream, with two callbacks that receive the window handle. `onSetup` runs when the window is ready, `onTeardown` when the window is destroyed or you unsubscribe. Use them to register and unregister native notifications. An exception in a callback ends the stream with `OnError`. |
| `SharedMessageWindow.Handle`, `ObserveHandleChanges()` | The current window handle, or 0 when there is no window. The stream emits the current handle first. It does not create the window. |
| `Window.ObserveWindowMessages()`, `HwndSource.ObserveWindowMessages()`, `Control.ObserveWindowMessages()` | Observe the messages of a WPF window or a Windows Forms control as `WindowMessageInfo` values. The stream completes when the window or control is gone. |
| `WinProcHandler.Instance`, `WinProcHandlerHook` | Add an `HwndSourceHook` to a hidden WPF message window. `Subscribe(hook)` returns an `IDisposable` that removes it. |
| `WinProcListener` | Add an `HwndSourceHook` to a Windows Forms control. Dispose the listener to remove it. |
| `WindowsSessionListener` | Observe lock and unlock, logon and logoff, and other changes of your session. Pass `SessionListenerScope.AllSessions` for the sessions of all users. |
| `WindowsMessage.RegisterWindowsMessage(name)`, `GetWindowsMessage(id)` | Register a message name and get its id, or get the name of an id. `GetWindowsMessage` returns the number as text for a system message without a name, and `null` for a registered id (`0xC000` and higher) that does not exist. |
| `MessageLoop.ProcessMessages(cancellationToken)` | Run a message loop on the calling thread until you cancel the token, on any thread or in a callback. Other overloads run until the thread gets `WM_QUIT` or your handler returns `false`. A console application needs a loop for [hooks](input-recipes.md#keyboard-and-mouse-hooks). |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;
using ReactiveUI.Primitives;

IDisposable messages = SharedMessageWindow.WindowMessageEvents
    .Where(message => message.Msg == WindowsMessages.WM_SETTINGCHANGE)
    .Subscribe(
        message => Console.WriteLine(message.Msg),
        error => Console.Error.WriteLine(error.Message));

IDisposable handleChanges = SharedMessageWindow.ObserveHandleChanges()
    .Subscribe(hwnd => Console.WriteLine($"Message window: {hwnd}"));
```

`WindowMessage` contains `Hwnd`, `Msg`, `WParam`, and `LParam`. Set `Handled` to `true` and `Result` to a value while your observer runs, to answer the message in place of the default window procedure.

`WindowsSessionListener` delivers events as soon as a stream has a subscriber:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using ReactiveUI.Primitives;

using WindowsSessionListener listener = new();

using IDisposable lockChanges = listener.ObserveSessionLockChanges().Subscribe(
    session => Console.WriteLine($"{session.EventType} for session {session.SessionId}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to exit.");
Console.ReadLine();
```

- `ObserveSessionChanges()` emits all session changes, `ObserveSessionLogonChanges()` only logon and logoff.
- `Pause()` drops events until `Resume()`. `Stop()` drops events until `Start()`. The subscribers stay connected. `Start()` also keeps the session registered while there is no subscriber.
- `Dispose()` completes the streams. After that, `Start()` and the `ObserveSession...` methods throw an `ObjectDisposedException`.
- When Windows rejects the registration, subscribers get an `InvalidOperationException` whose `InnerException` is the `Win32Exception`.
- To read who uses the computer and the state of each session, use [`SessionMonitoring`](system-recipes.md#services-event-logs-sessions-credentials-and-printers).

## Clipboard

Namespace: `CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard`

Read and write the clipboard, observe its changes, and supply content only when another application asks for it.

| API | Purpose |
| --- | --- |
| `ClipboardNative.HasFormat(...)`, `HasOwner`, `SequenceNumber` | Read the state of the clipboard without opening it. |
| `ClipboardNative.Access(...)`, `AccessAsync(...)` | Open the clipboard and return an `IClipboardAccessToken`. Other applications cannot use the clipboard until you dispose the token. |
| `ClipboardNative.ClipboardUpdateEvents` | Observe changes of the clipboard. The first subscriber gets the current formats at once. |
| `ClipboardNative.ClipboardRenderFormatRequests` | Observe the requests for content that you announced with `SetDelayedRenderedContent`. |
| `ClipboardObservation.ObserveText()`, `Observe(...)` | Observe the text, or a value that you read, after each change. |
| `ClipboardObservation.Read(...)`, `Write(...)` | Create a [deferred operation](observables.md#fluent-operations-and-observable-results) that opens the clipboard, reads or writes, and closes it. |
| `ClipboardStringExtensions` | `GetAsUnicodeString`, `SetAsUnicodeString`. |
| `ClipboardByteExtensions`, `ClipboardStreamExtensions` | `GetAsBytes`, `SetAsBytes`, `GetAsStream`, `TryGetAsStream`, `SetAsStream`. |
| `ClipboardFileExtensions` | `GetFileNames`, `SetFileNames` for file drop lists. |
| `ClipboardFormatExtensions` | Register and map formats, and list the available formats. |
| `ClipboardCloudExtensions` | Exclude content from the clipboard history, the cloud clipboard, or clipboard monitors. |
| `ClipboardMiscExtensions` | `ClearContents`, `SetDelayedRenderedContent`. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    clipboard.ThrowWhenNoAccess();

    clipboard.ClearContents();
    clipboard.SetAsUnicodeString("Hello from CP.ReactiveUI.Primitives.Windows");
}

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    if (ClipboardNative.HasFormat((uint)StandardClipboardFormats.UnicodeText))
    {
        Console.WriteLine(clipboard.GetAsUnicodeString());
    }

    // The formats are read while you enumerate them, so do it before the token is disposed.
    Console.WriteLine(string.Join(", ", clipboard.AvailableFormats()));
}
```

`Access()` does not throw when the clipboard is in use. It waits up to 200 ms for another thread of your process and tries five more times, 100 ms apart, when another application has the clipboard open. After that it returns a token whose `CanAccess` is `false`, and each read or write throws a `ClipboardAccessDeniedException`. Overloads change the number of retries and the times. `AccessAsync` adds cancellation: it throws an `OperationCanceledException`. It waits on the calling thread, so don't call it from a thread that must stay responsive.

Dispose the token on the thread that opened it. Don't `await` other work while the token is open.

Call `ClearContents()` before you write, unless you add formats to your own content. Reading a format that is not on the clipboard throws a `Win32Exception`; check `HasFormat` first or use `TryGetAsStream`. The `Win32Exception` is also thrown when Windows rejects a write.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(2));
using IClipboardAccessToken clipboard = await ClipboardNative.AccessAsync(cancellation.Token);

uint customFormat = ClipboardFormatExtensions.RegisterFormat("com.example.payload");
clipboard.ClearContents();
clipboard.SetAsBytes([1, 2, 3], customFormat);
byte[] payload = clipboard.GetAsBytes(customFormat);
```

Observe the clipboard:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using ReactiveUI.Primitives;

IDisposable updates = ClipboardNative.ClipboardUpdateEvents.Subscribe(
    update => Console.WriteLine($"Clipboard #{update.Id}: {string.Join(", ", update.Formats)}"),
    error => Console.Error.WriteLine(error.Message));

// Reports the text after the next change, or null when the clipboard has no text then.
IDisposable text = ClipboardObservation.ObserveText().Subscribe(
    value => Console.WriteLine(value ?? "(no text)"),
    error => Console.Error.WriteLine(error.Message));
```

`ObserveText()` and `Observe(...)` use `ClipboardUpdateEvents`. While another subscription is active in the process, a new one does not get the current content and waits for the next change. Read the current text yourself when you need it:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

string current = ClipboardObservation.Read(static clipboard =>
    ClipboardNative.HasFormat((uint)StandardClipboardFormats.UnicodeText) ? clipboard.GetAsUnicodeString() : null)
    .Capture();
```

The events arrive on the thread of the shared message window. An update is skipped and logged when another application keeps the clipboard open. `ObserveText()` and `Observe(...)` end with `OnError` when they cannot read the clipboard.

Announce a format and create its content only when an application pastes it:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using ReactiveUI.Primitives;

IDisposable rendering = ClipboardNative.ClipboardRenderFormatRequests.Subscribe(
    request =>
    {
        if (request.IsDestroyClipboard)
        {
            // The clipboard was emptied, so your content is not needed any more.
            return;
        }

        if (request.RenderAllFormats)
        {
            // The window that owns your content is closing. This token holds the clipboard open, so dispose it.
            using (request.AccessToken)
            {
                request.AccessToken.SetAsUnicodeString("Rendered on demand");
            }
        }
        else if (request.RequestedFormatId == (uint)StandardClipboardFormats.UnicodeText)
        {
            request.AccessToken.SetAsUnicodeString("Rendered on demand");
        }
    },
    error => Console.Error.WriteLine(error.Message));

using (IClipboardAccessToken clipboard = ClipboardNative.Access())
{
    clipboard.ClearContents();
    clipboard.SetDelayedRenderedContent(StandardClipboardFormats.UnicodeText);
}
```

Write the content inside the observer, because the other application waits for it. Keep the subscription for as long as you own the clipboard.

Keep a password out of the clipboard history and the cloud clipboard:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;

using IClipboardAccessToken clipboard = ClipboardNative.Access();
clipboard.ClearContents();
clipboard.SetAsUnicodeString("secret");
clipboard.SetCloudClipboardOptions(
    canIncludeInHistory: false,
    canUploadToCloud: false,
    excludeFromMonitoring: true);
```

The exclusion from clipboard monitors is removed only by `ClearContents()`, not by a later call with `false`.
