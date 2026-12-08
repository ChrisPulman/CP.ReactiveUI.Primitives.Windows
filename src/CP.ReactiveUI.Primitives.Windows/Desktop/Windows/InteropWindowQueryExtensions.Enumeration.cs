// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif
/// <summary>Query for native windows.</summary>
/// <remarks>Window enumeration follows native Z order.</remarks>
public static partial class InteropWindowQueryExtensions
{
    /// <summary>Provides window enumeration starting at a parent window.</summary>
    /// <param name="parent">The parent whose children to enumerate, or null for top-level windows.</param>
    extension(IInteropWindow parent)
    {
        /// <summary>Enumerates windows in their top-to-bottom order.</summary>
        /// <returns>The windows in Z order.</returns>
        public IEnumerable<IInteropWindow> GetTopWindows()
        {
            var windowPtr = parent is null
                ? User32Api.GetTopWindow(IntPtr.Zero)
                : User32Api.GetWindow(parent.Handle, GetWindowCommands.GW_CHILD);
            while (windowPtr != IntPtr.Zero)
            {
                yield return InteropWindowFactory.CreateFor(windowPtr);
                windowPtr = User32Api.GetWindow(windowPtr, GetWindowCommands.GW_HWNDNEXT);
            }
        }
    }
}
