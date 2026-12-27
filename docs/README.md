<a href="../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# Feature guide

[Install a package](getting-started.md) · [Use observables](observables.md) · [Browse the API](api-reference-generated.md) · [Upgrade](upgrading.md)

Choose a task to see the C# calls, then use the detailed guides for setup, error handling and resource lifetimes. Desktop examples use `ReactiveUI.Primitives` unless marked otherwise. See [System.Reactive imports](getting-started.md#reactive-package-variant) for the alternative package.

## Guides by task

| Guide | What you can do |
| --- | --- |
| [Windows and appearance](appearance-and-windows.md) | Find and position windows, follow theme and accessibility changes, scale for DPI and customize title bars. |
| [Messages and clipboard](messages-and-clipboard.md) | Receive window messages, watch sessions and exchange text, files, images or custom formats. |
| [Input and devices](input.md) | Register hot keys, observe keyboard and mouse input, handle touch and pen, track devices and use controllers. |
| [Notifications and app bars](notifications-and-app-bars.md) | Give a tray icon a menu, show balloons, flash a window or dock it to the screen. |
| [Taskbar and jump lists](taskbar-and-jump-lists.md) | Publish progress, overlays, thumbnail buttons and recent destinations. |
| [Files and Explorer](files-and-shell.md) | Watch folders, manage shortcuts and associations, inspect properties and work with the Recycle Bin. |
| [Dialogs and images](shell-recipes.md) | Choose files and folders, extract icons, capture cursors and request thumbnails. |
| [Application lifecycle](application-lifecycle.md) | Coordinate instances, start at sign-in, write crash dumps and manage a console. |
| [Power and recovery](power-and-recovery.md) | Watch battery and sleep events, keep the PC awake, schedule timers, play sounds and handle restart. |
| [Processes](processes.md) | Open documents, request elevation, stream command output and limit child processes. |
| [Audio and networks](audio-and-networks.md) | Control volume per application, follow connectivity and cost, and scan for Wi-Fi. |
| [System monitoring](windows-system-monitoring.md) | Sample CPU, memory, disks, GPU and sensors, inspect processes and query WMI or counters. |
| [Windows services and security](system-and-security.md) | Follow logs and sessions, manage services, store credentials, check security status and monitor print jobs. |
| [Installed software](system-recipes.md) | List installed applications and inspect their registration details. |
| [Core interop](core.md) | Work with native geometry, pixels, handles, registry changes and files in use. |
| [Optional integrations](integrations.md) | Query Citrix sessions and telemetry, use virtual channels or host the legacy WebBrowser control. |

## Find a C# example

