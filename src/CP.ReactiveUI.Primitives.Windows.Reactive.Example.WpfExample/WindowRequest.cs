// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>What the user requests for the laboratory window from outside of it.</summary>
public enum WindowRequest
{
    /// <summary>Brings the window to the front.</summary>
    Show = 0,

    /// <summary>Closes the window, which ends the application.</summary>
    Close = 1,
}
