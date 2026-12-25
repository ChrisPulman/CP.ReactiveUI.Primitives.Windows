// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text;
using CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
using CP.ReactiveUI.Primitives.Windows.Desktop.Power;
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
using CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for the life of an application: single instances, start at sign-in, terminals and power requests.</summary>
internal static class LifecycleAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Single instance", ForwardStart),
        new("Start at sign-in", ReadStartupState),
        new("Power request", KeepAwake),
        new("Changes of time and region", SubscribeToTimeAndRegion),
        new("Console signals", SubscribeToConsoleSignals),
        new("Crash dump", WriteCrashDump),
        new("Display state", ReadDisplayState),
        new("Console of the parent", AttachToParentConsole),
    ];

    /// <summary>Keeps the computer awake for a short time.</summary>
    /// <returns>The result.</returns>
    private static string KeepAwake()
    {
        using (PowerRequest.KeepSystemAwake("Running a check"))
        {
            return "The request was accepted.";
        }
    }

    /// <summary>Subscribes to the changes of the time and the regional formats, which do not happen during the check.</summary>
    /// <returns>The result.</returns>
    private static string SubscribeToTimeAndRegion()
    {
        var errors = string.Empty;
        using (EnvironmentMonitor.ObserveSystemTimeChanges().Subscribe(static _ => { }, error => errors += error.Message))
        using (EnvironmentMonitor.ObserveRegionChanges().Subscribe(static _ => { }, error => errors += error.Message))
        {
            return Expect("No errors.", $"No errors.{errors}");
        }
    }

    /// <summary>Registers for the signals of the console. The check sends none, because a signal reaches every process of the console.</summary>
    /// <returns>The result.</returns>
    private static string SubscribeToConsoleSignals()
    {
        var errors = string.Empty;
        using (ConsoleControl.ObserveSignals().Subscribe(static _ => { }, error => errors += error.Message))
        {
            return Expect("No errors.", $"No errors.{errors}");
        }
    }

    /// <summary>Writes a dump of a command interpreter that waits for input, and reads the first characters of the file.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The command interpreter did not start.</exception>
    private static string WriteCrashDump()
    {
        const int SignatureLength = 4;
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.dmp");
        using var child = Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("The command interpreter did not start.");
        try
        {
            // The first output shows that the process has loaded its modules.
            _ = child.StandardOutput.Read();
            CrashDump.Write(child.Id, path, CrashDumpKind.Mini);
            return Expect("MDMP", Encoding.ASCII.GetString(File.ReadAllBytes(path), 0, SignatureLength));
        }
        finally
        {
            child.Kill();
            File.Delete(path);
        }
    }

    /// <summary>Waits for the current state of the display, which Windows sends after the registration.</summary>
    /// <returns>The result.</returns>
    private static string ReadDisplayState()
    {
        using var received = new ManualResetEventSlim();
        var state = string.Empty;
        using var subscription = PowerSettingListener.Observe(PowerSettingListener.ConsoleDisplaySetting).Subscribe(change =>
        {
            state = $"The display is {change.Display}.";
            received.Set();
        });
        Wait(received, "display state");
        return state;
    }

    /// <summary>Tries to use the console of the parent. These checks run in a console normally, so there is nothing to attach to.</summary>
    /// <returns>The result.</returns>
    private static string AttachToParentConsole()
    {
        if (!ConsoleWindow.TryAttachToParent(out var console))
        {
            return "This process keeps its own console, or the parent has none.";
        }

        console.Dispose();
        return "Attached to the console of the parent.";
    }

    /// <summary>Observes the state of an entry that does not exist. This changes no entry of the user.</summary>
    /// <returns>The result.</returns>
    private static string ReadStartupState()
    {
        using var received = new ManualResetEventSlim();
        var state = string.Empty;
        using var subscription = StartupRegistration.ForCurrentUser($"Tests.{Guid.NewGuid():N}").ObserveState().Subscribe(value =>
        {
            state = value.ToString();
            received.Set();
        });
        Wait(received, "startup state");
        return Expect(nameof(StartupState.NotRegistered), state);
    }

    /// <summary>Starts an instance and forwards the arguments of a second start to it.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The start did not become the first instance.</exception>
    private static string ForwardStart()
    {
        var id = $"Tests.{Guid.NewGuid():N}";
        if (!SingleInstance.TryAcquire(id, [], out var instance))
        {
            throw new InvalidOperationException("The name is in use.");
        }

        using (instance)
        {
            using var received = new ManualResetEventSlim();
            var text = string.Empty;
            using var subscription = instance.ObserveActivations().Subscribe(activation =>
            {
                text = string.Join(' ', activation.Arguments);
                received.Set();
            });
            var isFirst = SingleInstance.TryAcquire(id, ["--open", "file"], out _);
            Wait(received, "later start");
            return Expect("False --open file", $"{isFirst} {text}");
        }
    }
}
