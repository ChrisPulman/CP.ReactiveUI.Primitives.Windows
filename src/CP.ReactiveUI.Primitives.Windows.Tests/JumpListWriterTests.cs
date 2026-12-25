// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;
using Windows.Win32.UI.Shell.PropertiesSystem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the content that Windows gets for a jump list, the items that the user removed, and every refusal of Windows.</summary>
public sealed class JumpListWriterTests
{
    /// <summary>The native result for an operation that Windows does not allow.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The native result for an application without a jump list.</summary>
    private const int FileNotFound = unchecked((int)0x80070002);

    /// <summary>The native result for a user without any jump list.</summary>
    private const int PathNotFound = unchecked((int)0x80070003);

    /// <summary>The call that starts a list.</summary>
    private const string Begin = "begin";

    /// <summary>The call that ends a list.</summary>
    private const string Commit = "commit";

    /// <summary>The call that ends an update without a change.</summary>
    private const string Abort = "abort";

    /// <summary>The ID of the test application.</summary>
    private const string Product = "Company.Product";

    /// <summary>The title of the category.</summary>
    private const string Projects = "Projects";

    /// <summary>The arguments of the first item of the category.</summary>
    private const string OpenOne = "/open one";

    /// <summary>The program that the items start.</summary>
    private const string Program = @"C:\Windows\notepad.exe";

    /// <summary>The title of an item that the user removed.</summary>
    private const string RemovedTitle = "Removed";

    /// <summary>The call that deletes the list of an application without an ID.</summary>
    private const string DeleteOwn = "delete null";

    /// <summary>Another program.</summary>
    private const string Explorer = @"C:\Windows\explorer.exe";

