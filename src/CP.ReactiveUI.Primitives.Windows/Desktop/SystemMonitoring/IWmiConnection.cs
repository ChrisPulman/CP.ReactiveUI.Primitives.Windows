// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>A connection to one local WMI namespace, used on the thread that opened it.</summary>
internal interface IWmiConnection : IDisposable
{
    /// <summary>Submits a read-only instance query without waiting for its rows.</summary>
    /// <param name="wql">The SELECT query.</param>
    /// <returns>The reader that owns the running query.</returns>
    IWmiReader ExecuteQuery(string wql);

    /// <summary>Registers an event query.</summary>
    /// <param name="wql">The event SELECT query.</param>
    /// <returns>The reader that owns the event registration.</returns>
    IWmiReader ExecuteNotificationQuery(string wql);

    /// <summary>Invokes a provider method and waits for its output parameters.</summary>
    /// <param name="objectPath">The relative class or instance path.</param>
    /// <param name="method">The provider method.</param>
    /// <param name="arguments">The input parameters, or an empty map when the method takes none.</param>
    /// <param name="timeout">The longest time to wait for the method.</param>
    /// <returns>The output parameters, which are empty for a method that returns nothing.</returns>
    WmiRow InvokeMethod(string objectPath, string method, IReadOnlyDictionary<string, object> arguments, TimeSpan timeout);
}
