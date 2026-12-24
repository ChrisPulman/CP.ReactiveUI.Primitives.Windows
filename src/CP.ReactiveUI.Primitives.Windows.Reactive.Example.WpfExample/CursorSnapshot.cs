// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Result returned by the local cursor visual helper.</summary>
[System.Diagnostics.DebuggerDisplay("{Description,nq}")]
public sealed class CursorSnapshot
{
    /// <summary>Gets or sets the WPF cursor image.</summary>
    public ImageSource Image { get; set; }

    /// <summary>Gets or sets cursor metadata.</summary>
    public string Description { get; set; }
}
