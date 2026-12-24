// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls the Windows performance data helper library.</summary>
internal sealed
#if !NETFRAMEWORK
partial
#endif
class PerformanceCounterApi : IPerformanceCounterApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint OpenQuery(out IntPtr query) => NativeMethods.PdhOpenQueryW(null, UIntPtr.Zero, out query);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint AddCounter(SafeHandle query, string path, out IntPtr counter) => NativeMethods.PdhAddEnglishCounterW(query, path, UIntPtr.Zero, out counter);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Collect(SafeHandle query) => NativeMethods.PdhCollectQueryData(query);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint ReadValue(IntPtr counter, uint format, IntPtr value) => NativeMethods.PdhGetFormattedCounterValue(counter, format, IntPtr.Zero, value);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint ReadArray(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items) =>
        NativeMethods.PdhGetFormattedCounterArrayW(counter, format, ref size, out count, items);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint CloseQuery(IntPtr query) => NativeMethods.PdhCloseQuery(query);

    /// <summary>Contains native PDH entry points.</summary>
    private static
#if !NETFRAMEWORK
    partial
#endif
    class NativeMethods
    {
#if NETFRAMEWORK
        /// <summary>Invokes the native PdhOpenQueryW operation.</summary>
        /// <param name="dataSource">The native dataSource parameter.</param>
        /// <param name="userData">The native userData parameter.</param>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", ExactSpelling = true, CharSet = CharSet.Unicode)]
        internal static extern uint PdhOpenQueryW(string dataSource, UIntPtr userData, out IntPtr query);
#else
        /// <summary>Invokes the native PdhOpenQueryW operation.</summary>
        /// <param name="dataSource">The native dataSource parameter.</param>
        /// <param name="userData">The native userData parameter.</param>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhOpenQueryW", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial uint PdhOpenQueryW(string dataSource, UIntPtr userData, out IntPtr query);
#endif

#if NETFRAMEWORK
        /// <summary>Invokes the native PdhAddEnglishCounterW operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <param name="path">The native path parameter.</param>
        /// <param name="userData">The native userData parameter.</param>
        /// <param name="counter">The native counter parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", ExactSpelling = true, CharSet = CharSet.Unicode)]
        internal static extern uint PdhAddEnglishCounterW(SafeHandle query, string path, UIntPtr userData, out IntPtr counter);
#else
        /// <summary>Invokes the native PdhAddEnglishCounterW operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <param name="path">The native path parameter.</param>
        /// <param name="userData">The native userData parameter.</param>
        /// <param name="counter">The native counter parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial uint PdhAddEnglishCounterW(SafeHandle query, string path, UIntPtr userData, out IntPtr counter);
#endif

#if NETFRAMEWORK
        /// <summary>Invokes the native PdhCollectQueryData operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhCollectQueryData", ExactSpelling = true)]
        internal static extern uint PdhCollectQueryData(SafeHandle query);
#else
        /// <summary>Invokes the native PdhCollectQueryData operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhCollectQueryData")]
        internal static partial uint PdhCollectQueryData(SafeHandle query);
#endif

#if NETFRAMEWORK
        /// <summary>Invokes the native PdhGetFormattedCounterValue operation.</summary>
        /// <param name="counter">The native counter parameter.</param>
        /// <param name="format">The native format parameter.</param>
        /// <param name="type">The native type parameter.</param>
        /// <param name="value">The native value parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterValue", ExactSpelling = true)]
        internal static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, IntPtr value);
#else
        /// <summary>Invokes the native PdhGetFormattedCounterValue operation.</summary>
        /// <param name="counter">The native counter parameter.</param>
        /// <param name="format">The native format parameter.</param>
        /// <param name="type">The native type parameter.</param>
        /// <param name="value">The native value parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterValue")]
        internal static partial uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, IntPtr value);
#endif

#if NETFRAMEWORK
        /// <summary>Invokes the native PdhGetFormattedCounterArrayW operation.</summary>
        /// <param name="counter">The native counter parameter.</param>
        /// <param name="format">The native format parameter.</param>
        /// <param name="size">The native size parameter.</param>
        /// <param name="count">The native count parameter.</param>
        /// <param name="items">The native items parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW", ExactSpelling = true)]
        internal static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items);
#else
        /// <summary>Invokes the native PdhGetFormattedCounterArrayW operation.</summary>
        /// <param name="counter">The native counter parameter.</param>
        /// <param name="format">The native format parameter.</param>
        /// <param name="size">The native size parameter.</param>
        /// <param name="count">The native count parameter.</param>
        /// <param name="items">The native items parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
        internal static partial uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, out uint count, IntPtr items);
#endif

#if NETFRAMEWORK
        /// <summary>Invokes the native PdhCloseQuery operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("pdh.dll", EntryPoint = "PdhCloseQuery", ExactSpelling = true)]
        internal static extern uint PdhCloseQuery(IntPtr query);
#else
        /// <summary>Invokes the native PdhCloseQuery operation.</summary>
        /// <param name="query">The native query parameter.</param>
        /// <returns>The native PDH status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("pdh.dll", EntryPoint = "PdhCloseQuery")]
        internal static partial uint PdhCloseQuery(IntPtr query);
#endif
    }
}
