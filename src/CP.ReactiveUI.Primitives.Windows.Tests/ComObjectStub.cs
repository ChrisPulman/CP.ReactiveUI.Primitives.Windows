// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents managed delegates as one native COM object and counts its references.</summary>
internal sealed unsafe class ComObjectStub : IDisposable
{
    /// <summary>The number of methods that every COM object has.</summary>
    private const int UnknownSlots = 3;

    /// <summary>The status for an unsupported interface.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The identifier of the base COM interface.</summary>
    private static readonly Guid UnknownId = new("00000000-0000-0000-C000-000000000046");

    /// <summary>The interface that the object implements.</summary>
    private readonly Guid _interfaceId;

    /// <summary>Keeps the native entry points alive.</summary>
    private readonly Delegate[] _methods;

    /// <summary>The objects for the other interfaces.</summary>
    private readonly Dictionary<Guid, ComObjectStub> _exposed = [];

    /// <summary>The native memory, which starts with a pointer to the method table behind it.</summary>
    private readonly IntPtr* _memory;

    /// <summary>Initializes a new instance of the <see cref="ComObjectStub"/> class.</summary>
    /// <param name="interfaceId">The implemented interface.</param>
    /// <param name="slotCount">The number of slots in the method table.</param>
    /// <param name="methods">The implemented methods and their slots.</param>
    internal ComObjectStub(Guid interfaceId, int slotCount, params (int Slot, Delegate Method)[] methods)
    {
        _interfaceId = interfaceId;
        QueryInterfaceCall query = QueryInterface;
        ReferenceCall add = AddReference;
        ReferenceCall release = ReleaseReference;
        _methods = new Delegate[UnknownSlots + methods.Length];
        _methods[0] = query;
        _methods[1] = add;
        _methods[UnknownSlots - 1] = release;
        for (var index = 0; index < methods.Length; index++)
        {
            _methods[UnknownSlots + index] = methods[index].Method;
        }

        _memory = (IntPtr*)Marshal.AllocHGlobal((slotCount + 1) * sizeof(IntPtr));
        new Span<IntPtr>(_memory, slotCount + 1).Clear();
        _memory[0] = (IntPtr)(_memory + 1);
        for (var index = 0; index < _methods.Length; index++)
        {
            var slot = index < UnknownSlots ? index : methods[index - UnknownSlots].Slot;
            _memory[slot + 1] = Marshal.GetFunctionPointerForDelegate(_methods[index]);
        }
    }

    /// <summary>Requests an interface.</summary>
    /// <param name="self">The object.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int QueryInterfaceCall(IntPtr self, Guid* interfaceId, IntPtr* result);

    /// <summary>Changes the reference count.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The new count.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint ReferenceCall(IntPtr self);

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => new(_memory);

    /// <summary>Gets the number of references, which starts with the one that the code under test owns.</summary>
    internal int References { get; private set; } = 1;

    /// <inheritdoc />
    public void Dispose()
    {
        Marshal.FreeHGlobal(Pointer);
        GC.KeepAlive(_methods);
    }

    /// <summary>Returns another stub for one more interface. Each request adds a reference to the other stub.</summary>
    /// <param name="interfaceId">The interface.</param>
    /// <param name="other">The stub that implements the interface. The caller disposes both stubs.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Expose(Guid interfaceId, ComObjectStub other) => _exposed[interfaceId] = other;

    /// <summary>Returns the object for the interfaces that it implements.</summary>
    /// <param name="self">The object.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int QueryInterface(IntPtr self, Guid* interfaceId, IntPtr* result)
    {
        if (_exposed.TryGetValue(*interfaceId, out var other))
        {
            other.References++;
            *result = other.Pointer;
            return 0;
        }

        if (*interfaceId != _interfaceId && *interfaceId != UnknownId)
        {
            *result = IntPtr.Zero;
            return NoInterface;
        }

        References++;
        *result = self;
        return 0;
    }

    /// <summary>Adds a reference.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The new count.</returns>
    private uint AddReference(IntPtr self)
    {
        References++;
        return checked((uint)References);
    }

    /// <summary>Releases a reference. The memory stays valid until the test disposes this stub.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The new count.</returns>
    private uint ReleaseReference(IntPtr self)
    {
        References--;
        return checked((uint)References);
    }
}
