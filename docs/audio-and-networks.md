<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Audio, internet access and Wi-Fi

The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.Media` lists the audio devices, changes the volume, and shows which applications play or record sound. The namespace `CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring` tells whether the computer reaches the internet, and reads and controls the Wi-Fi adapters. The `.Reactive` package has the same API in `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media` and `CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring`.

- [Audio devices](#audio-devices)
- [Volume and mute](#volume-and-mute)
- [Sound level](#sound-level)
- [Sound of single applications](#sound-of-single-applications)
- [Internet access](#internet-access)
- [Connected networks](#connected-networks)
- [Wi-Fi adapters and networks](#wi-fi-adapters-and-networks)
- [Connect to a Wi-Fi network](#connect-to-a-wi-fi-network)
- [Threads](#threads)
- [Errors](#errors)
- [Log events](#log-events)
- [Limits](#limits)

All features of this guide work on every thread. They need no window and no message loop, and the audio and network features need no special rights. Wi-Fi can need the [permission to use the location](#location-permission).

Install `CP.ReactiveUI.Primitives.Windows` for the examples below. If your application uses System.Reactive, install `CP.ReactiveUI.Primitives.Windows.Reactive` and change the Windows namespaces to their `.Reactive.Desktop` equivalents. Replace `using ReactiveUI.Primitives;` with `using System;` and `using System.Reactive.Linq;`. See the [Quick start](getting-started.md#quick-start) for project settings. The examples assume implicit usings; keep subscriptions alive for as long as your feature is active, then dispose them when the view or application closes.

## Audio devices

`AudioDevices` lists the playback and recording devices and reports their changes. `AudioTarget` selects one device, which you can then observe and control. Use them for a list in the settings of your application, and to notice that a headset was unplugged.

| API | Purpose |
| --- | --- |
| `AudioDevices.GetDevices()` | Read the active playback and recording devices. |
| `AudioDevices.GetDevices(kind)`, `GetDevices(kind, states)` | Read the devices of one direction, active ones only or in the states that you select. |
| `AudioDevices.Find(deviceId)` | Read one device, in any state. The result is `null` when Windows does not know the id. |
| `AudioDevices.ObserveDevices()`, `ObserveDevices(kind)` | Observe the list of active devices. |
| `AudioDevices.ObserveChanges()` | Observe each single change. |
| `AudioTarget.DefaultOutput`, `DefaultInput` | Select the default playback or recording device. |
| `AudioTarget.ForDefault(kind, role)` | Select the default device of a role, for example for calls. |
| `AudioTarget.ForDevice(deviceId)` | Select one fixed device. |
| `GetDevice()`, `ObserveDevice()` of an `AudioTarget` | Read or observe the selected device. The value is `null` when there is none. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

foreach (AudioDevice device in AudioDevices.GetDevices(AudioDeviceKind.Output))
{
    Console.WriteLine($"{device.Name} ({device.FormFactor})");
}

using IDisposable microphones = AudioDevices.ObserveDevices(AudioDeviceKind.Input).Subscribe(
    devices => Console.WriteLine($"{devices.Count} microphones"),
    error => Console.Error.WriteLine(error.Message));

using IDisposable speaker = AudioTarget.DefaultOutput.ObserveDevice().Subscribe(
    device => Console.WriteLine(device is null ? "No sound device" : $"Sound goes to {device.Name}"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

### Select a device

- `AudioTarget.DefaultOutput` and `DefaultInput` follow the default device. When the user selects another default device, the streams continue with that one.
- Windows has a default device for each `AudioRole`: `Console` for games, system sounds, and voice commands, `Multimedia` for music and films, and `Communications` for calls. `DefaultOutput` and `DefaultInput` use `Console`. An application for calls uses `AudioTarget.ForDefault(AudioDeviceKind.Output, AudioRole.Communications)`.
- `AudioTarget.ForDevice(device.Id)` stays with one device, also when the user unplugs it and plugs it in again. `AudioDevice.Id` stays the same after that and after a restart of the computer, so you can store it in your settings.
- All subscribers of one `AudioTarget` object share one registration with Windows. So keep the object, and do not call `ForDefault` or `ForDevice` for each subscription.

### What a device tells you

- `Name` is the name that Windows shows, for example "Speakers (XYZ Audio Adapter)". `Description` is the short name ("Speakers"), and `AdapterName` is the name of the audio adapter.
- `Kind` is an `AudioDeviceKind`: `Output` for playback or `Input` for recording.
- `State` is one of the `AudioDeviceStates`: `Active`, `Disabled` (by the user), `NotPresent` (the adapter is removed or disabled), or `Unplugged` (nothing is in the jack).
- `FormFactor` is an `AudioFormFactor`, the physical form of the device: `Speakers`, `Headphones`, `Headset`, `Handset`, `Microphone`, `LineLevel`, `Spdif`, `DigitalPassthrough`, `DigitalDisplay` (HDMI or DisplayPort), `RemoteNetworkDevice` (for example Remote Desktop audio), or `Unknown`.
- `GetDevices(kind, states)` also returns the devices that are not active. Combine the states, or pass `AudioDeviceStates.All`.

### Observe single changes

`ObserveDevices` and `ObserveDevice` start with the current value. `ObserveChanges()` has no first value and reports what happened:

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

using IDisposable changes = AudioDevices.ObserveChanges().Subscribe(
    change =>
    {
        // DeviceId is null when no default device is left.
        string name = change.DeviceId is { } id ? AudioDevices.Find(id)?.Name ?? id : "none";
        string text = change.Kind switch
        {
            AudioDeviceChangeKind.StateChanged => $"{name} is {change.State}",
            AudioDeviceChangeKind.DefaultChanged => $"Default {change.DefaultKind} for {change.DefaultRole}: {name}",
            _ => $"{change.Kind}: {name}",
        };
        Console.WriteLine(text);
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `AudioDeviceChangeKind` is `Added`, `Removed`, `StateChanged`, `DefaultChanged`, or `Renamed`.
- A headset that Windows already knows is a `StateChanged` when the user plugs it in, not an `Added`.
- An `AudioDeviceChange` has a `State` only for `StateChanged`, and a `DefaultKind` and a `DefaultRole` only for `DefaultChanged`. They are `null` for the other kinds.
- Each `DefaultChanged` names one role. A device that becomes the default for several roles causes several changes.

## Volume and mute

An `AudioTarget` reads, observes, and changes the volume of a device. It is the volume that the user sees in Windows, so a change is audible in all applications. To change only the sound of your own application, change its [session](#sound-of-single-applications).

| Member of `AudioTarget` | Purpose |
| --- | --- |
| `GetVolume()`, `ObserveVolume()` | Read or observe the volume and the mute state as an `AudioVolume`. |
| `TrySetVolume(level)` | Move the volume slider to a level from 0 to 1. |
| `TryStepUp()`, `TryStepDown()` | Change the volume by one step, like the volume keys of a keyboard. |
| `TrySetMuted(isMuted)` | Mute the device or make it audible again. The level stays the same. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

AudioTarget speaker = AudioTarget.DefaultOutput;

using IDisposable volume = speaker.ObserveVolume().Subscribe(
    value => Console.WriteLine(value is { } current ? $"{current.Percent} %{(current.IsMuted ? ", muted" : "")}" : "No sound device"),
    error => Console.Error.WriteLine(error.Message));

speaker.TrySetVolume(0.4f);
speaker.TryStepUp();
speaker.TrySetMuted(true);

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `AudioVolume.Level` is from 0 to 1 and has the same scale as the slider of Windows. `Percent` is the rounded number that Windows shows. `DeviceId` is the device that has this volume.
- A device is usable while its state is `Active`. While there is no usable device, the value is `null` and the commands return `false`. `GetDevice()` still describes a device that is unplugged or disabled.
- `ObserveVolume()` starts with the current volume. It reports every change: by the user, by another application, by your own commands, and by a new default device. Equal values in a row are reported once.
- The stream continues when a device is usable again. After a restart of the Windows audio service, subscribe again.

## Sound level

`AudioTarget.ObservePeak(interval)` measures how loud a device is at the moment. Use it for a level bar, or to let the user check the microphone before a call.

| Member of `AudioTarget` | Purpose |
| --- | --- |
| `ObservePeak(interval)` | Observe the level from 0 to 1. The value is `null` while there is no usable device. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

using IDisposable meter = AudioTarget.DefaultOutput.ObservePeak(TimeSpan.FromMilliseconds(50)).Subscribe(
    level => Console.Write($"\r{new string('#', (int)((level ?? 0) * 50)),-50}"),
    error => Console.Error.WriteLine(error.Message));

Console.ReadLine();
```

