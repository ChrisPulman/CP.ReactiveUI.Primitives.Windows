// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel;

/// <summary>Groups the Restart Manager entry points that take or return marshalled values.</summary>
internal sealed class RestartManagerNativeOperations
{
    /// <summary>Gets the operation that registers resources with a session.</summary>
    internal RegisterResourcesOperation RegisterResources { get; init; }

    /// <summary>Gets the operation that lists the applications that use registered resources.</summary>
    internal GetListOperation GetList { get; init; }

    /// <summary>Gets the operation that shuts down affected applications and reports progress to a native callback.</summary>
    internal Func<int, RmShutdownType, IntPtr, int> Shutdown { get; init; }

    /// <summary>Gets the operation that restarts affected applications and reports progress to a native callback.</summary>
    internal Func<int, int, IntPtr, int> Restart { get; init; }

    /// <summary>Gets the operation that joins a session by its key.</summary>
    internal JoinSessionOperation JoinSession { get; init; }

    /// <summary>Gets the operation that cancels the running shutdown or restart of a session.</summary>
    internal Func<int, int> CancelCurrentTask { get; init; }
}
