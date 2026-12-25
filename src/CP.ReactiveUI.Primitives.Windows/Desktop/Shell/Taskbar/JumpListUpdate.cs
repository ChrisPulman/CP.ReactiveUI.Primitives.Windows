// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Reports the result of an update of a jump list.</summary>
[System.Diagnostics.DebuggerDisplay("Removed: {RemovedItems.Count}, categories shown: {AreCategoriesShown}")]
public sealed class JumpListUpdate
{
    /// <summary>Initializes a new instance of the <see cref="JumpListUpdate" /> class.</summary>
    /// <param name="removedItems">The items that the user removed.</param>
    /// <param name="areCategoriesShown">Whether Windows accepted all categories and the documents.</param>
    internal JumpListUpdate(IReadOnlyList<JumpListItem> removedItems, bool areCategoriesShown)
    {
        RemovedItems = removedItems;
        AreCategoriesShown = areCategoriesShown;
    }

    /// <summary>
    /// Gets the items of the content that the user removed from the list since the last update. The new list does not have them. Forget
    /// them until the user opens them again, because Windows reports each removal only once.
    /// </summary>
    public IReadOnlyList<JumpListItem> RemovedItems { get; }

    /// <summary>
    /// Gets a value indicating whether Windows accepted all categories and the documents. The privacy settings of the user can prevent it.
    /// Windows shows only as many items as fit, and it does not report that it hides the documents, so <see langword="true" /> does not mean
    /// that the user sees everything.
    /// </summary>
    public bool AreCategoriesShown { get; }
}