- The value is the loudest sample of the last few milliseconds. A peak between two readings is not reported.
- Windows measures before it applies the volume of the device, so the level does not depend on the slider.
- A microphone usually reports 0 until an application records from it. The library does not record.
- Each subscription measures on its own. A target of a default device follows that device.

## Sound of single applications

`GetSessions()` lists the applications that use a device, like the volume mixer of Windows. Use it to mute one application, or to notice that an application uses the microphone.

| Member of `AudioTarget` | Purpose |
| --- | --- |
| `GetSessions()` | Read the sessions of the device. The list is empty while there is no usable device. |
| `ObserveSessions(interval)` | Observe the sessions. |
| `TrySetSessionVolume(sessionId, level)` | Change the volume of one session, from 0 to 1. |
| `TrySetSessionMuted(sessionId, isMuted)` | Mute one session or make it audible again. |

```csharp
using System.Diagnostics;
using CP.ReactiveUI.Primitives.Windows.Desktop.Media;
using ReactiveUI.Primitives;

// Mute every browser window.
int[] browsers = Process.GetProcessesByName("msedge").Select(process =>
{
    using (process)
    {
        return process.Id;
    }
}).ToArray();
foreach (AudioSession session in AudioTarget.DefaultOutput.GetSessions())
{
    if (browsers.Contains(session.ProcessId))
    {
        AudioTarget.DefaultOutput.TrySetSessionMuted(session.Id, true);
    }
}

// Tell the user when an application uses the microphone.
using IDisposable recording = AudioTarget.DefaultInput.ObserveSessions(TimeSpan.FromSeconds(2)).Subscribe(
    sessions => Console.WriteLine(sessions.Any(session => session.State == AudioSessionState.Active) ? "The microphone is in use" : "The microphone is free"),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- An application can have more than one session. `ProcessId` is the process that created the session, and `DeviceId` is its device.
- `State` is an `AudioSessionState`: `Active` while the session plays or records, `Inactive` when it has no running stream, and `Expired` when it has no streams left. Inactive sessions stay in the list until the application ends them.
- Most applications have no `DisplayName`. Show the name of the process then. The system sounds have no useful name either: `IsSystemSounds` tells which session they are, and their `ProcessId` is 0.
- `Level` is relative to the volume of the device. `IsMuted` tells whether the session is muted.
- `Id` is unique while the session exists. `TrySetSessionVolume` and `TrySetSessionMuted` return `false` when there is no usable device, or when the device does not have the session any more.
- `ObserveSessions` starts with the current sessions, reads them again after each interval, and reports only a different list. One or two seconds are enough. Each subscription reads on its own.
- Expect only the applications of your own Windows session. A service does not see those of the signed-in user.

## Internet access

`NetworkMonitoring.ObserveConnectivity()` tells whether the computer reaches the internet and what the connection costs. Use it to save changes locally while the computer is offline, and to delay large downloads on a metered connection.

| API | Purpose |
| --- | --- |
| `NetworkMonitoring.CaptureConnectivity()` | Read the current `NetworkConnectivity` once. |
| `NetworkMonitoring.ObserveConnectivity()` | Observe it. The stream starts with the current value. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using IDisposable connectivity = NetworkMonitoring.ObserveConnectivity().Subscribe(
    network =>
    {
        string text = network switch
        {
            { HasInternet: false } => "Offline: changes are saved locally",
            { IsMetered: true } => "Metered connection: large downloads wait",
            _ => "Online",
        };
        Console.WriteLine(text);
    },
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

| Property of `NetworkConnectivity` | Meaning |
| --- | --- |
| `Ipv4`, `Ipv6`, `Reach` | How far the computer reaches through IPv4 and IPv6, and the better one of both. |
| `IsConnected` | The computer is connected to a network. |
| `HasInternet` | The computer reaches the internet. |
| `Cost` | A `NetworkCostLevel`: `Unrestricted`, `Fixed` (a fixed amount of data), `Variable` (the cost depends on the amount of data), or `Unknown` (Windows does not know the cost, or there is no connection). |
| `IsApproachingDataLimit`, `IsOverDataLimit`, `IsRoaming` | The data plan is almost used up, is used up, or the connection uses the network of another provider. |
| `IsMetered` | Large downloads should wait, because the connection is not `Unrestricted`, is near or over its limit, or is roaming. The value is `null` when the cost is `Unknown`. |

- `NetworkReach` has an order: `None`, `NoTraffic` (connected, but Windows has not seen traffic yet), `Subnet`, `LocalNetwork`, and `Internet`. A higher value includes the lower ones.
- `HasInternet` is the result of the test that Windows makes. A proxy or a firewall can make it wrong. So use it to choose a message, still send the request, and handle its failure.
- `NetworkMonitoring.ObserveAvailabilityChanges()` only tells whether any network is connected. It is also `true` for a network without internet access. Use it to restart local connections, and use `ObserveConnectivity()` before a transfer over the internet. See [Network changes](windows-system-monitoring.md#network-changes).
- The cost needs Windows 8 or Windows Server 2012. On an earlier version, `Cost` is `Unknown` and `IsMetered` is `null`.

## Connected networks

`NetworkMonitoring.ObserveNetworks()` lists the networks that the computer is connected to, with the names that Windows shows in its settings. Use it to select settings for the office or for the home of the user.

| API | Purpose |
| --- | --- |
| `NetworkMonitoring.CaptureNetworks()` | Read the connected networks once. The list is empty when there are none. |
| `NetworkMonitoring.ObserveNetworks()` | Observe them. The stream starts with the current list. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

using IDisposable networks = NetworkMonitoring.ObserveNetworks().Subscribe(
    list => Console.WriteLine(string.Join(", ", list.Select(network => $"{network.Name} ({network.Category})"))),
    error => Console.Error.WriteLine(error.Message));

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- A `NetworkProfile` has the `Id` that Windows assigned to the network, the `Name`, the `Description`, the `Category`, and the reach through `Ipv4` and `Ipv6`.
- `NetworkCategory` tells how much Windows trusts the network: `Public`, `Private` (a home or work network), or `Domain` (a network with a domain controller of the domain of this computer). The firewall uses this setting.
- More than one network is normal with a VPN or a virtual switch.
- The list leaves out a network that Windows cannot describe, for example because it was removed while the library reads the list. This is not an error. The library writes a [log entry](#log-events).
- The stream reports a new list when a network is connected or disconnected, gets another name or category, or reaches further or less far.

## Wi-Fi adapters and networks

`WirelessMonitoring` shows the Wi-Fi adapters with their network and signal, and lists the networks in range. Use it for example in an application for a kiosk or for field service.

| API | Purpose |
| --- | --- |
| `WirelessMonitoring.Capture()`, `Observe(interval)` | Read the adapters and their connections, once or periodically. |
| `WirelessMonitoring.Scan(interfaceId)` | Start a scan for networks. |
| `WirelessMonitoring.GetNetworks(interfaceId)` | Read the networks that the last scan found. |
| `WirelessMonitoring.ObserveChanges()` | Observe the end of scans, connections, adapters, and saved profiles. |

```csharp
using System.ComponentModel;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

