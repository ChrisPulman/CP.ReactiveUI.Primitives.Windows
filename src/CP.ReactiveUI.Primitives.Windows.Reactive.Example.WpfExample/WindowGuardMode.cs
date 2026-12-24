// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Controls the activation-scoped guard installed on the laboratory window.</summary>
public enum WindowGuardMode
{
    /// <summary>Allows normal interactive movement and resizing.</summary>
    None = 0,

    /// <summary>Blocks interactive movement only.</summary>
    Move = 1,

    /// <summary>Blocks interactive movement and resizing.</summary>
    MoveAndResize = 2,
}
