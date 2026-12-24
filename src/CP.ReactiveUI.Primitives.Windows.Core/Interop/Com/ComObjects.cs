// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NET
using System.Runtime.InteropServices.Marshalling;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Interop.Com;

/// <summary>Creates, wraps, and releases COM objects with or without the COM support built into the runtime.</summary>
internal static class ComObjects
{
#if NET
    /// <summary>The runtime switch that applications use to turn built-in COM off.</summary>
    private const string BuiltInComSwitch = "System.Runtime.InteropServices.BuiltInComInterop.IsSupported";

    /// <summary>Gets a value indicating whether the runtime can create its own COM wrappers, which Native AOT cannot.</summary>
    internal static bool IsBuiltInComSupported =>
        CanUseBuiltInCom(RuntimeFeature.IsDynamicCodeSupported, AppContext.TryGetSwitch(BuiltInComSwitch, out var isEnabled), isEnabled);

    /// <summary>Determines whether an application can use the COM wrappers of the runtime.</summary>
    /// <param name="isDynamicCodeSupported">Whether the runtime can create code, which Native AOT cannot.</param>
    /// <param name="hasSwitch">Whether the application sets the switch for built-in COM.</param>
    /// <param name="isEnabled">The value of the switch, which is ignored when the application does not set it.</param>
    /// <returns><see langword="true" /> when built-in COM is available.</returns>
    internal static bool CanUseBuiltInCom(bool isDynamicCodeSupported, bool hasSwitch, bool isEnabled) =>
        isDynamicCodeSupported && (!hasSwitch || isEnabled);

    /// <summary>Creates a COM object whose interfaces are declared with source-generated COM.</summary>
    /// <param name="classIdentifier">The class identifier.</param>
    /// <returns>The COM object.</returns>
    internal static unsafe object CreateInstance(Guid classIdentifier)
    {
        var interfaceIdentifier = IUnknown.IID_Guid;
        void* instance;
        _ = PInvoke.CoCreateInstance(&classIdentifier, null, CLSCTX.CLSCTX_ALL, &interfaceIdentifier, &instance).ThrowOnFailure();
        try
        {
            return Wrap((IntPtr)instance);
        }
        finally
        {
            _ = Marshal.Release((IntPtr)instance);
        }
    }

    /// <summary>Wraps a COM pointer in a managed object.</summary>
    /// <param name="unknown">The COM pointer, whose reference stays with the caller.</param>
    /// <returns>The managed object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static object FromUnknown(IntPtr unknown) => FromUnknown(unknown, IsBuiltInComSupported);

    /// <summary>Wraps a COM pointer in a managed object.</summary>
    /// <param name="unknown">The COM pointer, whose reference stays with the caller.</param>
    /// <param name="useBuiltInCom">Whether to use the wrapper built into the runtime.</param>
    /// <returns>The managed object.</returns>
    internal static object FromUnknown(IntPtr unknown, bool useBuiltInCom) =>
        useBuiltInCom ? Marshal.GetObjectForIUnknown(unknown) : Wrap(unknown);

    /// <summary>Determines whether a value wraps a COM object.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns><see langword="true" /> when the value wraps a COM object.</returns>
    internal static bool IsComObject(object value) => value is ComObject || Marshal.IsComObject(value);

    /// <summary>Releases the COM object held by a wrapper.</summary>
    /// <param name="value">The COM wrapper.</param>
    /// <returns>The remaining number of wrapper references.</returns>
    internal static int Release(object value)
    {
        if (value is not ComObject comObject)
        {
            return Marshal.ReleaseComObject(value);
        }

        comObject.FinalRelease();
        return 0;
    }

    /// <summary>Wraps a COM pointer for source-generated COM interfaces.</summary>
    /// <param name="unknown">The COM pointer.</param>
    /// <returns>A wrapper that can be released deterministically.</returns>
    private static object Wrap(IntPtr unknown) =>
        new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(unknown, CreateObjectFlags.UniqueInstance);
#else
    /// <summary>Creates a COM object.</summary>
    /// <param name="classIdentifier">The class identifier.</param>
    /// <returns>The COM object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static object CreateInstance(Guid classIdentifier) =>
        Activator.CreateInstance(Type.GetTypeFromCLSID(classIdentifier));

    /// <summary>Wraps a COM pointer in a managed object.</summary>
    /// <param name="unknown">The COM pointer, whose reference stays with the caller.</param>
    /// <returns>The managed object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static object FromUnknown(IntPtr unknown) => Marshal.GetObjectForIUnknown(unknown);

    /// <summary>Determines whether a value wraps a COM object.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns><see langword="true" /> when the value wraps a COM object.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsComObject(object value) => Marshal.IsComObject(value);

    /// <summary>Releases the COM object held by a wrapper.</summary>
    /// <param name="value">The COM wrapper.</param>
    /// <returns>The remaining number of wrapper references.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Release(object value) => Marshal.ReleaseComObject(value);
#endif
}