WirelessInterface? adapter = WirelessMonitoring.Capture().FirstOrDefault();
if (adapter is null)
{
    Console.WriteLine("This computer has no Wi-Fi adapter.");
    return;
}

using IDisposable scans = WirelessMonitoring.ObserveChanges()
    .Where(change => change.Kind == WirelessChangeKind.ScanCompleted && change.InterfaceId == adapter.Id)
    .Subscribe(
        change =>
        {
            foreach (WirelessNetwork network in WirelessMonitoring.GetNetworks(adapter.Id).OrderByDescending(network => network.SignalQuality))
            {
                Console.WriteLine($"{network.SignalQuality,3} % {network.Ssid} {network.Security}");
            }
        },
        error => Console.Error.WriteLine(error.Message));

try
{
    WirelessMonitoring.Scan(adapter.Id);
}
catch (Win32Exception exception)
{
    // The radio is off, or the user does not allow the use of the location.
    Console.Error.WriteLine(exception.Message);
}

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `Scan` starts the scan and returns at once. `ObserveChanges()` reports `ScanCompleted` or `ScanFailed`, usually within four seconds.
- `ObserveChanges()` does not report changes of the signal. Use `Observe(interval)` for them, which delivers every reading, also when nothing changed.
- `Capture()` and `Observe(interval)` give an empty list when the computer has no Wi-Fi adapter or the Wi-Fi service does not run.

