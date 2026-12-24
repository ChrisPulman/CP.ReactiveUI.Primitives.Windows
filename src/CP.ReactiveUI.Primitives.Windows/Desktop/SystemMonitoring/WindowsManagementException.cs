// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reports a WMI provider failure. <see cref="Exception.HResult"/> holds the native status.</summary>
[System.Diagnostics.DebuggerDisplay("WindowsManagementException: {Message}")]
public sealed class WindowsManagementException : ExternalException
{
    /// <summary>Initializes a new instance of the <see cref="WindowsManagementException"/> class.</summary>
    public WindowsManagementException() { }

    /// <summary>Initializes a new instance of the <see cref="WindowsManagementException"/> class.</summary>
    /// <param name="message">The failure description.</param>
    public WindowsManagementException(string? message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="WindowsManagementException"/> class.</summary>
    /// <param name="message">The failure description.</param>
    /// <param name="innerException">The cause.</param>
    public WindowsManagementException(string? message, Exception? innerException)
        : base(message, innerException) { }

    /// <summary>Initializes a new instance of the <see cref="WindowsManagementException"/> class.</summary>
    /// <param name="message">The failure description.</param>
    /// <param name="errorCode">The native status, such as 0x80041010 for an unknown class.</param>
    public WindowsManagementException(string? message, int errorCode)
        : base(message, errorCode) { }

    /// <summary>Gets the provider availability that the native status describes.</summary>
    public WmiQueryStatus Status => WmiError.MapStatus(HResult);
}
