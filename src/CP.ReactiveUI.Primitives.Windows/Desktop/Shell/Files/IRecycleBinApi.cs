// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>The native functions for the Recycle Bin.</summary>
internal interface IRecycleBinApi
{
    /// <summary>Gets a value indicating whether a user can answer a question of this process.</summary>
    bool IsInteractive { get; }

    /// <summary>Reads the content of the Recycle Bin.</summary>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <param name="record">The structure of <see cref="RecycleBinRecord"/>.</param>
    /// <returns>The native result.</returns>
    int Query(string? rootPath, byte[] record);

    /// <summary>Deletes everything in the Recycle Bin.</summary>
    /// <param name="ownerHandle">The window that owns the dialogs, or zero.</param>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <param name="flags">The native flags.</param>
    /// <returns>The native result.</returns>
    int Empty(IntPtr ownerHandle, string? rootPath, uint flags);
}
