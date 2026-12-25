// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records the content of a jump list as text. A test decides what the user removed and which method fails.</summary>
internal sealed unsafe class FakeJumpListApi : IJumpListApi, IDisposable
{
    /// <summary>The number of slots in the method table of the list.</summary>
    private const int SlotCount = 12;

    /// <summary>The jump list.</summary>
    private readonly ComObjectStub _list;

    /// <summary>The collections that the code under test created.</summary>
    private readonly List<FakeObjectCollection> _collections = [];

    /// <summary>The links that the code under test created, and the ones that the user removed.</summary>
    private readonly List<FakeJumpListLink> _links = [];

    /// <summary>Initializes a new instance of the <see cref="FakeJumpListApi"/> class.</summary>
    internal FakeJumpListApi()
    {
        ValueCall setId = (_, id) => Record($"id {Marshal.PtrToStringUni(id)}", nameof(ICustomDestinationList.SetAppID));
        BeginCall begin = Begin;
        CategoryCall append = (_, title, items) => Record($"category {Marshal.PtrToStringUni(title)}: {Describe(items)}", nameof(ICustomDestinationList.AppendCategory));
        NumberCall appendKnown = (_, category) => Record($"documents {category}", nameof(ICustomDestinationList.AppendKnownCategory));
        ValueCall addTasks = (_, items) => Record($"tasks {Describe(items)}", nameof(ICustomDestinationList.AddUserTasks));
        SimpleCall commit = _ => Record("commit", nameof(ICustomDestinationList.CommitList));
        ValueCall delete = (_, id) => Record($"delete {Marshal.PtrToStringUni(id) ?? "null"}", nameof(ICustomDestinationList.DeleteList));
        SimpleCall abort = _ => Record("abort", nameof(ICustomDestinationList.AbortList));
        _list = new(
            ICustomDestinationList.IID_Guid,
            SlotCount,
            (Three, setId),
            (Four, begin),
            (Five, append),
            (Six, appendKnown),
            (Seven, addTasks),
            (Eight, commit),
            (Ten, delete),
            (Eleven, abort));
    }

    /// <summary>Calls a method without parameters.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SimpleCall(IntPtr self);

    /// <summary>Calls a method with a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="value">The number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int NumberCall(IntPtr self, int value);

    /// <summary>Calls a method with a text or an object.</summary>
    /// <param name="self">The object.</param>
    /// <param name="value">The text or the object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ValueCall(IntPtr self, IntPtr value);

    /// <summary>Appends a category.</summary>
    /// <param name="self">The object.</param>
    /// <param name="title">The title.</param>
    /// <param name="items">The links.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CategoryCall(IntPtr self, IntPtr title, IntPtr items);

    /// <summary>Starts the list.</summary>
    /// <param name="self">The object.</param>
    /// <param name="slots">Receives the number of items that Windows shows.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="removed">Receives the links that the user removed.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int BeginCall(IntPtr self, uint* slots, Guid* interfaceId, IntPtr* removed);

    /// <summary>Gets the calls in their order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the native results other than success, by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets the items that the user removed.</summary>
    internal List<JumpListItem> RemovedItems { get; } = [];

    /// <summary>Gets or sets the change of a path when a link stores it.</summary>
    internal Func<string, string> GetStoredPath { get; set; } = static path => path;

    /// <summary>Gets a value indicating whether the code under test released every object.</summary>
    internal bool IsReleased =>
        _list.References == One && _collections.TrueForAll(static collection => collection.References == One) && _links.TrueForAll(static link => link.References == Two);

    /// <inheritdoc />
    public void Dispose()
    {
        _links.ForEach(static link => link.Dispose());
        _collections.ForEach(static collection => collection.Dispose());
        _list.Dispose();
    }

    /// <inheritdoc />
    public HRESULT CreateList(out ICustomDestinationList* list)
    {
        list = (ICustomDestinationList*)Use(_list.Pointer, nameof(CreateList), out var status);
        return status;
    }

    /// <inheritdoc />
    public HRESULT CreateCollection(out IObjectCollection* collection)
    {
        collection = (IObjectCollection*)Use(AddCollection().Pointer, nameof(CreateCollection), out var status);
        return status;
    }

    /// <inheritdoc />
    public HRESULT CreateLink(out IShellLinkW* link)
    {
        link = (IShellLinkW*)Use(AddLink().Pointer, nameof(CreateLink), out var status);
        return status;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddRecentDocument(string path) => Calls.Add($"document {path}");

    /// <summary>Creates a collection.</summary>
    /// <returns>The collection.</returns>
    private FakeObjectCollection AddCollection()
    {
        FakeObjectCollection collection = new(GetStatus);
        _collections.Add(collection);
        return collection;
    }

    /// <summary>Creates a link.</summary>
    /// <returns>The link.</returns>
    private FakeJumpListLink AddLink()
    {
        FakeJumpListLink link = new(GetStatus, GetStoredPath);
        _links.Add(link);
        return link;
    }

    /// <summary>Describes the links of a collection.</summary>
    /// <param name="items">The collection.</param>
    /// <returns>The links.</returns>
    private string Describe(IntPtr items)
    {
        var collection = _collections.Find(candidate => candidate.Pointer == items)!;
        return string.Join("; ", collection.Items.ConvertAll(item => _links.Find(link => link.Pointer == item)));
    }

    /// <summary>Records a call.</summary>
    /// <param name="call">The call.</param>
    /// <param name="method">The name of the native method.</param>
    /// <returns>The native status.</returns>
    private int Record(string call, string method)
    {
        Calls.Add(call);
        return GetStatus(method);
    }

    /// <summary>Gets the result that the test wants.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;

    /// <summary>Gives the caller a reference to an object, unless the test wants a failure.</summary>
    /// <param name="pointer">The object.</param>
    /// <param name="method">The name of the method.</param>
    /// <param name="status">Receives the native status.</param>
    /// <returns>The object, or zero for a failure.</returns>
    private IntPtr Use(IntPtr pointer, string method, out HRESULT status)
    {
        status = new(GetStatus(method));
        if (status.Failed)
        {
            return IntPtr.Zero;
        }

        _ = Marshal.AddRef(pointer);
        return pointer;
    }

    /// <summary>Starts the list with the links that the user removed. The first entry is a document, which is not a link.</summary>
    /// <param name="self">The object.</param>
    /// <param name="slots">Receives the number of items that Windows shows.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="removed">Receives the links.</param>
    /// <returns>The native status.</returns>
    private int Begin(IntPtr self, uint* slots, Guid* interfaceId, IntPtr* removed)
    {
        *slots = Ten;
        var collection = AddCollection();
        collection.Items.Add(AddCollection().Pointer);
        foreach (var item in RemovedItems)
        {
            var link = AddLink();
            _ = ((IShellLinkW*)link.Pointer)->SetPath(item.ApplicationPath);
            _ = ((IShellLinkW*)link.Pointer)->SetArguments(item.Arguments);
            collection.Items.Add(link.Pointer);
        }

        *removed = Use(collection.Pointer, nameof(ICustomDestinationList.BeginList), out _);
        return Record("begin", nameof(ICustomDestinationList.BeginList));
    }
}