    /// <summary>Verifies the order of the calls, and that every property of an item reaches the links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_FullContent_IsSentInOrderAsync()
    {
        using FakeJumpListApi api = new();
        JumpListContent content = new() { Documents = JumpListDocuments.Recent };
        content.Tasks.Add(new("New", "/new", Program));
        content.Tasks.Add(JumpListItem.Separator);
        content.Tasks.Add(new("Compose", string.Empty, Program) { Description = "Write", WorkingDirectory = @"C:\", IconPath = Explorer, IconIndex = Two });
        content.Categories.Add(new(Projects, [new("One", OpenOne, Program), new("Two", "/open two", Program)]));
        content.Categories.Add(new("Empty", []));
        var update = JumpListWriter.Update(api, Product, content);

        await Assert.That(update.AreCategoriesShown).IsTrue();
        await Assert.That(update.RemovedItems).IsEmpty();
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                $"id {Product}",
                Begin,
                $"category {Projects}: One|{Program} {OpenOne}|||{Program},0; Two|{Program} /open two|||{Program},0",
                "documents 2",
                $@"tasks New|{Program} /new|||{Program},0; -; Compose|{Program} |Write|C:\|{Explorer},2",
                Commit,
            ],
            CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies an application without an ID and a content without anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_EmptyContent_SendsEmptyListAsync()
    {
        using FakeJumpListApi api = new();
        var update = JumpListWriter.Update(api, null, new());

        await Assert.That(update.AreCategoriesShown).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo([Begin, Commit], CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies the items that the user removed are left out, and only when the program and the arguments are the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_RemovedItems_AreLeftOutAsync()
    {
        const string OpenThree = "/open three";
        var windows = Environment.ExpandEnvironmentVariables("%SystemRoot%");
        using FakeJumpListApi api = new();
        api.RemovedItems.Add(new(RemovedTitle, OpenOne, Program.ToUpperInvariant()));
        api.RemovedItems.Add(new(RemovedTitle, OpenThree, $@"{windows}\regedit.exe"));
        JumpListItem first = new("One", OpenOne, Program);
        JumpListItem third = new("Three", OpenThree, @"%SystemRoot%\regedit.exe");
        JumpListContent content = new();
        content.Tasks.Add(new("Task", OpenOne, Program));
        content.Categories.Add(new(Projects, [first, new("Two", "/OPEN ONE", Program), new("Other", OpenOne, Explorer)]));
        content.Categories.Add(new("Without items", [third]));
        var update = JumpListWriter.Update(api, null, content);

        await Assert.That(update.RemovedItems).IsEquivalentTo([first, third], CollectionOrdering.Matching);
        await Assert.That(update.AreCategoriesShown).IsTrue();
        await Assert.That(api.Calls).IsEquivalentTo(
            [
                Begin,
                $"category {Projects}: Two|{Program} /OPEN ONE|||{Program},0; Other|{Explorer} {OpenOne}|||{Explorer},0",
                $"tasks Task|{Program} {OpenOne}|||{Program},0",
                Commit,
            ],
            CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies a removed item is found when its link does not keep the path of the item, for example because it has a short name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_LinkChangesPath_FindsRemovedItemAsync()
    {
        using FakeJumpListApi api = new() { GetStoredPath = static path => path.Replace("PROGRA~1", "Program Files") };
        api.RemovedItems.Add(new(RemovedTitle, OpenOne, @"C:\Program Files\Studio.exe"));
        JumpListItem removed = new("One", OpenOne, @"C:\PROGRA~1\Studio.exe");
        JumpListContent content = new();
        content.Categories.Add(new(Projects, [removed]));
        var update = JumpListWriter.Update(api, null, content);

        await Assert.That(update.RemovedItems).IsEquivalentTo([removed]);
        await Assert.That(api.Calls).IsEquivalentTo([Begin, Commit], CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies a recent document gets the separators of folders that Windows knows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddRecentDocument_OtherSeparators_AreConvertedAsync()
    {
        using FakeJumpListApi api = new();
        JumpListWriter.AddRecentDocument(api, "C:/Work/Plan.txt");

        await Assert.That(api.Calls).IsEquivalentTo([@"document C:\Work\Plan.txt"]);
    }

    /// <summary>Verifies the tasks are set when Windows refuses a category or the documents.</summary>
    /// <param name="method">The name of the refused method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ICustomDestinationList.AppendCategory))]
    [Arguments(nameof(ICustomDestinationList.AppendKnownCategory))]
    public async Task Update_CategoryRefused_SetsTasksAsync(string method)
    {
        using FakeJumpListApi api = new();
        api.Failures[method] = AccessDenied;
        var update = JumpListWriter.Update(api, null, CreateContent());

        await Assert.That(update.AreCategoriesShown).IsFalse();
        await Assert.That(api.Calls.ConvertAll(static call => call.Split(' ')[0])).IsEquivalentTo(
            [Begin, "category", "documents", "tasks", Commit],
            CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies every other refusal ends the update without a change, and every object is released.</summary>
    /// <param name="method">The name of the refused method.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ICustomDestinationList.SetAppID))]
    [Arguments(nameof(ICustomDestinationList.BeginList))]
    [Arguments(nameof(ICustomDestinationList.AddUserTasks))]
    [Arguments(nameof(ICustomDestinationList.CommitList))]
    [Arguments(nameof(IJumpListApi.CreateCollection))]
    [Arguments(nameof(IJumpListApi.CreateLink))]
    [Arguments(nameof(IObjectCollection.AddObject))]
    [Arguments(nameof(IShellLinkW.SetPath))]
    [Arguments(nameof(IShellLinkW.SetArguments))]
    [Arguments(nameof(IShellLinkW.SetDescription))]
    [Arguments(nameof(IShellLinkW.SetWorkingDirectory))]
    [Arguments(nameof(IShellLinkW.SetIconLocation))]
    [Arguments(nameof(IPropertyStore.SetValue))]
    [Arguments(nameof(IPropertyStore.Commit))]
    public async Task Update_Refused_EndsWithoutChangeAsync(string method)
    {
        using FakeJumpListApi api = new();
        api.Failures[method] = AccessDenied;
        var failure = await Assert.That(() => JumpListWriter.Update(api, Product, CreateContent())).Throws<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(api.Calls[api.Calls.Count - 1]).IsEqualTo(Abort);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies a list that Windows cannot create, and a link without a property store for its title.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_ObjectMissing_ThrowsAsync()
    {
        using FakeJumpListApi withoutList = new();
        withoutList.Failures[nameof(IJumpListApi.CreateList)] = AccessDenied;
        using FakeJumpListApi withoutProperties = new();
        withoutProperties.Failures[nameof(IPropertyStore)] = AccessDenied;

        await Assert.That(() => JumpListWriter.Update(withoutList, null, new())).Throws<NativeWin32Exception>();
        await Assert.That(() => JumpListWriter.Update(withoutProperties, null, CreateContent())).Throws<NativeWin32Exception>();
        await Assert.That(withoutList.Calls).IsEmpty();
        await Assert.That(withoutProperties.Calls).IsEquivalentTo([Begin, Abort], CollectionOrdering.Matching);
        await Assert.That(withoutProperties.IsReleased).IsTrue();
    }

    /// <summary>Verifies the deletion with and without an ID, a list that does not exist, and the refusals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Delete_Results_AreReportedAsync()
    {
        using FakeJumpListApi api = new();
        JumpListWriter.Delete(api, Product);
        api.Failures[nameof(ICustomDestinationList.DeleteList)] = FileNotFound;
        JumpListWriter.Delete(api, null);
        api.Failures[nameof(ICustomDestinationList.DeleteList)] = PathNotFound;
        JumpListWriter.Delete(api, null);
        api.Failures[nameof(ICustomDestinationList.DeleteList)] = AccessDenied;
        var refused = await Assert.That(() => JumpListWriter.Delete(api, null)).Throws<NativeWin32Exception>();
        api.Failures[nameof(IJumpListApi.CreateList)] = AccessDenied;
        await Assert.That(() => JumpListWriter.Delete(api, null)).Throws<NativeWin32Exception>();

        await Assert.That(refused!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(api.Calls).IsEquivalentTo([$"delete {Product}", DeleteOwn, DeleteOwn, DeleteOwn], CollectionOrdering.Matching);
        await Assert.That(api.IsReleased).IsTrue();
    }

    /// <summary>Verifies the real links of Windows give the program and the arguments back, also long ones. A document is not a link.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TakeLinks_WindowsObjects_ReturnsValuesAsync()
    {
        const int LongLength = 900;
        string longArguments = new('a', LongLength);
        var links = CreateAndTakeLinks([new("One", OpenOne, Explorer), JumpListItem.Separator, new("Two", longArguments, Explorer)]);

        await Assert.That(links.Count).IsEqualTo(Three);
        await Assert.That(string.Equals(links[Zero].Path, Explorer, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(links[Zero].Arguments).IsEqualTo(OpenOne);
        await Assert.That(links[One]).IsEqualTo((string.Empty, string.Empty));
        await Assert.That(links[Two].Arguments).IsEqualTo(longArguments);
    }

    /// <summary>Creates real links, adds an object that is not a link, and reads all of them.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The paths and the arguments.</returns>
    private static unsafe List<(string Path, string Arguments)> CreateAndTakeLinks(IList<JumpListItem> items)
    {
        WindowsJumpListApi api = new();
        var links = JumpListWriter.CreateLinks(api, items);
        Marshal.ThrowExceptionForHR(api.CreateCollection(out var document));
        Marshal.ThrowExceptionForHR(((IObjectCollection*)links)->AddObject((IUnknown*)document));
        _ = document->Release();
        return JumpListWriter.TakeLinks(links);
    }

    /// <summary>Creates a content with one category, the documents and one task.</summary>
    /// <returns>The content.</returns>
    private static JumpListContent CreateContent()
    {
        JumpListContent content = new() { Documents = JumpListDocuments.Frequent };
        content.Tasks.Add(new("Task", "/task", Program));
        content.Categories.Add(new(Projects, [new("One", OpenOne, Program)]));
        return content;
    }
}
