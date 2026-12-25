// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the rules for the content of a jump list, and jump lists of this computer.</summary>
public sealed class JumpListTests
{
    /// <summary>The ID of the test lists. No application has it.</summary>
    private const string Identifier = "CP.ReactiveUI.Primitives.Windows.JumpListTests";

    /// <summary>The title of an item and of a category.</summary>
    private const string Title = "Projects";

    /// <summary>Verifies the values of an item, and the program of this process as the default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task JumpListItem_Values_AreKeptAsync()
    {
        JumpListItem own = new(Title, string.Empty);
        JumpListItem other = new(Title, "/a", "program.exe") { Description = "b", WorkingDirectory = "c", IconPath = "d", IconIndex = One };
        using var process = Process.GetCurrentProcess();

        await Assert.That(own.ApplicationPath).IsEqualTo(process.MainModule!.FileName);
        await Assert.That((own.Description, own.WorkingDirectory, own.IconPath, own.IconIndex)).IsEqualTo((string.Empty, string.Empty, string.Empty, 0));
        await Assert.That((other.Title, other.Arguments, other.ApplicationPath)).IsEqualTo((Title, "/a", "program.exe"));
        await Assert.That((other.Description, other.WorkingDirectory, other.IconPath, other.IconIndex)).IsEqualTo(("b", "c", "d", One));
        await Assert.That(JumpListItem.Separator).IsSameReferenceAs(JumpListItem.Separator);
        await Assert.That(JumpListItem.Separator.Title).IsEmpty();
    }

    /// <summary>Verifies a category keeps a copy of its items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task JumpListCategory_Items_AreCopiedAsync()
    {
        JumpListItem item = new(Title, "/a");
        List<JumpListItem> items = [item];
        JumpListCategory category = new(Title, items);
        items.Clear();

        await Assert.That(category.Title).IsEqualTo(Title);
        await Assert.That(category.Items).IsEquivalentTo([item]);
    }

    /// <summary>Verifies wrong arguments are rejected before Windows gets anything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        JumpListContent withoutTask = new();
        withoutTask.Tasks.Add(null!);
        JumpListContent withoutCategory = new();
        withoutCategory.Categories.Add(null!);

        await Assert.That(static () => new JumpListItem(null!, string.Empty)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new JumpListItem(string.Empty, string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new JumpListItem("a", null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new JumpListItem("a", string.Empty, string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new JumpListCategory(string.Empty, [])).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new JumpListCategory("a", null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => new JumpListCategory("a", [null!])).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new JumpListCategory("a", [JumpListItem.Separator])).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new JumpListCategory("a", [new("a", string.Empty)])).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.Update(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => JumpList.Update(new() { ApplicationId = "two words" })).ThrowsExactly<ArgumentException>();
        await Assert.That(() => JumpList.Update(withoutTask)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => JumpList.Update(withoutCategory)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.Delete(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.AddRecentDocument(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => JumpList.AddRecentDocument(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.AddRecentDocument("  ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.AddRecentDocument("Plan.txt")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.AddRecentDocument("C:Plan.txt")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => JumpList.AddRecentDocument(@"\Plan.txt")).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Verifies a text with a null character is rejected, because Windows would read only the part before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_NullCharacter_ThrowAsync()
    {
        const string Cut = "a\0b";
        const string Property = "value";
        (string Parameter, Action Call)[] calls =
        [
            ("title", static () => _ = new JumpListItem(Cut, string.Empty)),
            ("arguments", static () => _ = new JumpListItem(Title, Cut)),
            ("applicationPath", static () => _ = new JumpListItem(Title, string.Empty, Cut)),
            (Property, static () => _ = new JumpListItem(Title, string.Empty) { Description = Cut }),
            (Property, static () => _ = new JumpListItem(Title, string.Empty) { WorkingDirectory = Cut }),
            (Property, static () => _ = new JumpListItem(Title, string.Empty) { IconPath = Cut }),
            ("path", static () => JumpList.AddRecentDocument("C:\\Plan\0.txt")),
        ];

        foreach (var (parameter, call) in calls)
        {
            await Assert.That(call).ThrowsExactly<ArgumentException>().WithParameterName(parameter);
        }
    }

    /// <summary>Verifies Windows accepts a full list and an empty one, and deletes the list, also when it is not there any more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_RealList_IsAcceptedAndDeletedAsync()
    {
        JumpListContent content = new() { ApplicationId = Identifier, Documents = JumpListDocuments.Recent };
        content.Tasks.Add(new("New window", "/new") { Description = "Opens a window" });
        content.Tasks.Add(JumpListItem.Separator);
        content.Tasks.Add(new("Compose", "/compose"));
        content.Categories.Add(new(Title, [new("One", "/open one"), new("Two", "/open two")]));
        JumpListUpdate update;
        JumpListUpdate empty;
        try
        {
            update = JumpList.Update(content);
            empty = await Task.Run(static () => JumpList.Update(new() { ApplicationId = Identifier }));
        }
        finally
        {
            JumpList.Delete(Identifier);
        }

        JumpList.Delete(Identifier);

        await Assert.That(update.RemovedItems).IsEmpty();
        await Assert.That(empty.AreCategoriesShown).IsTrue();
    }

    /// <summary>Verifies the list of this process, which has an ID or none. The test deletes it at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Update_ProcessList_IsDeletedAsync()
    {
        JumpListContent content = new();
        content.Tasks.Add(new("New window", "/new"));
        JumpListUpdate update;
        try
        {
            update = JumpList.Update(content);
        }
        finally
        {
            JumpList.Delete(null);
        }

        await Assert.That(update.AreCategoriesShown).IsTrue();
        await Assert.That(update.RemovedItems).IsEmpty();
    }

    /// <summary>
    /// Verifies Windows takes a recent document from both apartments. It gives no result. The path is the one of a program that does not exist,
    /// because Windows never lists programs. So the test does not change the recent documents of the user.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddRecentDocument_MissingProgram_IsAcceptedAsync()
    {
        var name = Guid.NewGuid().ToString("N");
        var path = Path.Combine(Path.GetTempPath(), $"{name}.exe");
        try
        {
            JumpList.AddRecentDocument(path);
            await Task.Run(() => JumpList.AddRecentDocument(path));

            await Assert.That(File.Exists(path)).IsFalse();
        }
        finally
        {
            DeleteRecentLinks(name);
        }
    }

    /// <summary>Deletes the links to a recent document, in case that Windows made one.</summary>
    /// <param name="name">The start of the file name.</param>
    private static void DeleteRecentLinks(string name)
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
        if (folder.Length == 0)
        {
            return;
        }

        foreach (var link in Directory.GetFiles(folder, $"{name}*"))
        {
            File.Delete(link);
        }
    }
}