### Location permission

Since Windows 11 version 24H2, the user must allow desktop applications to use the location (Settings, Privacy & security, Location, "Let desktop apps access your location"). Without this permission:

- `GetNetworks` and `Scan` throw a `Win32Exception` with the error 5.
- `WirelessInterface.Connection` is `null`, and `ConnectionStatus` is `AccessDenied`.

The address `ms-settings:privacy-location` opens this page of the settings.

### Values

| Type | Content |
| --- | --- |
| `WirelessInterface` | `Id` (the other methods need it), `Description`, `State`, `Connection`, and `ConnectionStatus`. |
| `WirelessConnection` | `Ssid`, `ProfileName`, `AccessPoint` (the hardware address), `SignalQuality`, `ReceiveKilobitsPerSecond`, `TransmitKilobitsPerSecond`, and `Security`. |
| `WirelessNetwork` | `Ssid`, `ProfileName`, `SignalQuality`, `IsSecured`, `Security`, `IsConnected`, `IsConnectable`, and `AccessPointCount`. |

- `State` is a `WirelessInterfaceState`: `NotReady` (for example, the radio is off), `Connected`, `Disconnecting`, `Disconnected`, `Associating`, `Discovering`, `Authenticating`, or `AdHocNetworkFormed`.
- `ConnectionStatus` tells why `Connection` is `null`: `Unavailable` while the adapter is not connected, `AccessDenied` without the location permission, and `Failed` when Windows cannot read the connection, for example because it ended at that moment. It is `Available` when `Connection` has a value.
- `SignalQuality` is from 0 to 100.
- `IsSecured` tells whether the network needs a password or an account, or encrypts its traffic. `IsConnectable` tells whether the adapter can connect to it, and `AccessPointCount` is the number of access points in range.
- `Ssid` of a `WirelessNetwork` is empty when the network is hidden. `ProfileName` is empty when there is no saved profile.
- A network with several saved profiles is in the list once for each profile.
- `WirelessSecurity` tells how the network checks its users: `Open`, `EnhancedOpen` (open, but encrypted), `SharedKey` (WEP), `WpaPersonal`, `Wpa2Personal`, `Wpa3Personal` (password), `WpaEnterprise`, `Wpa2Enterprise`, `Wpa3Enterprise`, `Wpa3Enterprise192` (user account), `WpaAdHoc`, or `None` when Windows did not report a method. A method that the enumeration does not know keeps its number.

