// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Display topology item projected from the local Core display primitive.</summary>
[System.Diagnostics.DebuggerDisplay("{Name,nq}: {Role,nq}")]
public sealed class DisplaySnapshot
{
    /// <summary>Initializes a new instance of the <see cref="DisplaySnapshot"/> class.</summary>
    /// <param name="name">Display device name.</param>
    /// <param name="bounds">Display and working-area description.</param>
    /// <param name="role">Primary or secondary role.</param>
    public DisplaySnapshot(string name, string bounds, string role)
    {
        Name = name;
        Bounds = bounds;
        Role = role;
    }

    /// <summary>Gets the display device name.</summary>
    public string Name { get; }

    /// <summary>Gets the formatted display bounds.</summary>
    public string Bounds { get; }

    /// <summary>Gets the display role.</summary>
    public string Role { get; }
}
