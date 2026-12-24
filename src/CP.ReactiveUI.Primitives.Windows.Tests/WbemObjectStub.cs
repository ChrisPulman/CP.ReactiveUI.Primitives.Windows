// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.System.Variant;
using Windows.Win32.System.Wmi;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents scripted properties as a native CIM object.</summary>
internal sealed unsafe class WbemObjectStub : IDisposable
{
    /// <summary>The slots in the CIM object method table.</summary>
    private const int SlotCount = 27;

    /// <summary>The slot that writes a property.</summary>
    private const int PutSlot = 5;

    /// <summary>The slot that starts an enumeration.</summary>
    private const int BeginSlot = 8;

    /// <summary>The slot that reads the next property.</summary>
    private const int NextSlot = 9;

    /// <summary>The slot that ends an enumeration.</summary>
    private const int EndSlot = 10;

    /// <summary>The scripted properties.</summary>
    private readonly (string Name, object Value, int Type)[] _properties;

    /// <summary>The native object.</summary>
    private readonly ComObjectStub _native;

    /// <summary>The next property.</summary>
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="WbemObjectStub"/> class.</summary>
    /// <param name="properties">The property names, input values, and CIM types.</param>
    internal WbemObjectStub(params (string Name, object Value, int Type)[] properties)
    {
        _properties = properties;
        PutCall put = Put;
        BeginCall begin = Begin;
        NextCall next = Next;
        EndCall end = End;
        _native = new(typeof(IWbemClassObject).GUID, SlotCount, (PutSlot, put), (BeginSlot, begin), (NextSlot, next), (EndSlot, end));
    }

    /// <summary>Writes a property.</summary>
    /// <param name="self">The object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="flags">Reserved flags.</param>
    /// <param name="value">The value.</param>
    /// <param name="type">The CIM type, or zero to keep it.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int PutCall(IntPtr self, char* name, int flags, VARIANT* value, int type);

    /// <summary>Starts an enumeration.</summary>
    /// <param name="self">The object.</param>
    /// <param name="flags">The selected properties.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int BeginCall(IntPtr self, int flags);

    /// <summary>Reads the next property.</summary>
    /// <param name="self">The object.</param>
    /// <param name="flags">Reserved flags.</param>
    /// <param name="name">Receives the name.</param>
    /// <param name="value">Receives the value.</param>
    /// <param name="type">Receives the CIM type.</param>
    /// <param name="flavor">Receives the property origin.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int NextCall(IntPtr self, int flags, IntPtr* name, VARIANT* value, int* type, int* flavor);

    /// <summary>Ends an enumeration.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EndCall(IntPtr self);

    /// <summary>Gets the status after the last property.</summary>
    internal int FinalStatus { get; init; } = (int)WBEMSTATUS.WBEM_S_NO_MORE_DATA;

    /// <summary>Gets the status of every property write.</summary>
    internal int PutStatus { get; init; }

    /// <summary>Gets the written properties and their variant types.</summary>
    internal List<string> Writes { get; } = [];

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => _native.Pointer;

    /// <summary>Gets the number of references.</summary>
    internal int References => _native.References;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _native.Dispose();

    /// <summary>Ends the enumeration.</summary>
    /// <param name="self">The object.</param>
    /// <returns>Success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int End(IntPtr self) => 0;

    /// <summary>Records a property write.</summary>
    /// <param name="self">The object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="flags">Reserved flags.</param>
    /// <param name="value">The value.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The scripted status.</returns>
    private int Put(IntPtr self, char* name, int flags, VARIANT* value, int type)
    {
        Writes.Add($"{new string(name)}:{value->vt}:{flags}:{type}");
        return PutStatus;
    }

    /// <summary>Restarts the enumeration.</summary>
    /// <param name="self">The object.</param>
    /// <param name="flags">The selected properties.</param>
    /// <returns>Success for provider properties; otherwise, a failure.</returns>
    private int Begin(IntPtr self, int flags)
    {
        _index = 0;
        return flags == (int)WBEM_CONDITION_FLAG_TYPE.WBEM_FLAG_NONSYSTEM_ONLY ? 0 : (int)WBEMSTATUS.WBEM_E_INVALID_PARAMETER;
    }

    /// <summary>Returns the next scripted property.</summary>
    /// <param name="self">The object.</param>
    /// <param name="flags">Reserved flags.</param>
    /// <param name="name">Receives the name.</param>
    /// <param name="value">Receives the value.</param>
    /// <param name="type">Receives the CIM type.</param>
    /// <param name="flavor">Receives the property origin.</param>
    /// <returns>The native status.</returns>
    private int Next(IntPtr self, int flags, IntPtr* name, VARIANT* value, int* type, int* flavor)
    {
        if (_index == _properties.Length)
        {
            return FinalStatus;
        }

        var property = _properties[_index];
        _index++;
        *name = Marshal.StringToBSTR(property.Name);
        *value = WmiValue.Create(property.Value);
        *type = property.Type;
        return 0;
    }
}
