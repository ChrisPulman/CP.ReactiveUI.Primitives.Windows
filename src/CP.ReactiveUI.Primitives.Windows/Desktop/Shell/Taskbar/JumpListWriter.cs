// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;
using Windows.Win32.UI.Shell.PropertiesSystem;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Builds jump lists in a single-threaded apartment.</summary>
internal static unsafe class JumpListWriter
{
    /// <summary>The native status for an application without a jump list.</summary>
    private const int NoList = unchecked((int)0x80070002);

    /// <summary>The number of characters of the longest path and of the longest arguments. Windows cuts a longer text without an error.</summary>
    private const int BufferLength = 32_768;

    /// <summary>Requests the path of a link as it was set (SLGP_RAWPATH).</summary>
    private const uint UnresolvedPath = 4;

    /// <summary>Replaces a jump list. When an exception interrupts the update, the earlier list stays.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="applicationId">The ID of the application, or null when it has none.</param>
    /// <param name="content">The content.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static JumpListUpdate Update(IJumpListApi api, string? applicationId, JumpListContent content) => ComApartment.Run(ApartmentState.STA, () =>
    {
        NativeError.ThrowIfFailed(api.CreateList(out var list));
        try
        {
            // Windows accepts the ID only before the start of the list.
            if (applicationId is not null)
            {
                NativeError.ThrowIfFailed(list->SetAppID(applicationId));
            }

            NativeError.ThrowIfFailed(list->BeginList<IObjectArray>(out _, out var removedLinks));
            var update = AppendCategories(api, list, content, TakeLinks(removedLinks));
            if (content.Tasks.Count != 0)
            {
                NativeError.ThrowIfFailed(Append(api, list, content.Tasks, category: null));
            }

            NativeError.ThrowIfFailed(list->CommitList());
            return update;
        }
        catch
        {
            _ = list->AbortList();
            throw;
        }
        finally
        {
            _ = list->Release();
        }
    });

    /// <summary>Deletes a jump list.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="applicationId">The ID of the application, or null when it has none.</param>
    internal static void Delete(IJumpListApi api, string? applicationId)
    {
        var status = ComApartment.Run(ApartmentState.STA, () =>
        {
            NativeError.ThrowIfFailed(api.CreateList(out var list));
            try
            {
                return list->DeleteList(applicationId!);
            }
            finally
            {
                _ = list->Release();
            }
        });
        if (status.Value != NoList)
        {
            NativeError.ThrowIfFailed(status);
        }
    }

    /// <summary>Creates a collection with a link for each item.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="items">The items.</param>
    /// <returns>The collection, which the caller releases.</returns>
    internal static IObjectArray* CreateLinks(IJumpListApi api, IList<JumpListItem> items)
    {
        NativeError.ThrowIfFailed(api.CreateCollection(out var collection));
        try
        {
            foreach (var item in items)
            {
                AddLink(api, collection, item);
            }

            // A collection is also an array.
            return (IObjectArray*)collection;
        }
        catch
        {
            _ = collection->Release();
            throw;
        }
    }

    /// <summary>Reads the links that the user removed, and releases their collection.</summary>
    /// <param name="removedLinks">The collection.</param>
    /// <returns>The paths and the arguments of the links.</returns>
    internal static List<(string Path, string Arguments)> TakeLinks(IObjectArray* removedLinks)
    {
        List<(string Path, string Arguments)> links = [];
        var buffer = new char[BufferLength];
        _ = removedLinks->GetCount(out var count);
        for (var index = 0U; index < count; index++)
        {
            // The user can also remove a document, which is not a link.
            if (removedLinks->GetAt<IShellLinkW>(index, out var link).Failed)
            {
                continue;
            }

            WIN32_FIND_DATAW file = default;
            buffer[0] = '\0';
            _ = link->GetPath(buffer, ref file, UnresolvedPath);
            var path = GetText(buffer);
            buffer[0] = '\0';
            _ = link->GetArguments(buffer);
            links.Add((path, GetText(buffer)));
            _ = link->Release();
        }

        _ = removedLinks->Release();
        return links;
    }

    /// <summary>Gets the text up to the null character at its end.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The text with the values of environment variables, because Windows can store a path with them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetText(char[] buffer) => Environment.ExpandEnvironmentVariables(new(buffer, 0, Array.IndexOf(buffer, '\0')));

    /// <summary>Appends the categories without the removed items, and the documents. Windows can refuse them, which does not stop the update.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="list">The jump list.</param>
    /// <param name="content">The content.</param>
    /// <param name="removedLinks">The links that the user removed. Windows refuses a category that has one of them.</param>
    /// <returns>The result.</returns>
    private static JumpListUpdate AppendCategories(
        IJumpListApi api,
        ICustomDestinationList* list,
        JumpListContent content,
        List<(string Path, string Arguments)> removedLinks)
    {
        List<JumpListItem> removedItems = [];
        var areAccepted = true;
        foreach (var category in content.Categories)
        {
            List<JumpListItem> items = [];
            foreach (var item in category.Items)
            {
                (IsRemoved(item, removedLinks) ? removedItems : items).Add(item);
            }

            if (items.Count != 0)
            {
                areAccepted &= Append(api, list, items, category.Title).Succeeded;
            }
        }

        if (content.Documents != JumpListDocuments.None)
        {
            areAccepted &= list->AppendKnownCategory((KNOWNDESTCATEGORY)(int)content.Documents).Succeeded;
        }

        return new(removedItems, areAccepted);
    }

    /// <summary>Determines whether the user removed an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="removedLinks">The links that the user removed.</param>
    /// <returns><see langword="true" /> when one of the links starts the same program with the same arguments.</returns>
    private static bool IsRemoved(JumpListItem item, List<(string Path, string Arguments)> removedLinks)
    {
        var path = Environment.ExpandEnvironmentVariables(item.ApplicationPath);
        var arguments = Environment.ExpandEnvironmentVariables(item.Arguments);
        return removedLinks.Exists(link => string.Equals(link.Path, path, StringComparison.OrdinalIgnoreCase) && link.Arguments == arguments);
    }

    /// <summary>Appends items as a category or as the tasks.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="list">The jump list.</param>
    /// <param name="items">The items.</param>
    /// <param name="category">The title of the category, or null for the tasks.</param>
    /// <returns>The native status.</returns>
    private static HRESULT Append(IJumpListApi api, ICustomDestinationList* list, IList<JumpListItem> items, string? category)
    {
        var links = CreateLinks(api, items);
        var status = category is null ? list->AddUserTasks(links) : list->AppendCategory(category, links);
        _ = links->Release();
        return status;
    }

    /// <summary>Adds the link for an item to a collection.</summary>
    /// <param name="api">Calls Windows.</param>
    /// <param name="collection">The collection.</param>
    /// <param name="item">The item.</param>
    private static void AddLink(IJumpListApi api, IObjectCollection* collection, JumpListItem item)
    {
        NativeError.ThrowIfFailed(api.CreateLink(out var link));
        try
        {
            if (!item.IsSeparator)
            {
                NativeError.ThrowIfFailed(link->SetPath(item.ApplicationPath));
                NativeError.ThrowIfFailed(link->SetArguments(item.Arguments));
                NativeError.ThrowIfFailed(link->SetDescription(item.Description));
                NativeError.ThrowIfFailed(link->SetWorkingDirectory(item.WorkingDirectory));
                NativeError.ThrowIfFailed(link->SetIconLocation(item.IconPath.Length == 0 ? item.ApplicationPath : item.IconPath, item.IconIndex));
            }

            SetTitle(link, item);
            NativeError.ThrowIfFailed(collection->AddObject((IUnknown*)link));
        }
        finally
        {
            _ = link->Release();
        }
    }

    /// <summary>Sets the title of a link, or marks the link as a separator.</summary>
    /// <param name="link">The link.</param>
    /// <param name="item">The item.</param>
    private static void SetTitle(IShellLinkW* link, JumpListItem item)
    {
        NativeError.ThrowIfFailed(link->QueryInterface<IPropertyStore>(out var store));
        try
        {
            if (item.IsSeparator)
            {
                PropertyStoreAccess.SetFlag(store, PInvoke.PKEY_AppUserModel_IsDestListSeparator, value: true);
            }
            else
            {
                PropertyStoreAccess.SetText(store, PInvoke.PKEY_Title, item.Title);
            }

            NativeError.ThrowIfFailed(store->Commit());
        }
        finally
        {
            _ = store->Release();
        }
    }
}