## Connect to a Wi-Fi network

`WirelessMonitoring.Connect(...)` connects an adapter with a profile that Windows already has. The library does not create profiles.

| API | Purpose |
| --- | --- |
| `WirelessMonitoring.GetProfiles(interfaceId)` | Read the names of the saved profiles, in the order in which Windows uses them. |
| `WirelessMonitoring.Connect(interfaceId, profileName)` | Start to connect with a saved profile. |
| `WirelessMonitoring.Disconnect(interfaceId)` | Disconnect the adapter from its network. |

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;

WirelessInterface? adapter = WirelessMonitoring.Capture().FirstOrDefault();
string? profile = adapter is null ? null : WirelessMonitoring.GetProfiles(adapter.Id).FirstOrDefault();
if (adapter is null || profile is null)
{
    Console.WriteLine("There is no Wi-Fi adapter or no saved profile.");
    return;
}

using IDisposable results = WirelessMonitoring.ObserveChanges()
    .Where(change => change.Kind == WirelessChangeKind.ConnectionCompleted && change.InterfaceId == adapter.Id)
    .Subscribe(
        change => Console.WriteLine(change.IsSuccess ? $"Connected to {change.Ssid}" : $"Not connected, reason {change.ReasonCode}"),
        error => Console.Error.WriteLine(error.Message));

WirelessMonitoring.Connect(adapter.Id, profile);

