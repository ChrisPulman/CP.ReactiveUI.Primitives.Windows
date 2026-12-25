// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Describes an own category of a jump list, for example the projects of an application. The user can pin and remove its items.
/// Windows supports only items with arguments in a category, because the user cannot pin or remove the other ones.
/// </summary>
[System.Diagnostics.DebuggerDisplay("{Title}: {Items.Count}")]
public sealed class JumpListCategory
{
    /// <summary>Initializes a new instance of the <see cref="JumpListCategory" /> class.</summary>
    /// <param name="title">The title, which no other category of the jump list has.</param>
    /// <param name="items">The items from top to bottom. The category copies the list.</param>
    /// <exception cref="ArgumentNullException">A parameter is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="title"/> is empty, or <paramref name="items"/> has a null item, an item without arguments, or <see cref="JumpListItem.Separator"/>.
    /// </exception>
    public JumpListCategory(string title, IReadOnlyList<JumpListItem> items)
    {
        Throw.IfNullOrEmpty(title, nameof(title));
        Throw.IfNull(items, nameof(items));
        JumpListItem[] copy = [.. items];

        // A separator has no arguments either.
        if (Array.Exists(copy, static item => item is null || item.Arguments.Length == 0))
        {
            throw new ArgumentException("Each item of a category needs arguments. A separator is valid only between tasks.", nameof(items));
        }

        Title = title;
        Items = copy;
    }

    /// <summary>Gets the title.</summary>
    public string Title { get; }

    /// <summary>Gets the items.</summary>
    public IReadOnlyList<JumpListItem> Items { get; }
}
