// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using Microsoft.Win32;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the internal parts that several features share.</summary>
internal static partial class FoundationAotChecks
{
    /// <summary>Gets the checks.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("COM callback", ReceiveComCallback),
        new("COM apartments", static () => Expect("STA MTA", $"{ComApartment.Run(ApartmentState.STA, GetApartment)} {ComApartment.Run(GetApartment)}")),
        new("Snapshot stream", ReadSnapshots),
        new("Value of registry keys", ObserveKeyValue),
        new("Shell item", ReadShellItem),
        new("Command line", static () => Expect("a \"b c\"", CommandLineArguments.Join("a", "b c"))),
    ];

    /// <summary>Gets the apartment of the current thread.</summary>
    /// <returns>The apartment.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ApartmentState GetApartment() => Thread.CurrentThread.GetApartmentState();

    /// <summary>Registers a managed object with COM, which calls it when the thread enters and leaves an apartment.</summary>
    /// <returns>The result.</returns>
    private static string ReceiveComCallback()
    {
        var spy = new InitializeSpy();
        _ = ComApartment.Run(ApartmentState.STA, () =>
        {
            using var sink = new ComSink(spy, new("00000034-0000-0000-C000-000000000046"));
            Marshal.ThrowExceptionForHR(NativeMethods.CoRegisterInitializeSpy(sink.Pointer, out var cookie));
            _ = ComApartment.Run(ApartmentState.STA, GetApartment);
            Marshal.ThrowExceptionForHR(NativeMethods.CoRevokeInitializeSpy(cookie));
            return true;
        });
        return Expect("1 entry, 1 exit", $"{spy.Entries} entry, {spy.Exits} exit");
    }

    /// <summary>Reads a list on the thread pool after a signal, until the list no longer exists.</summary>
    /// <returns>The result.</returns>
    private static string ReadSnapshots()
    {
        using var received = new ManualResetEventSlim();
        using var completed = new ManualResetEventSlim();
        var observer = new RecordingObserver(received, completed);
        var exists = true;
        using var subscription = new SnapshotSubscription<IReadOnlyList<int>>(observer, Read, SequenceComparer<int>.Instance);
        subscription.Signal();
        Wait(received, "snapshot");
        exists = false;
        subscription.Signal();
        Wait(completed, "end of the snapshots");
        return Expect("1 2", string.Join(' ', observer.Items));

        bool Read(out IReadOnlyList<int> value)
        {
            value = [1, 1 + 1];
            return exists;
        }
    }

    /// <summary>Observes a value of a temporary key.</summary>
    /// <returns>The result.</returns>
    private static string ObserveKeyValue()
    {
        const string ValueName = "Level";
        var path = $@"Software\CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.{Environment.ProcessId}.Value";
        try
        {
            using var changed = new ManualResetEventSlim();
            using var subscription = CurrentUserKeys.ObserveValue(Read, path).Subscribe(value =>
            {
                if (value == 1)
                {
                    changed.Set();
                }
            });
            using var key = Registry.CurrentUser.CreateSubKey(path);
            key.SetValue(ValueName, 1);
            Wait(changed, "registry value");
            return "observed";
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }

        int Read()
        {
            using var key = Registry.CurrentUser.OpenSubKey(path);
            return key?.GetValue(ValueName) is int value ? value : 0;
        }
    }

    /// <summary>Creates a shell item and reads its path.</summary>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe string ReadShellItem() =>
        ComApartment.Run(ApartmentState.STA, static () =>
        {
            var item = ShellItems.Create(Environment.SystemDirectory);
            try
            {
                return Expect(Environment.SystemDirectory.ToUpperInvariant(), ShellItems.GetPath(item)?.ToUpperInvariant());
            }
            finally
            {
                _ = item->Release();
            }
        });

    /// <summary>The native functions of the checks.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Registers an object that COM calls when this thread enters or leaves an apartment.</summary>
        /// <param name="spy">The interface pointer.</param>
        /// <param name="cookie">Receives the identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [LibraryImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CoRegisterInitializeSpy(IntPtr spy, out ulong cookie);

        /// <summary>Ends a registration.</summary>
        /// <param name="cookie">The identifier of the registration.</param>
        /// <returns>The native status.</returns>
        [LibraryImport("ole32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int CoRevokeInitializeSpy(ulong cookie);
    }

    /// <summary>Counts the calls of COM.</summary>
    [GeneratedComClass]
    private sealed partial class InitializeSpy : IInitializeSpy
    {
        /// <summary>Gets the number of times that the thread entered an apartment.</summary>
        internal int Entries { get; private set; }

        /// <summary>Gets the number of times that the thread left an apartment.</summary>
        internal int Exits { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PreInitialize(uint apartment, uint references) => 0;

        /// <inheritdoc />
        public int PostInitialize(int result, uint apartment, uint references)
        {
            Entries++;
            return result;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int PreUninitialize(uint references) => 0;

        /// <inheritdoc />
        public int PostUninitialize(uint references)
        {
            Exits++;
            return 0;
        }
    }

    /// <summary>Records the snapshots.</summary>
    /// <param name="received">The event to set after a snapshot.</param>
    /// <param name="completed">The event to set at the end.</param>
    private sealed class RecordingObserver(ManualResetEventSlim received, ManualResetEventSlim completed) : IObserver<IReadOnlyList<int>>
    {
        /// <summary>Gets the items of all snapshots.</summary>
        internal List<int> Items { get; } = [];

        /// <inheritdoc />
        public void OnNext(IReadOnlyList<int> value)
        {
            Items.AddRange(value);
            received.Set();
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            Items.Clear();
            completed.Set();
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnCompleted() => completed.Set();
    }
}
