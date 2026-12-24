// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Holds the native raw input registration of one stream.</summary>
/// <param name="flags">The registration flags the stream needs.</param>
/// <param name="devices">The devices the stream observes.</param>
/// <remarks>
/// Windows keeps one registration for each device in a process. Each device is registered with the flags of all active
/// streams that use it, and is removed when the last of these streams stops.
/// </remarks>
internal sealed class RawInputRegistration(RawInputDeviceFlags flags, RawInputDeviceSet devices)
{
    /// <summary>Synchronizes access to the shared registration state.</summary>
    private static readonly Lock SyncRoot = new();

    /// <summary>Writes the messages of this class.</summary>
    private static readonly HostLogger Log = new(typeof(RawInputRegistration));

    /// <summary>The registrations held by active streams.</summary>
    private static readonly List<RawInputRegistration> Active = [];

    /// <summary>The native registration of each device, or the default value when the device is not registered.</summary>
    private static readonly NativeState[] Registered = new NativeState[RawInputDeviceSet.DeviceCount];

    /// <summary>The registration flags the stream needs.</summary>
    private readonly RawInputDeviceFlags _flags = flags;

    /// <summary>The devices the stream observes.</summary>
    private readonly RawInputDeviceSet _devices = devices;

    /// <summary>The window that receives the input.</summary>
    private long _windowHandle;

    /// <summary>Registers the devices for a window.</summary>
    /// <param name="windowHandle">The window that receives the input.</param>
    /// <exception cref="Win32Exception">Windows rejects the registration.</exception>
    internal void Register(long windowHandle)
    {
        lock (SyncRoot)
        {
            _windowHandle = windowHandle;
            Active.Add(this);
            var required = GetRequiredStates();
            var registered = false;
            try
            {
                Apply(required);
                registered = true;
            }
            finally
            {
                if (!registered)
                {
                    _ = Active.Remove(this);
                }
            }

            required.CopyTo(Registered, 0);
        }
    }

    /// <summary>
    /// Releases the devices that no other stream uses.
    /// A device that Windows does not release is forgotten, so that it cannot block a later registration.
    /// </summary>
    internal void Release()
    {
        lock (SyncRoot)
        {
            if (!Active.Remove(this))
            {
                return;
            }

            var required = GetRequiredStates();
            try
            {
                Apply(required);
            }
            catch (Win32Exception error)
            {
                Log.RawInputReleaseFailed(error);
            }

            required.CopyTo(Registered, 0);
        }
    }

    /// <summary>Applies the difference between the native registrations and the required ones.</summary>
    /// <param name="required">The required registration of each device.</param>
    /// <exception cref="Win32Exception">Windows rejects the registration.</exception>
    private static void Apply(NativeState[] required)
    {
        List<RawInputDevice> changes = [];
        for (var index = 0; index < required.Length; index++)
        {
            if (required[index] == Registered[index])
            {
                continue;
            }

            var device = (RawInputDevices)index;
            changes.Add(required[index] == default
                ? RawInputApi.CreateRawInputDevice(IntPtr.Zero, device, RawInputDeviceFlags.Remove)
                : RawInputApi.CreateRawInputDevice((nint)required[index].WindowHandle, device, required[index].Flags));
        }

        if (changes.Count != 0)
        {
            RawInputApi.RegisterRawInput([.. changes]);
        }
    }

    /// <summary>Combines what the active streams need for all devices.</summary>
    /// <returns>The required registration of each device.</returns>
    private static NativeState[] GetRequiredStates()
    {
        var required = new NativeState[Registered.Length];
        for (var index = 0; index < required.Length; index++)
        {
            required[index] = GetRequiredState((RawInputDevices)index);
        }

        return required;
    }

    /// <summary>Combines what the active streams need for a device.</summary>
    /// <param name="device">The raw input device.</param>
    /// <returns>The required registration, or the default value when no stream uses the device.</returns>
    private static NativeState GetRequiredState(RawInputDevices device)
    {
        var state = default(NativeState);
        foreach (var registration in Active)
        {
            if (registration._devices.Contains(device))
            {
                state = new(registration._windowHandle, state.Flags | registration._flags);
            }
        }

        return state;
    }

    /// <summary>The native registration of one device.</summary>
    /// <param name="WindowHandle">The window that receives the input.</param>
    /// <param name="Flags">The registration flags.</param>
    private readonly record struct NativeState(long WindowHandle, RawInputDeviceFlags Flags);
}
