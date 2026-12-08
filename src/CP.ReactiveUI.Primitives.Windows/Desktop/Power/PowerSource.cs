// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>The source supplying system power.</summary>
public enum PowerSource
{
    /// <summary>Utility power.</summary>
    Ac = 0,
    /// <summary>Battery power.</summary>
    Dc = 1,
    /// <summary>A short-term source such as a UPS.</summary>
    ShortTerm = 2,
}