Console.WriteLine("Press Enter to stop.");
Console.ReadLine();
```

- `Connect` and `Disconnect` start the operation and return at once. `ObserveChanges()` reports the result, so subscribe before you call them.
- After `ConnectionCompleted`, look at `IsSuccess`. The attempt ended, but the adapter is connected only when the value is `true`.
- A `WirelessChange` has the `Kind`, the `InterfaceId`, and for a change of the connection the `ProfileName` and the `Ssid`. The names are empty for the other kinds.
- `ReasonCode` is the Windows code [`WLAN_REASON_CODE`](https://learn.microsoft.com/windows/win32/nativewifi/wlan-reason-code) of a change of the connection or of a failed scan. The value 0 means that Windows gives no reason, also for a failure.

| `WirelessChangeKind` | Meaning |
| --- | --- |
| `ScanCompleted`, `ScanFailed` | A scan ended or failed. |
| `Connecting`, `ConnectionCompleted` | The adapter starts to connect, or the attempt ended. |
| `ConnectionAttemptFailed` | One attempt failed. Windows can try again. |
| `Disconnecting`, `Disconnected` | The adapter starts to disconnect, or is disconnected. |
| `InterfaceArrived`, `InterfaceRemoved` | An adapter was added or enabled, or was removed or disabled. |
| `ProfilesChanged` | A saved profile was added, changed, or deleted. |
| `NetworksRefreshed` | Windows updated its list of networks. |
| `None` | No change. The stream does not report it. |

## Threads

| Source | Thread of the observer |
| --- | --- |
| `AudioDevices.ObserveDevices(...)`, `AudioTarget.ObserveDevice()` and `ObserveVolume()`, `NetworkMonitoring.ObserveConnectivity()` and `ObserveNetworks()` | The first value arrives while `Subscribe` runs, on the thread that subscribes. Later values arrive on a thread that belongs to the stream. |
| `AudioDevices.ObserveChanges()`, `WirelessMonitoring.ObserveChanges()` | A thread that belongs to the stream. There is no first value. |
| `AudioTarget.ObservePeak(interval)`, `AudioTarget.ObserveSessions(interval)`, `WirelessMonitoring.Observe(interval)` | A thread pool thread, also for the first value. |

- The observers of a stream with its own thread share this thread. Return quickly, because a slow observer delays the others.
- The next interval starts when your observer has handled the last value, so two readings never overlap.
- The methods run on the thread that calls them. You can call them on every thread.
- Use `ObserveOn` to continue on the UI thread, as shown in [Threads](observables.md#threads).

## Errors

A stream reports a failure through `OnError`, so pass an error handler to `Subscribe`. After an error, subscribe again.

| Situation | Result |
| --- | --- |
| There is no audio device, or the Windows audio service does not run | The lists are empty, the values are `null`, and the commands return `false`. This is not an error. |
| Windows cannot read or change an audio device | `Win32Exception` |
| A volume level is not a number from 0 to 1, an enumeration value is not defined, or `GetDevices` gets no state | `ArgumentOutOfRangeException` |
| The id of a device or session, or the name of a profile is empty | `ArgumentException` |
| The Windows service for the network list is disabled | `CaptureConnectivity()` and `CaptureNetworks()` throw a `Win32Exception`, and the streams end with it. |
| The Wi-Fi service does not run or is not installed | `Capture()` returns an empty list. `ObserveChanges()` ends with a `NotSupportedException`, and the other methods of `WirelessMonitoring` throw it. |
| A Wi-Fi adapter or profile does not exist | `Win32Exception` |
| The Wi-Fi radio is off | `GetNetworks` and `Scan` throw a `Win32Exception`. |
| The user does not allow the use of the location | `GetNetworks` and `Scan` throw a `Win32Exception` with the error 5. |
| The caller may not use the profile or disconnect the adapter | `Connect` and `Disconnect` throw a `Win32Exception` with the error 5. |
| An interval is shorter than one millisecond or longer than about 49 days | `ArgumentOutOfRangeException` |

What happens when your own observer throws depends on the stream. See also [Exceptions in your observer](observables.md#exceptions-in-your-observer).

- `ObservePeak(interval)`, `ObserveSessions(interval)`, and `WirelessMonitoring.Observe(interval)`: the exception is unhandled and ends the process.
- All other streams of this guide: only your subscription ends. The exception is [logged](observables.md#logging) with event id 2300 and passed to your `OnError` handler.

## Log events

These events appear when you assign a [logger factory](observables.md#logging):

| Event id | Level | Meaning |
| --- | --- | --- |
| 2300 | Error | An observer threw an exception, or did not handle an error of its stream. |
| 3300 | Debug | `CaptureNetworks()` or `ObserveNetworks()` left out a network, because Windows did not return its values. The entry has the id of the network and the error code of Windows. |

## Limits

- Windows has no documented function to change the default audio device, so the library has none.
- The library does not play, record, or change audio data. For short sounds see [Sounds](power-and-recovery.md#sounds).
- The library connects only with saved Wi-Fi profiles. It does not create, change, or delete them.
- On Windows Server, Wi-Fi needs the feature "Wireless LAN Service".
