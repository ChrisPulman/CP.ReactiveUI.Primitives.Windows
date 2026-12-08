// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif
/// <summary>Extension methods for bitmap icon handles.</summary>
public static class BitmapIconExtensions
{
    /// <summary>Provides extension members for the target instance.</summary>
    /// <param name="bitmap">The extended instance.</param>
    extension(Bitmap bitmap)
    {
        /// <summary>Gets a new owning icon handle for the bitmap that the caller must dispose.</summary>
        public SafeIconHandle SafeIconHandle => bitmap.CreateSafeIconHandle();

        /// <summary>Creates an owning icon handle that the caller must dispose.</summary>
        /// <returns>A newly created icon handle.</returns>
        public SafeIconHandle CreateSafeIconHandle() => new(bitmap);
    }
}
