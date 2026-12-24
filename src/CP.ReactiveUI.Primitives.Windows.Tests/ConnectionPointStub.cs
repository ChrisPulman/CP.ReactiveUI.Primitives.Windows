// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.System.Com;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents a native connection point, which holds one callback.</summary>
internal sealed unsafe class ConnectionPointStub : IDisposable
{
    /// <summary>The number of slots in the method table.</summary>
    private const int Slots = 8;

    /// <summary>The registration number.</summary>
    private const uint ExpectedCookie = 42;

    /// <summary>The status for an unknown registration number.</summary>
    private const int NoConnection = unchecked((int)0x80040200);

    /// <summary>The interface of the callback.</summary>
    private readonly Guid _interfaceId;

    /// <summary>Initializes a new instance of the <see cref="ConnectionPointStub"/> class.</summary>
    /// <param name="interfaceId">The interface of the callback.</param>
    internal ConnectionPointStub(Guid interfaceId)
    {
        _interfaceId = interfaceId;
        AdviseCall advise = Advise;
        UnadviseCall unadvise = Unadvise;
        Object = new(IConnectionPoint.IID_Guid, Slots, (Five, advise), (Six, unadvise));
    }

    /// <summary>Registers a callback.</summary>
    /// <param name="self">The connection point.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="cookie">Receives the registration number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int AdviseCall(IntPtr self, IntPtr callback, uint* cookie);

    /// <summary>Removes a callback.</summary>
    /// <param name="self">The connection point.</param>
    /// <param name="cookie">The registration number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int UnadviseCall(IntPtr self, uint cookie);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets or sets the status of a registration.</summary>
    internal int Status { get; set; }

    /// <summary>Gets the registered callback, or zero.</summary>
    internal IntPtr Callback { get; private set; }

    /// <summary>Gets a value indicating whether the callback and all references are released.</summary>
    internal bool IsReleased => Callback == IntPtr.Zero && Object.References == 1;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Object.Dispose();

    /// <summary>Registers a callback, which must have the interface of the events.</summary>
    /// <param name="self">The connection point.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="cookie">Receives the registration number.</param>
    /// <returns>The native status.</returns>
    private int Advise(IntPtr self, IntPtr callback, uint* cookie)
    {
        if (Status != 0)
        {
            return Status;
        }

        var interfaceId = _interfaceId;
#if NETFRAMEWORK
        var status = Marshal.QueryInterface(callback, ref interfaceId, out var reference);
#else
        var status = Marshal.QueryInterface(callback, in interfaceId, out var reference);
#endif
        Callback = reference;
        *cookie = ExpectedCookie;
        return status;
    }

    /// <summary>Removes the callback.</summary>
    /// <param name="self">The connection point.</param>
    /// <param name="cookie">The registration number.</param>
    /// <returns>The native status.</returns>
    private int Unadvise(IntPtr self, uint cookie)
    {
        if (cookie != ExpectedCookie)
        {
            return NoConnection;
        }

        _ = Marshal.Release(Callback);
        Callback = IntPtr.Zero;
        return 0;
    }
}
