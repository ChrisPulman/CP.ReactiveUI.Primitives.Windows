// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif

/// <summary>Selects the image that Windows returns for a file.</summary>
public enum FileImageKind
{
    /// <summary>The preview of the content, or the icon when there is no preview.</summary>
    ThumbnailOrIcon = 0,

    /// <summary>Only the preview of the content.</summary>
    Thumbnail = 1,

    /// <summary>Only the icon.</summary>
    Icon = 2,
}
