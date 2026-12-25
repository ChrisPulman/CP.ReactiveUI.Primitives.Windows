// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Selects what the user sees and hears when the Recycle Bin is emptied. The values are the native <c>SHERB</c> flags.</summary>
[Flags]
public enum RecycleBinEmptyOptions
{
    /// <summary>Ask the user, show the progress and play the sound.</summary>
    None = 0,

    /// <summary>Do not ask.</summary>
    NoConfirmation = 1 << 0,

    /// <summary>Do not show the progress.</summary>
    NoProgress = 1 << 1,

    /// <summary>Do not play the sound.</summary>
    NoSound = 1 << 2,

    /// <summary>Do not ask, show or play anything.</summary>
    Silent = NoConfirmation | NoProgress | NoSound,
}
