// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents one audio device as the native objects that Windows returns for it.</summary>
internal sealed unsafe class AudioEndpointStub : IDisposable
{
    /// <summary>The number of slots in the method table of the device.</summary>
    private const int DeviceSlots = 7;

    /// <summary>The number of slots in the method table of the endpoint.</summary>
    private const int EndpointSlots = 4;

    /// <summary>The number of slots in the method table of the property store.</summary>
    private const int PropertySlots = 8;

    /// <summary>The device.</summary>
    private readonly ComObjectStub _device;

    /// <summary>The endpoint interface of the device.</summary>
    private readonly ComObjectStub _endpoint;

    /// <summary>The properties of the device.</summary>
    private readonly ComObjectStub _properties;

    /// <summary>Initializes a new instance of the <see cref="AudioEndpointStub"/> class.</summary>
    /// <param name="id">The device identifier.</param>
    /// <param name="hasEndpoint">Whether the device has the endpoint interface, as every real device has.</param>
    internal AudioEndpointStub(string id, bool hasEndpoint = true)
    {
        Id = id;
        ActivateCall activate = Activate;
        OpenPropertiesCall openProperties = OpenProperties;
        ReadPointerCall getId = GetId;
        ReadNumberCall getState = GetState;
        ReadNumberCall getFlow = GetFlow;
        ReadPropertyCall getValue = GetValue;
        _device = new(IMMDevice.IID_Guid, DeviceSlots, (Three, activate), (Four, openProperties), (Five, getId), (Six, getState));
        _endpoint = new(IMMEndpoint.IID_Guid, EndpointSlots, (Three, getFlow));
        _properties = new(IPropertyStore.IID_Guid, PropertySlots, (Five, getValue));
        if (hasEndpoint)
        {
            _device.Expose(IMMEndpoint.IID_Guid, _endpoint);
        }
    }

    /// <summary>Activates an interface of the device.</summary>
    /// <param name="self">The device.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <param name="context">The execution context.</param>
    /// <param name="parameters">The unused parameters.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ActivateCall(IntPtr self, Guid* interfaceId, uint context, IntPtr parameters, IntPtr* result);

    /// <summary>Opens the properties.</summary>
    /// <param name="self">The device.</param>
    /// <param name="access">The access mode.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int OpenPropertiesCall(IntPtr self, uint access, IntPtr* result);

    /// <summary>Reads a pointer.</summary>
    /// <param name="self">The object.</param>
    /// <param name="result">Receives the pointer.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadPointerCall(IntPtr self, IntPtr* result);

    /// <summary>Reads a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadNumberCall(IntPtr self, int* result);

    /// <summary>Reads a property.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadPropertyCall(IntPtr self, PROPERTYKEY* key, PROPVARIANT* value);

    /// <summary>Gets the device identifier.</summary>
    internal string Id { get; }

    /// <summary>Gets or sets the state of the device.</summary>
    internal AudioDeviceStates State { get; set; } = AudioDeviceStates.Active;

    /// <summary>Gets or sets the direction of the device.</summary>
    internal AudioDeviceKind Kind { get; set; }

    /// <summary>Gets the text and number properties. A property with a null value is a text without memory.</summary>
    internal Dictionary<(Guid Set, uint Number), object?> Properties { get; } = [];

    /// <summary>Gets the interfaces that the device activates.</summary>
    internal Dictionary<Guid, ComObjectStub> Services { get; } = [];

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets a value indicating whether every reference that the code under test got is released.</summary>
    internal bool IsReleased => _device.References == 1
        && _endpoint.References == 1
        && _properties.References == 1
        && Array.TrueForAll([.. Services.Values], static service => service.References == 1);

    /// <inheritdoc />
    public void Dispose()
    {
        _device.Dispose();
        _endpoint.Dispose();
        _properties.Dispose();
    }

    /// <summary>Sets a property.</summary>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>This device.</returns>
    internal AudioEndpointStub With(PROPERTYKEY key, object? value)
    {
        Properties[(key.fmtid, key.pid)] = value;
        return this;
    }

    /// <summary>Hands out a reference to the device.</summary>
    /// <returns>The reference.</returns>
    internal IntPtr AddReference()
    {
        _ = Marshal.AddRef(_device.Pointer);
        return _device.Pointer;
    }

    /// <summary>Activates an interface.</summary>
    /// <param name="self">The device.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <param name="context">The execution context.</param>
    /// <param name="parameters">The unused parameters.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int Activate(IntPtr self, Guid* interfaceId, uint context, IntPtr parameters, IntPtr* result)
    {
        var status = GetStatus(nameof(Activate));
        if (status != 0)
        {
            return status;
        }

        *result = Services[*interfaceId].Pointer;
        _ = Marshal.AddRef(*result);
        return 0;
    }

    /// <summary>Opens the properties.</summary>
    /// <param name="self">The device.</param>
    /// <param name="access">The access mode.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int OpenProperties(IntPtr self, uint access, IntPtr* result)
    {
        var status = GetStatus(nameof(IMMDevice.OpenPropertyStore));
        if (status == 0)
        {
            *result = _properties.Pointer;
            _ = Marshal.AddRef(_properties.Pointer);
        }

        return status;
    }

    /// <summary>Reads the identifier.</summary>
    /// <param name="self">The device.</param>
    /// <param name="result">Receives the text, which the caller frees.</param>
    /// <returns>The native status.</returns>
    private int GetId(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(IMMDevice.GetId));
        *result = status == 0 ? Marshal.StringToCoTaskMemUni(Id) : IntPtr.Zero;
        return status;
    }

    /// <summary>Reads the state.</summary>
    /// <param name="self">The device.</param>
    /// <param name="result">Receives the state.</param>
    /// <returns>The native status.</returns>
    private int GetState(IntPtr self, int* result)
    {
        *result = (int)State;
        return GetStatus(nameof(IMMDevice.GetState));
    }

    /// <summary>Reads the direction.</summary>
    /// <param name="self">The endpoint.</param>
    /// <param name="result">Receives the direction.</param>
    /// <returns>The native status.</returns>
    private int GetFlow(IntPtr self, int* result)
    {
        *result = (int)Kind;
        return GetStatus(nameof(IMMEndpoint.GetDataFlow));
    }

    /// <summary>Reads a property.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The native status.</returns>
    private int GetValue(IntPtr self, PROPERTYKEY* key, PROPVARIANT* value)
    {
        *value = default;
        if (Properties.TryGetValue((key->fmtid, key->pid), out var property))
        {
            if (property is uint number)
            {
                value->Anonymous.Anonymous.vt = VARENUM.VT_UI4;
                value->Anonymous.Anonymous.Anonymous.ulVal = number;
            }
            else
            {
                value->Anonymous.Anonymous.vt = VARENUM.VT_LPWSTR;
                value->Anonymous.Anonymous.Anonymous.pwszVal = (char*)Marshal.StringToCoTaskMemUni((string?)property);
            }
        }

        return GetStatus(nameof(IPropertyStore.GetValue));
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
