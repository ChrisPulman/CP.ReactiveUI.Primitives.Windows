// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>Provides explicit activation-lifetime tracking without mixing disposable implementations.</summary>
internal static class ActivationLifetimeExtensions
{
    /// <summary>Lifetime tracking for disposable resources.</summary>
    /// <param name="resource">The resource to dispose when the view deactivates.</param>
    extension(IDisposable resource)
    {
        /// <summary>Adds the resource to the current ReactiveUI activation lifetime.</summary>
        /// <param name="track">The activation resource collector.</param>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void TrackWith(Action<IDisposable> track) => track(resource);
    }
}
