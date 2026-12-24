// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Reports that a printer changed.</summary>
internal interface IPrinterNotification : IDisposable
{
    /// <summary>Gets the handle that is signaled after a change.</summary>
    WaitHandle Changed { get; }

    /// <summary>Prepares for the next change.</summary>
    void Reset();
}
