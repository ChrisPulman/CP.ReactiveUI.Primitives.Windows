// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Media.Audio;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents a list of audio devices as the native device enumerator of Windows.</summary>
internal sealed unsafe class AudioEnumeratorStub : IDisposable
{
    /// <summary>The number of slots in the method table of the enumerator.</summary>
    private const int EnumeratorSlots = 8;

    /// <summary>The number of slots in the method table of the device list.</summary>
    private const int CollectionSlots = 5;

    /// <summary>The status for a device that does not exist.</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>The enumerator.</summary>
    private readonly ComObjectStub _enumerator;

    /// <summary>The device list.</summary>
    private readonly ComObjectStub _collection;

    /// <summary>The registered callback, or zero.</summary>
    private IntPtr _callback;

    /// <summary>Initializes a new instance of the <see cref="AudioEnumeratorStub"/> class.</summary>
    /// <param name="devices">The devices. The first one is the default device, and the stub disposes them.</param>
    internal AudioEnumeratorStub(params AudioEndpointStub[] devices)
    {
        Devices = [.. devices];
        ListCall list = List;
        GetDefaultCall getDefault = GetDefault;
        FindCall find = Find;
        CallbackCall register = Register;
        CallbackCall unregister = Unregister;
        CountCall count = Count;
        ItemCall item = Item;
        _enumerator = new(
            IMMDeviceEnumerator.IID_Guid,
            EnumeratorSlots,
            (Three, list),
            (Four, getDefault),
            (Five, find),
            (Six, register),
            (Seven, unregister));
        _collection = new(IMMDeviceCollection.IID_Guid, CollectionSlots, (Three, count), (Four, item));
    }

    /// <summary>Lists devices.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="flow">The direction.</param>
    /// <param name="states">The states.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ListCall(IntPtr self, int flow, uint states, IntPtr* result);

    /// <summary>Gets a default device.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="flow">The direction.</param>
    /// <param name="role">The role.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDefaultCall(IntPtr self, int flow, int role, IntPtr* result);

    /// <summary>Finds a device.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FindCall(IntPtr self, IntPtr id, IntPtr* result);

    /// <summary>Starts or ends notifications.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CallbackCall(IntPtr self, IntPtr callback);

    /// <summary>Counts the devices.</summary>
    /// <param name="self">The device list.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CountCall(IntPtr self, uint* result);

    /// <summary>Gets a device of the list.</summary>
    /// <param name="self">The device list.</param>
    /// <param name="index">The position.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ItemCall(IntPtr self, uint index, IntPtr* result);

    /// <summary>Gets the devices, of which the first one is the default device.</summary>
    internal List<AudioEndpointStub> Devices { get; }

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets the requested directions, roles, states and identifiers.</summary>
    internal List<string> Requests { get; } = [];

    /// <summary>Gets a value indicating whether a callback is registered.</summary>
    internal bool HasCallback => Volatile.Read(ref _callback) != IntPtr.Zero;

    /// <summary>Gets a value indicating whether every reference that the code under test got is released.</summary>
    internal bool IsReleased => _enumerator.References == 1 && _collection.References == 1 && Devices.TrueForAll(static device => device.IsReleased);

    /// <inheritdoc />
    public void Dispose()
    {
        _enumerator.Dispose();
        _collection.Dispose();
        Devices.ForEach(static device => device.Dispose());
    }

    /// <summary>Hands out a reference to the enumerator, as the creation of the COM object does.</summary>
    /// <returns>The reference.</returns>
    internal IntPtr Create()
    {
        _ = Marshal.AddRef(_enumerator.Pointer);
        return _enumerator.Pointer;
    }

    /// <summary>Calls the registered callback as Windows does.</summary>
    /// <param name="notify">Uses the callback.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Notify(Action<IntPtr> notify) => notify(Volatile.Read(ref _callback));

    /// <summary>Lists devices.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="flow">The direction.</param>
    /// <param name="states">The states.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int List(IntPtr self, int flow, uint states, IntPtr* result)
    {
        Requests.Add($"{(EDataFlow)flow} {(AudioDeviceStates)states}");
        var status = GetStatus(nameof(IMMDeviceEnumerator.EnumAudioEndpoints));
        if (status == 0)
        {
            *result = _collection.Pointer;
            _ = Marshal.AddRef(_collection.Pointer);
        }

        return status;
    }

    /// <summary>Gets the default device.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="flow">The direction.</param>
    /// <param name="role">The role.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int GetDefault(IntPtr self, int flow, int role, IntPtr* result)
    {
        Requests.Add($"{(EDataFlow)flow} {(ERole)role}");
        return Return(nameof(IMMDeviceEnumerator.GetDefaultAudioEndpoint), Devices.Count == 0 ? null : Devices[0], result);
    }

    /// <summary>Finds a device.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int Find(IntPtr self, IntPtr id, IntPtr* result)
    {
        var text = Marshal.PtrToStringUni(id)!;
        Requests.Add(text);
        return Return(nameof(IMMDeviceEnumerator.GetDevice), Devices.Find(device => device.Id == text), result);
    }

    /// <summary>Registers a callback.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status.</returns>
    private int Register(IntPtr self, IntPtr callback)
    {
        var status = GetStatus(nameof(IMMDeviceEnumerator.RegisterEndpointNotificationCallback));
        if (status == 0)
        {
            Volatile.Write(ref _callback, callback);
        }

        return status;
    }

    /// <summary>Removes a callback.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="callback">The callback.</param>
    /// <returns>The native status, which is a failure for a callback that is not registered.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int Unregister(IntPtr self, IntPtr callback) => Interlocked.CompareExchange(ref _callback, IntPtr.Zero, callback) == callback ? 0 : NotFound;

    /// <summary>Counts the devices.</summary>
    /// <param name="self">The device list.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    private int Count(IntPtr self, uint* result)
    {
        *result = (uint)Devices.Count;
        return GetStatus(nameof(IMMDeviceCollection.GetCount));
    }

    /// <summary>Gets a device of the list.</summary>
    /// <param name="self">The device list.</param>
    /// <param name="index">The position.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int Item(IntPtr self, uint index, IntPtr* result) => Return(nameof(IMMDeviceCollection.Item), Devices[(int)index], result);

    /// <summary>Returns a device unless the method fails.</summary>
    /// <param name="method">The name of the method.</param>
    /// <param name="device">The device, or null when there is none.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int Return(string method, AudioEndpointStub? device, IntPtr* result)
    {
        var status = GetStatus(method);
        if (status != 0 || device is null)
        {
            return status != 0 ? status : NotFound;
        }

        *result = device.AddReference();
        return 0;
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
