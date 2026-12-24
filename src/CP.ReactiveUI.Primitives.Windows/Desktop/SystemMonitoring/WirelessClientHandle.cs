// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns one connection to the Wi-Fi service.</summary>
internal sealed unsafe class WirelessClientHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The Wi-Fi functions.</summary>
    private readonly IWirelessApi _api;

    /// <summary>Initializes a new instance of the <see cref="WirelessClientHandle"/> class.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <param name="client">The open connection.</param>
    private WirelessClientHandle(IWirelessApi api, IntPtr client)
        : base(ownsHandle: true)
    {
        _api = api;
        SetHandle(client);
    }

    /// <summary>Connects to the Wi-Fi service.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <returns>The connection.</returns>
    /// <exception cref="NotSupportedException">This installation of Windows has no Wi-Fi service, or it does not run.</exception>
    internal static WirelessClientHandle Open(IWirelessApi api)
    {
        IntPtr client;
        try
        {
            WirelessError.Check(api.Open(&client));
        }
        catch (DllNotFoundException exception)
        {
            throw new NotSupportedException(exception.Message, exception);
        }

        return new(api, client);
    }

    /// <summary>Runs an operation while the connection stays open.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="operation">The operation, which gets the native handle.</param>
    /// <returns>The result.</returns>
    internal T Use<T>(Func<IntPtr, T> operation)
    {
        var isAdded = false;
        try
        {
            DangerousAddRef(ref isAdded);
            return operation(handle);
        }
        finally
        {
            if (isAdded)
            {
                DangerousRelease();
            }
        }
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override bool ReleaseHandle() => _api.Close(handle) == 0;
}
