// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Apps;
using CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
using CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display;
using CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using CP.ReactiveUI.Primitives.Windows.Desktop.Software;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi;
using CP.ReactiveUI.Primitives.Windows.Native.Security;
using CP.ReactiveUI.Primitives.Windows.Native.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.TypeConverters;
using Microsoft.Win32;
using ReactiveUI.Primitives;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Uses one real operation of every feature that does not depend on WPF.</summary>
internal static class AotChecks
{
    /// <summary>The time allowed for an operating-system notification.</summary>
    private static readonly TimeSpan NotificationTimeout = TimeSpan.FromSeconds(10);

    /// <summary>The time between two actions that cause or await a notification.</summary>
    private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>The point that is converted to text.</summary>
    private static readonly NativePoint ConvertedPoint = new(1, 2);

    /// <summary>Gets every check.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Windows version", static () => $"Windows 10 or later: {WindowsVersion.IsWindows10OrLater}"),
        new("Displays", static () => $"{DisplayTopology.GetSnapshot().Count} displays, {DisplayTopology.GetPaths().Count} paths"),
        new("DPI", static () => $"{NativeDpiMethods.GetDpiForSystem()} DPI, aware: {NativeDpiMethods.IsDpiAware}"),
        new("Windows", ReadWindows),
        new("Store apps", static () => $"launcher visible: {AppQueryExtensions.IsLauncherVisible}"),
        new("Raw input devices", static () => $"{RawInputDeviceMonitor.GetDevicesSnapshot().Count} devices"),
        new("Installed software", ReadSoftware),
        new("Memory", static () => $"{Positive(MemoryMonitoring.Capture().TotalPhysicalBytes)} bytes"),
        new("Processes", static () => $"{Positive((ulong)ProcessMonitoring.Capture().Processes.Count)} processes"),
        new("CPU topology", static () => CpuTopologyMonitoring.Capture().Status.ToString()),
        new("WMI", QueryManagementProvider),
        new("Clipboard", RoundTripClipboard),
        new("Clipboard formats", static () => Expect("CF_UNICODETEXT", StandardClipboardFormats.UnicodeText.AsString())),
        new("Message window", ReceiveWindowHandle),
        new("Waitable timer", WaitForTimer),
        new("Registry changes", ObserveRegistry),
        new("GDI+ blur", BlurBitmap),
        new("Type converters", static () => Expect("1,2", new NativePointTypeConverter().ConvertToInvariantString(ConvertedPoint))),
        new("Device notifications", SubscribeToDevices),
        new("Citrix", static () => $"available: {WinFrame.IsAvailable}"),
    ];

    /// <summary>Returns a value after checking that it is not zero.</summary>
    /// <param name="value">The value to check.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The value is zero.</exception>
    private static ulong Positive(ulong value) => value != 0 ? value : throw new InvalidOperationException("The value is zero.");

    /// <summary>Returns a value after checking that it is the expected value.</summary>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The value differs.</exception>
    private static string Expect(string expected, string actual) =>
        string.Equals(expected, actual, StringComparison.Ordinal) ? actual : throw new InvalidOperationException($"Expected '{expected}' but got '{actual}'.");

    /// <summary>Reads the captions of the top-level windows.</summary>
    /// <returns>The result.</returns>
    private static string ReadWindows()
    {
        var count = 0;
        foreach (var window in InteropWindowQueryExtensions.GetTopLevelWindows())
        {
            _ = window.GetCaption();
            count++;
        }

        return $"{count} top-level windows";
    }

    /// <summary>Reads the installed software, whose details are filled from registry values by name.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">No software has a publisher.</exception>
    private static string ReadSoftware()
    {
        var count = 0;
        var published = 0;
        foreach (var software in InstallationInformation.InstalledSoftware())
        {
            count++;
            published += string.IsNullOrEmpty(software.Publisher) ? 0 : 1;
        }

        return published != 0 ? $"{count} programs" : throw new InvalidOperationException("No program details were read.");
    }

    /// <summary>Queries the operating system through WMI.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The query failed.</exception>
    private static string QueryManagementProvider()
    {
        var result = WindowsManagement.Query(@"root\cimv2", "SELECT Caption FROM Win32_OperatingSystem");
        return result.Rows.Count == 1 && result.Rows[0].TryGet<string>("Caption", out var caption)
            ? caption
            : throw new InvalidOperationException("The query returned no operating system.");
    }

    /// <summary>Writes and reads clipboard text.</summary>
    /// <returns>The result.</returns>
    private static string RoundTripClipboard()
    {
        using var clipboard = ClipboardNative.Access();
        clipboard.ClearContents();
        clipboard.SetAsUnicodeString("Native AOT");
        return Expect("Native AOT", clipboard.GetAsUnicodeString());
    }

    /// <summary>Waits for the shared message window.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="TimeoutException">The window was not created.</exception>
    private static string ReceiveWindowHandle()
    {
        using var created = new ManualResetEventSlim();
        using var subscription = SharedMessageWindow.ObserveHandleChanges().Subscribe(_ => created.Set());
        return created.Wait(NotificationTimeout) ? "created" : throw new TimeoutException("The message window was not created.");
    }

    /// <summary>Waits for a one-shot timer.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="TimeoutException">The timer did not fire.</exception>
    private static string WaitForTimer()
    {
        using var signaled = new ManualResetEventSlim();
        using var timer = new WaitableTimer();
        using var subscription = timer.ObserveSignals().Subscribe(_ => signaled.Set());
        return timer.SetOnce(ShortDelay) && signaled.Wait(NotificationTimeout)
            ? "signaled"
            : throw new TimeoutException("The timer did not fire.");
    }

    /// <summary>Observes a change below a temporary registry key.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="TimeoutException">The change was not reported.</exception>
    private static string ObserveRegistry()
    {
        var path = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.{Environment.ProcessId}";
        using var key = Registry.CurrentUser.CreateSubKey(path);
        try
        {
            using var changed = new ManualResetEventSlim();
            using var subscription = RegistryMonitor.ObserveChanges(RegistryHive.CurrentUser, path).Subscribe(_ => changed.Set());
            var deadline = Environment.TickCount64 + (long)NotificationTimeout.TotalMilliseconds;
            for (var attempt = 0; Environment.TickCount64 < deadline; attempt++)
            {
                key.SetValue(nameof(attempt), attempt);
                if (changed.Wait(ShortDelay))
                {
                    return "observed";
                }
            }

            throw new TimeoutException("The registry change was not reported.");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path);
        }
    }

    /// <summary>Blurs a bitmap.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The bitmap was not blurred.</exception>
    private static string BlurBitmap()
    {
        const int Size = 64;
        const int Radius = 20;
        using var bitmap = new Bitmap(Size, Size);
        return GdiPlusApi.ApplyBlur(bitmap, new(0, 0, Size, Size), Radius, false)
            ? "applied"
            : throw new InvalidOperationException("The bitmap was not blurred.");
    }

    /// <summary>Registers for and unregisters from device notifications.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The registration failed.</exception>
    private static string SubscribeToDevices()
    {
        Exception error = null;
        using (DeviceNotification.ObserveDeviceArrivals().Subscribe(static _ => { }, exception => error = exception))
        {
            Thread.Sleep(ShortDelay);
        }

        return error is null ? "registered" : throw new InvalidOperationException("The registration failed.", error);
    }
}
