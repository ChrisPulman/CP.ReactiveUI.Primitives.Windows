// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.System.WinRT;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Appearance;
#endif

/// <summary>Calls the Windows Runtime functions of Windows 8 and later.</summary>
internal sealed unsafe class WindowsUserInterfaceSettingsApi : IUserInterfaceSettingsApi
{
    /// <summary>The first method after the three methods of IUnknown and the three methods of IInspectable.</summary>
    private const int FirstMethodSlot = 6;

#if NET
    /// <summary>The first Windows version with the Windows Runtime.</summary>
    private const string MinimumPlatform = "windows8.0";
#endif

    /// <inheritdoc />
#if NET
    [System.Runtime.Versioning.SupportedOSPlatform(MinimumPlatform)]
#endif
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Initialize() => PInvoke.RoInitialize(RO_INIT_TYPE.RO_INIT_MULTITHREADED).Value;

    /// <inheritdoc />
#if NET
    [System.Runtime.Versioning.SupportedOSPlatform(MinimumPlatform)]
#endif
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Uninitialize() => PInvoke.RoUninitialize();

    /// <inheritdoc />
#if NET
    [System.Runtime.Versioning.SupportedOSPlatform(MinimumPlatform)]
#endif
    public int Activate(string className, Guid interfaceId, out IntPtr instance)
    {
        instance = IntPtr.Zero;
        HSTRING name = default;
        fixed (char* text = className.AsSpan())
        {
            _ = PInvoke.WindowsCreateString(text, checked((uint)className.Length), &name);
        }

        IInspectable* inspectable = null;
        var result = PInvoke.RoActivateInstance(name, &inspectable).Value;
        _ = PInvoke.WindowsDeleteString(name);
        if (result < 0)
        {
            return result;
        }

        void* requested = null;
        result = inspectable->QueryInterface(&interfaceId, &requested).Value;
        Release((IntPtr)inspectable);
        instance = (IntPtr)requested;
        return result;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(IntPtr instance) => _ = Marshal.Release(instance);

    /// <inheritdoc />
    public int GetColorValue(IntPtr settings, UserInterfaceColorType colorType, out UserInterfaceColor color)
    {
        fixed (UserInterfaceColor* value = &color)
        {
            return ((delegate* unmanaged[Stdcall]<IntPtr, UserInterfaceColorType, UserInterfaceColor*, int>)GetMethod(settings))(settings, colorType, value);
        }
    }

    /// <inheritdoc />
    public int GetTextScaleFactor(IntPtr settings, out double factor)
    {
        fixed (double* value = &factor)
        {
            return ((delegate* unmanaged[Stdcall]<IntPtr, double*, int>)GetMethod(settings))(settings, value);
        }
    }

    /// <summary>Gets the address of the first method that an interface declares itself.</summary>
    /// <param name="instance">The interface pointer.</param>
    /// <returns>The method address.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void* GetMethod(IntPtr instance) => (*(void***)instance)[FirstMethodSlot];
}
