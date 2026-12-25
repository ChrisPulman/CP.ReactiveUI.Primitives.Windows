// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns a handle of the service control manager or of a service.</summary>
internal sealed class ServiceControlHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="ServiceControlHandle"/> class.</summary>
    public ServiceControlHandle()
        : base(true)
    {
    }

    /// <summary>Closes the handle.</summary>
    /// <returns><see langword="true"/> when Windows closed the handle.</returns>
    protected override bool ReleaseHandle() => ServiceNativeMethods.NativeMethods.CloseServiceHandle(handle);
}
