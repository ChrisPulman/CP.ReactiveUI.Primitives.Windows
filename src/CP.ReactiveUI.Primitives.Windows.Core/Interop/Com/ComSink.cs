// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if NET
using System.Runtime.InteropServices.Marshalling;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Interop.Com;

/// <summary>Keeps a managed object alive as a COM interface that Windows calls. Dispose it after the callback is unregistered.</summary>
internal sealed class ComSink : IDisposable
{
    /// <summary>The managed object, which must outlive the registration.</summary>
    private readonly object _instance;

    /// <summary>Releases the reference of the interface pointer once.</summary>
    private readonly IDisposable _reference;

    /// <summary>Initializes a new instance of the <see cref="ComSink"/> class.</summary>
    /// <param name="instance">The object that implements the interface.</param>
    /// <param name="interfaceIdentifier">The interface that Windows calls.</param>
    internal ComSink(object instance, Guid interfaceIdentifier)
    {
        _instance = instance;
#if NET
        var unknown = new StrategyBasedComWrappers().GetOrCreateComInterfaceForObject(instance, CreateComInterfaceFlags.None);
        var status = Marshal.QueryInterface(unknown, in interfaceIdentifier, out var pointer);
#else
        var unknown = Marshal.GetIUnknownForObject(instance);
        var status = Marshal.QueryInterface(unknown, ref interfaceIdentifier, out var pointer);
#endif
        _ = Marshal.Release(unknown);
        Marshal.ThrowExceptionForHR(status);
        Pointer = pointer;
        _reference = Scope.Create(pointer, static value => _ = Marshal.Release(value));
    }

    /// <summary>Gets the interface pointer. It is valid until this object is disposed.</summary>
    internal IntPtr Pointer { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _reference.Dispose();
        GC.KeepAlive(_instance);
    }
}