| Feature | Main types | Example |
| --- | --- | --- |
| Clipboard | `ClipboardNative` | [Clipboard](messages-and-clipboard.md#clipboard) |
| Windows of any application | `InteropWindowQueryExtensions`, `IInteropWindow`, `WinEventHook` | [Desktop Windows](window-recipes.md#desktop-windows) |
| Your own windows | `WindowsExtensions`, `FormsExtensions`, `InteropWindowStateExtensions`, `VirtualDesktopExtensions` | [Windows guide](appearance-and-windows.md) |
| Theme and accessibility | `ThemeMonitor`, `AccessibilityMonitor` | [Appearance](window-recipes.md#appearance-and-accessibility) |
| Title bar and material | `DwmApi` | [Desktop Composition](window-recipes.md#desktop-composition) |
| Displays and DPI | `DisplayTopology`, `DpiHandler`, `BitmapScaleHandler` | [Display And DPI](window-recipes.md#display-and-dpi) |
| Icons, cursors, and previews | `IconHelper`, `CursorHelper`, `FileThumbnail` | [Icons](shell-recipes.md#icons-cursors-and-shell-images) |
| File and folder dialogs | `FileDialog`, `FileOpenDialogBuilder` | [Shell Dialogs](shell-recipes.md#shell-dialogs) |
| Notification area | `NotificationIcon`, `UserNotificationMonitor` | [Notifications](desktop-recipes.md#notifications-and-app-bars) |
| Attention and app bars | `WindowAttention`, `AppBarExtensions` | [App bars](desktop-recipes.md#notifications-and-app-bars) |
| Taskbar | `TaskbarButton`, `JumpList`, `AppUserModelId`, `TaskbarMonitor` | [Taskbar](desktop-recipes.md#taskbar-and-jump-lists) |
| Keyboard and mouse | `KeyboardHook`, `MouseHook`, `KeyboardInputGenerator`, `MouseInputGenerator` | [Hooks](input-recipes.md#keyboard-and-mouse-hooks) |
| Hot keys and user activity | `HotKeys`, `LockKeys`, `KeyboardLayouts`, `NativeInput` | [Hot keys](input-recipes.md#hot-keys-touch-pen-and-controllers) |
| Touch, pen, and media keys | `PointerInputFormsExtensions`, `AppCommandFormsExtensions` | [Touch and pen](input-recipes.md#hot-keys-touch-pen-and-controllers) |
| Game controllers | `GameControllers` | [Controllers](input-recipes.md#hot-keys-touch-pen-and-controllers) |
| Devices and raw input | `DeviceNotification`, `RawInputMonitor` | [Devices](input-recipes.md#devices-and-raw-input) |
| Start of the application | `SingleInstance`, `StartupRegistration` | [Application lifecycle](power-and-recovery.md#application-lifecycle-and-console) |
| Crash and shutdown | `CrashDump`, `ApplicationRestartManager`, `ShutdownBlockReason` | [Restart](power-and-recovery.md#application-restart-and-end-session), [crash dumps](application-lifecycle.md#write-crash-dumps) |
| Console | `ConsoleControl`, `ConsoleWindow` | [Console](power-and-recovery.md#application-lifecycle-and-console) |
| Power | `PowerBroadcastListener`, `PowerSettingListener`, `PowerRequest`, `PowerManagementApi` | [Power](power-and-recovery.md#power-timers-and-multimedia) |
| Timers and sounds | `WaitableTimer`, `WinMm` | [Timers](power-and-recovery.md#power-timers-and-multimedia) |
| Processes | `ShellLauncher`, `ProcessCommand`, `ProcessJob`, `ProcessElevation` | [Processes](system-recipes.md#processes) |
| Files | `FileSystemMonitor`, `ShellFileOperationBuilder`, `RecycleBin`, `KnownFolderPaths` | [Files](shell-recipes.md#files-and-shell) |
| Explorer | `ShellShortcut`, `ApplicationAssociations`, `FileAssociations`, `ShellFileProperties`, `ShellChangeMonitor` | [Shell](shell-recipes.md#files-and-shell) |
| Audio | `AudioDevices`, `AudioTarget` | [Audio](system-recipes.md#audio-networks-and-wi-fi) |
| Networks and Wi-Fi | `NetworkMonitoring`, `WirelessMonitoring` | [Networks](system-recipes.md#audio-networks-and-wi-fi) |
| System monitoring | `WindowsSystem`, `CpuMonitoring`, `ProcessMonitoring` | [Monitoring](system-recipes.md#windows-system-monitoring-and-task-manager-applications) |
| WMI and performance counters | `WindowsManagement`, `PerformanceCounterQuery` | [Monitoring guide](windows-system-monitoring.md) |
| Services and event logs | `ServiceMonitoring`, `EventLogMonitoring` | [Services](system-recipes.md#services-event-logs-sessions-credentials-and-printers) |
| Sessions | `SessionMonitoring`, `WindowsSessionListener` | [Sessions](system-recipes.md#services-event-logs-sessions-credentials-and-printers) |
| Credentials and protection | `CredentialStore`, `CredentialPrompt`, `SecurityCenter` | [Credentials](system-recipes.md#services-event-logs-sessions-credentials-and-printers) |
| Printers | `PrinterMonitoring` | [Printers](system-recipes.md#services-event-logs-sessions-credentials-and-printers) |
| Installed software | `InstallationInformation`, `AppQueryExtensions` | [Software](system-recipes.md#software-inventory), [Store apps](window-recipes.md#store-app-visibility) |
| Window messages | `SharedMessageWindow`, `MessageLoop` | [Messaging](messages-and-clipboard.md#messaging-and-session-state) |
| Registry, locked files, and native values | `RegistryMonitor`, `RestartManager`, `NativeRect`, `BitmapAccessor<TPixel>` | [Core](core.md#core-native-primitives) |
| Citrix and web browser control | `WinFrame`, `ExtendedWebBrowser` | [Integrations](integrations.md#optional-integrations) |

## Common tasks across packages

- [Manage subscriptions and dispatch UI updates](observables.md#threads)
- [Use fluent operations and observable results](observables.md#fluent-operations-and-observable-results)
- [Log native errors](observables.md#logging)
- [Publish with trimming or Native AOT](observables.md#native-aot-and-trimming)
