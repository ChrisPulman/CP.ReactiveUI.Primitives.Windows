// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Instance-bound native operations for power setting controls.</summary>
internal sealed class PowerPlanOperations
{
    /// <summary>Gets the native name read operation, which reports the required size in bytes when it has no buffer.</summary>
    internal Func<Guid, byte[]?, (uint ErrorCode, uint Size)> ReadName { get; init; } = ReadNameNative;

    /// <summary>Gets the native setting read operation.</summary>
    internal Func<Guid, Guid, Guid, bool, PowerSettingRead> Read { get; init; } = ReadNative;

    /// <summary>Gets the native setting write operation.</summary>
    internal Func<Guid, Guid, Guid, bool, uint, uint> Write { get; init; } = WriteNative;

    /// <summary>Gets the native scheme activation operation.</summary>
    internal Func<Guid, uint> Activate { get; init; } = ActivateNative;

    /// <summary>Reads the friendly name of a scheme through the native provider.</summary>
    /// <param name="plan">The scheme identifier.</param>
    /// <param name="buffer">The destination for the null-terminated UTF-16 name, or null to read its size.</param>
    /// <returns>The native error and the name size in bytes.</returns>
    private static (uint ErrorCode, uint Size) ReadNameNative(Guid plan, byte[]? buffer)
    {
        var size = checked((uint)(buffer?.Length ?? 0));
        var error = PowerNativeMethods.NativeMethods.PowerReadFriendlyName(IntPtr.Zero, ref plan, IntPtr.Zero, IntPtr.Zero, buffer, ref size);
        return (error, size);
    }

    /// <summary>Reads the AC or DC setting through the native provider.</summary>
    /// <param name="plan">The scheme identifier.</param>
    /// <param name="subgroup">The subgroup identifier.</param>
    /// <param name="setting">The setting identifier.</param>
    /// <param name="dc">Whether to read the DC value.</param>
    /// <returns>The native error and value.</returns>
    private static PowerSettingRead ReadNative(Guid plan, Guid subgroup, Guid setting, bool dc)
    {
        uint value;
        var error = dc
            ? PowerNativeMethods.NativeMethods.PowerReadDCValueIndex(IntPtr.Zero, ref plan, ref subgroup, ref setting, out value)
            : PowerNativeMethods.NativeMethods.PowerReadACValueIndex(IntPtr.Zero, ref plan, ref subgroup, ref setting, out value);
        return new(error, value);
    }

    /// <summary>Persists the AC or DC setting through the native provider.</summary>
    /// <param name="plan">The scheme identifier.</param>
    /// <param name="subgroup">The subgroup identifier.</param>
    /// <param name="setting">The setting identifier.</param>
    /// <param name="dc">Whether to write the DC value.</param>
    /// <param name="value">The value index.</param>
    /// <returns>The native error code.</returns>
    private static uint WriteNative(Guid plan, Guid subgroup, Guid setting, bool dc, uint value) => dc
        ? PowerNativeMethods.NativeMethods.PowerWriteDCValueIndex(IntPtr.Zero, ref plan, ref subgroup, ref setting, value)
        : PowerNativeMethods.NativeMethods.PowerWriteACValueIndex(IntPtr.Zero, ref plan, ref subgroup, ref setting, value);

    /// <summary>Activates the specified scheme through the native provider.</summary>
    /// <param name="plan">The scheme identifier.</param>
    /// <returns>The native error code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ActivateNative(Guid plan) => PowerNativeMethods.NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref plan);
}
