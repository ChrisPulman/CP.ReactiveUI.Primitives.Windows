// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the changes that the shell reports, and the reports to the shell.</summary>
public sealed class ShellChangeMonitorTests
{
    /// <summary>The window of the tests.</summary>
    private const int Window = 5;

    /// <summary>The window that replaces the first one.</summary>
    private const int NextWindow = 6;

    /// <summary>The first message number of the registrations.</summary>
    private const uint FirstMessage = 0x9000;

    /// <summary>The last message number of the registrations.</summary>
    private const uint LastMessage = 0x9FFF;

    /// <summary>The native flag of a change that the file system reported.</summary>
    private const int InterruptFlag = unchecked((int)0x80000000);

    /// <summary>The Windows error for a missing file.</summary>
    private const int FileNotFound = 2;

    /// <summary>The Windows error for a missing folder.</summary>
    private const int PathNotFound = 3;

    /// <summary>The Windows error for a refused registration.</summary>
    private const int NotEnoughMemory = 8;

    /// <summary>The path of a file that does not exist.</summary>
    private const string MissingFile = @"C:\CP.ReactiveUI.Primitives.Windows\missing.txt";

    /// <summary>The changes of the tests.</summary>
    private const ShellChangeKinds Kinds = ShellChangeKinds.ItemCreated | ShellChangeKinds.ItemRenamed;

    /// <summary>The longest time to wait for the shell.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Verifies reports to the shell come back, and the ones from a subfolder only for the whole tree. Explorer delivers them, so nothing
    /// arrives in a session without Explorer. When one of both gets its change, the other one must get its own too.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveFolder_NotifyChanged_ArrivesWhenExplorerDeliversItAsync()
    {
        const ShellChangeKinds Created = ShellChangeKinds.ItemCreated;

        // The path of the temporary folder can have short names, which the shell does not match with the long ones.
        var parent = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Directory.CreateDirectory(Path.Combine(parent, $"Shell changes {Guid.NewGuid():N}"));
        var file = Path.Combine(folder.FullName, "New file.txt");
        var nested = Path.Combine(folder.CreateSubdirectory("Nested").FullName, "Nested file.txt");
        try
        {
            using var items = new RealRegistration(ShellChangeFilter.ForFolder(folder.FullName, Created), file);
            using var tree = new RealRegistration(ShellChangeFilter.ForFolderTree(folder.FullName, Created), nested);
            _ = await items.WaitForWindowAsync();
            _ = await tree.WaitForWindowAsync();
            foreach (var path in new[] { nested, file })
            {
                CreateFile(path);
                ShellChangeMonitor.NotifyChanged(Created, path);
            }

            var noExplorer = Task.Delay(Timeout);
            if (await Task.WhenAny(tree.Expected, items.Expected, noExplorer) != noExplorer)
            {
                await Assert.That(Describe(await TaskTimeout.WithinAsync(tree.Expected, Timeout))).IsEqualTo("ItemCreated Nested file.txt none");
                await Assert.That(Describe(await TaskTimeout.WithinAsync(items.Expected, Timeout))).IsEqualTo("ItemCreated New file.txt none");
                await Assert.That(items.Others).IsEqualTo(0);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Verifies the streams of a folder and of its tree register at Windows, and register again after the last observer left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveFolder_ExistingFolder_RegistersAtWindowsAsync()
    {
        var folder = Path.GetTempPath();
        foreach (var stream in new[] { ShellChangeMonitor.ObserveFolder(folder, Kinds), ShellChangeMonitor.ObserveFolderTree(folder, Kinds) })
        {
            for (var count = 0; count < Two; count++)
            {
                var hasWindow = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var subscription = stream.Subscribe(static _ => { }, error => hasWindow.TrySetException(error));
                using var handles = SharedMessageWindow.ObserveHandleChanges().Subscribe(handle => _ = handle != 0 && hasWindow.TrySetResult(true));

                await Assert.That(await TaskTimeout.WithinAsync(hasWindow.Task, Timeout)).IsTrue();
            }
        }
    }

    /// <summary>Verifies a folder that does not exist ends each stream with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveFolder_MissingFolder_ReportsErrorAsync()
    {
        foreach (var stream in new[] { ShellChangeMonitor.ObserveFolder(MissingFile, Kinds), ShellChangeMonitor.ObserveFolderTree(MissingFile, Kinds) })
        {
            var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
            using var subscription = stream.Subscribe(observer);

            await Assert.That(((NativeWin32Exception)observer.Error!).NativeErrorCode).IsBetween(FileNotFound, PathNotFound);
        }
    }

    /// <summary>Verifies the names of folders reach the shell: a path as a full path, and the name of a virtual folder unchanged.</summary>
    /// <param name="path">The path.</param>
    /// <param name="expected">The expected name, or null for the full path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("relative", null)]
    [Arguments("Shell:AppsFolder", "Shell:AppsFolder")]
    [Arguments("::{645FF040-5081-101B-9F08-00AA002F954E}", "::{645FF040-5081-101B-9F08-00AA002F954E}")]
    public async Task ObserveFolder_EachName_IsParsedAsync(string path, string? expected)
    {
        var name = expected ?? Path.GetFullPath(path);
        var api = new FakeShellLaunchApi { FailingPath = name };
        using var scope = ShellLauncher.OverrideApiForTesting(api);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        using var subscription = ShellChangeMonitor.ObserveFolder(path, Kinds).Subscribe(observer);

        await Assert.That(api.ParsedPaths[0]).IsEqualTo(name);
        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(FileNotFound);
    }

    /// <summary>Verifies wrong arguments are refused before anything is registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_WrongArguments_ThrowsAsync()
    {
        const ShellChangeKinds Unknown = (ShellChangeKinds)0x10000;

        await Assert.That(static () => ShellChangeMonitor.ObserveChanges(ShellChangeKinds.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveChanges(Unknown | ShellChangeKinds.ItemCreated)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveFolder(@"C:\", ShellChangeKinds.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveFolderTree(@"C:\", ShellChangeKinds.None)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveFolder(null!, Kinds)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveFolder(" ", Kinds)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellChangeMonitor.ObserveFolderTree("shell:\0x", Kinds)).ThrowsExactly<ArgumentException>();
        await Assert.That(ShellChangeMonitor.ObserveChanges(ShellChangeKinds.All)).IsNotNull();
    }

    /// <summary>Verifies each kind has the value of the native constant, and all of them together are complete.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="native">The native constant.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShellChangeKinds.ItemRenamed, SHCNE_ID.SHCNE_RENAMEITEM)]
    [Arguments(ShellChangeKinds.ItemCreated, SHCNE_ID.SHCNE_CREATE)]
    [Arguments(ShellChangeKinds.ItemDeleted, SHCNE_ID.SHCNE_DELETE)]
    [Arguments(ShellChangeKinds.FolderCreated, SHCNE_ID.SHCNE_MKDIR)]
    [Arguments(ShellChangeKinds.FolderDeleted, SHCNE_ID.SHCNE_RMDIR)]
    [Arguments(ShellChangeKinds.MediaInserted, SHCNE_ID.SHCNE_MEDIAINSERTED)]
    [Arguments(ShellChangeKinds.MediaRemoved, SHCNE_ID.SHCNE_MEDIAREMOVED)]
    [Arguments(ShellChangeKinds.DriveRemoved, SHCNE_ID.SHCNE_DRIVEREMOVED)]
    [Arguments(ShellChangeKinds.DriveAdded, SHCNE_ID.SHCNE_DRIVEADD)]
    [Arguments(ShellChangeKinds.FolderShared, SHCNE_ID.SHCNE_NETSHARE)]
    [Arguments(ShellChangeKinds.FolderUnshared, SHCNE_ID.SHCNE_NETUNSHARE)]
    [Arguments(ShellChangeKinds.AttributesChanged, SHCNE_ID.SHCNE_ATTRIBUTES)]
    [Arguments(ShellChangeKinds.FolderContentChanged, SHCNE_ID.SHCNE_UPDATEDIR)]
    [Arguments(ShellChangeKinds.ItemChanged, SHCNE_ID.SHCNE_UPDATEITEM)]
    [Arguments(ShellChangeKinds.ServerDisconnected, SHCNE_ID.SHCNE_SERVERDISCONNECT)]
    [Arguments(ShellChangeKinds.ImageChanged, SHCNE_ID.SHCNE_UPDATEIMAGE)]
    [Arguments(ShellChangeKinds.FolderRenamed, SHCNE_ID.SHCNE_RENAMEFOLDER)]
    [Arguments(ShellChangeKinds.FreeSpaceChanged, SHCNE_ID.SHCNE_FREESPACE)]
    [Arguments(ShellChangeKinds.AssociationsChanged, SHCNE_ID.SHCNE_ASSOCCHANGED)]
    public async Task Kinds_AreNativeValuesAsync(ShellChangeKinds kind, object native)
    {
        await Assert.That(Convert.ToInt64(kind, CultureInfo.InvariantCulture)).IsEqualTo(Convert.ToInt64(native, CultureInfo.InvariantCulture));
        await Assert.That(ShellChangeKinds.All & kind).IsEqualTo(kind);
    }

    /// <summary>Verifies each window is registered with its own message number, and that a lost window and the disposal end the registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_WindowChanges_RegistersEachWindowAsync()
    {
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(0);
        var filter = ShellChangeFilter.ForShell(Kinds);
        using (TestWindow.Observe(shell, filter).Subscribe(static _ => { }))
        {
            await Assert.That(shell.Registered.Count).IsEqualTo(0);

            window.Handles.OnNext(Window);
            window.Handles.OnNext(0);
            shell.Registration = Two;
            window.Handles.OnNext(NextWindow);

            await Assert.That(shell.Unregistered).IsEquivalentTo([1U]);
        }

        var (_, message, _) = shell.Registered[0];
        await Assert.That(message).IsBetween(FirstMessage, LastMessage);
        await Assert.That(shell.Registered.ConvertAll(static registration => registration.Window)).IsEquivalentTo([(long)Window, NextWindow]);
        await Assert.That(shell.Registered.TrueForAll(registration => registration.Message == message && registration.Filter == filter)).IsTrue();
        await Assert.That(shell.FirstIdentifierSizes).IsEquivalentTo([0, 0]);
        await Assert.That(shell.Unregistered).IsEquivalentTo([1U, (uint)Two]);

        using var second = TestWindow.Observe(shell, filter).Subscribe(static _ => { });
        await Assert.That(shell.Registered[Two].Message).IsNotEqualTo(message);
    }

    /// <summary>Verifies the options of each stream: the sources, the subfolders and the identifier list of the folder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_Folder_RegistersItsIdentifierListAsync()
    {
        const SHCNRF_SOURCE Sources = SHCNRF_SOURCE.SHCNRF_InterruptLevel | SHCNRF_SOURCE.SHCNRF_ShellLevel | SHCNRF_SOURCE.SHCNRF_NewDelivery;
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        var folder = ShellChangeFilter.ForFolder(Path.GetTempPath(), Kinds);
        var tree = ShellChangeFilter.ForFolderTree(Path.GetTempPath(), Kinds);
        TestWindow.Observe(shell, folder).Subscribe(static _ => { }).Dispose();
        TestWindow.Observe(shell, tree).Subscribe(static _ => { }).Dispose();

        await Assert.That(shell.FirstIdentifierSizes.TrueForAll(static size => size > 0)).IsTrue();
        await Assert.That(shell.Registered.ConvertAll(static registration => registration.Filter)).IsEquivalentTo([folder, tree]);
        await Assert.That((folder.Sources, folder.IsRecursive)).IsEqualTo((Sources, false));
        await Assert.That((tree.Sources, tree.IsRecursive)).IsEqualTo((Sources | SHCNRF_SOURCE.SHCNRF_RecursiveInterrupt, true));
    }

    /// <summary>Verifies the identifier list of the folder is released once, and only after the registration that uses it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_Folder_ReleasesIdentifierListAtTheEndAsync()
    {
        var launcher = new FakeShellLaunchApi();
        using var scope = ShellLauncher.OverrideApiForTesting(launcher);
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        var releasedBefore = -1;
        shell.Unregistering = () => releasedBefore = launcher.Released.Count;
        var subscription = TestWindow.Observe(shell, ShellChangeFilter.ForFolder(MissingFile, Kinds)).Subscribe(static _ => { });
        await Assert.That(launcher.Released).IsEmpty();

        subscription.Dispose();

        await Assert.That(releasedBefore).IsEqualTo(0);
        await Assert.That(launcher.Released).IsEquivalentTo([1]);
    }

    /// <summary>Verifies a refused registration ends the stream with the documented reason, and nothing is released that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_RefusedRegistration_ReportsErrorAsync()
    {
        using var shell = new FakeShellChangeApi { Registration = 0 };
        using var window = new TestWindow(Window);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)).Subscribe(observer).Dispose();

        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(NotEnoughMemory);
        await Assert.That(shell.Unregistered.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the window registers again when Explorer started again, and a refusal then ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_TaskbarCreated_RegistersAgainAsync()
    {
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(0);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        using var subscription = TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)).Subscribe(observer);
        var taskbarCreated = TaskbarCreatedMessage.GetIdentifier();

        window.Send(taskbarCreated, 0, 0);
        await Assert.That(shell.Registered.Count).IsEqualTo(0);

        window.Handles.OnNext(Window);
        shell.Registration = Two;
        window.Send(taskbarCreated, 0, 0);
        await Assert.That(shell.Registered.ConvertAll(static registration => registration.Window)).IsEquivalentTo([(long)Window, Window]);
        await Assert.That(shell.Unregistered).IsEquivalentTo([1U]);
        await Assert.That(observer.Error).IsNull();

        shell.Registration = 0;
        window.Send(taskbarCreated, 0, 0);
        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(NotEnoughMemory);
        await Assert.That(shell.Unregistered).IsEquivalentTo([1U, (uint)Two]);
    }

    /// <summary>Verifies a late message of a window that is gone does not register or unregister again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_TaskbarCreatedAfterWindowEnded_DoesNothingAsync()
    {
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        using var subscription = TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)).Subscribe(static _ => { });
        window.Handles.OnNext(0);

        window.Send(TaskbarCreatedMessage.GetIdentifier(), 0, 0);

        await Assert.That(shell.Registered.Count).IsEqualTo(1);
        await Assert.That(shell.Unregistered).IsEquivalentTo([1U]);
    }

    /// <summary>Verifies only the message of the registration is read, with both parameters, and a message without data is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_Message_DeliversChangeAsync()
    {
        const int ProcessId = -2;
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        using var subscription = TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)).Subscribe(observer);
        var message = shell.Registered[0].Message;
        shell.SetChange((int)ShellChangeKinds.ItemCreated, One, 0);

        window.Send(message + 1, Ten, ProcessId);
        await Assert.That(shell.Locks.Count).IsEqualTo(0);

        window.Send(message, Ten, ProcessId);
        shell.LockHandle = 0;
        window.Send(message, Eleven, ProcessId);

        await Assert.That(observer.Values.ConvertAll(static change => change.Path!)).IsEquivalentTo(["Item 1"]);
        await Assert.That(shell.Locks).IsEquivalentTo([((long)Ten, unchecked((uint)ProcessId)), (Eleven, unchecked((uint)ProcessId))]);
        await Assert.That(shell.Unlocked).IsEquivalentTo([1]);
    }

    /// <summary>
    /// Verifies the stream of a folder skips an item that is in a subfolder before and after the change, and the stream of the tree does not. The
    /// documentation of Windows does not say whether such a change arrives. The name of an item directly in a virtual folder can have
    /// backslashes too.
    /// </summary>
    /// <param name="folder">The observed folder.</param>
    /// <param name="path">The path of the item, or null.</param>
    /// <param name="previousPath">The path before a rename, or null for a change that is no rename.</param>
    /// <param name="expected">The number of changes for the stream of the folder.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"C:\Folder", @"C:\folder\New.txt", null, 1)]
    [Arguments(@"C:\Folder", @"C:\Folder", null, 1)]
    [Arguments(@"C:\Folder", null, null, 1)]
    [Arguments(@"C:\Folder", @"C:\Folders\Nested\New.txt", null, 1)]
    [Arguments(@"C:\Folder", @"C:\FOLDER\Nested\New.txt", null, 0)]
    [Arguments(@"C:\Folder\", @"C:\Folder\Nested\New.txt", null, 0)]
    [Arguments(@"C:\", @"C:\New.txt", null, 1)]
    [Arguments(@"C:\", @"C:\Nested\New.txt", null, 0)]
    [Arguments(@"C:\Folder", @"C:\Folder\Nested\New.txt", @"C:\Folder\New.txt", 1)]
    [Arguments(@"C:\Folder", @"C:\Folder\New.txt", @"C:\Folder\Nested\New.txt", 1)]
    [Arguments(@"C:\Folder", @"C:\Folder\Nested\New.txt", @"C:\Folder\Nested\Old.txt", 0)]
    [Arguments("shell:AppsFolder", @"C:\Folder\Nested\New.txt", null, 1)]
    [Arguments("::{4234D49B-0245-4DF3-B780-3893943456E1}", @"::{4234D49B-0245-4DF3-B780-3893943456E1}\{6D809377-6AF0-444B-8957-A3773F02200E}\Contoso\Sync.exe", null, 1)]
    public async Task Create_ItemInSubfolder_ArrivesForTreeOnlyAsync(string folder, string? path, string? previousPath, int expected)
    {
        using var scope = ShellLauncher.OverrideApiForTesting(new FakeShellLaunchApi());
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        var items = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        var tree = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        using var itemsSubscription = TestWindow.Observe(shell, ShellChangeFilter.ForFolder(folder, Kinds)).Subscribe(items);
        using var treeSubscription = TestWindow.Observe(shell, ShellChangeFilter.ForFolderTree(folder, Kinds)).Subscribe(tree);
        shell.Names[One] = previousPath ?? path ?? string.Empty;
        shell.Names[Two] = path ?? string.Empty;
        shell.SetChange((int)(previousPath is null ? ShellChangeKinds.ItemCreated : ShellChangeKinds.ItemRenamed), path is null ? 0 : One, Two);

        shell.Registered.ForEach(registration => window.Send(registration.Message, 0, 0));

        await Assert.That(items.Values.Count).IsEqualTo(expected);
        await Assert.That(tree.Values.ConvertAll(static change => (change.Path, change.PreviousPath))).IsEquivalentTo([(path, previousPath)]);
    }

    /// <summary>Verifies the end and the failure of the window reach the observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_WindowEnds_EndsStreamAsync()
    {
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        var observer = new CoreInteropCoverageTests.RecordingObserver<ShellChange>();
        using var subscription = TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)).Subscribe(observer);
        window.Messages.Complete();

        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies an observer that throws ends alone, and all observers share one registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_SharedObservers_UseOneRegistrationAsync()
    {
        using var shell = new FakeShellChangeApi();
        using var window = new TestWindow(Window);
        shell.SetChange((int)ShellChangeKinds.AssociationsChanged, 0, 0);
        var stream = new RestartableShare<ShellChange>(TestWindow.Observe(shell, ShellChangeFilter.ForShell(Kinds)));

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(stream, () => window.Send(shell.Registered[0].Message, 0, 0));
        await Assert.That(shell.Registered.Count).IsEqualTo(1);
        await Assert.That(shell.Unregistered).IsEquivalentTo([1U]);
    }

    /// <summary>Verifies what is read for each kind of change.</summary>
    /// <param name="kinds">The native value.</param>
    /// <param name="first">The first item.</param>
    /// <param name="second">The second item.</param>
    /// <param name="expected">The expected text, or null when the change is ignored.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x2, 1, 2, "ItemCreated|Item 1|")]
    [Arguments(0x2 | InterruptFlag, 1, 0, "ItemCreated|Item 1|")]
    [Arguments(0x1, 1, 2, "ItemRenamed|Item 2|Item 1")]
    [Arguments(0x20000, 1, 0, "FolderRenamed||Item 1")]
    [Arguments(0x1000, 0, 0, "FolderContentChanged||")]
    [Arguments(0x4000, FakeShellChangeApi.UnknownItem, 0, "ServerDisconnected||")]
    [Arguments(0x8000, 1, 2, "ImageChanged||")]
    [Arguments(0x40000, 1, 2, "FreeSpaceChanged||")]
    [Arguments(0x8000000, 1, 2, "AssociationsChanged||")]
    [Arguments(0x10000, 1, 2, null)]
    [Arguments(InterruptFlag, 1, 2, null)]
    public async Task Read_EachKind_CopiesItsItemsAsync(int kinds, int first, int second, string? expected)
    {
        using var shell = new FakeShellChangeApi();
        shell.SetChange(kinds, first, second);
        var change = ShellChangeReader.Read(shell, IntPtr.Zero, 0);

        await Assert.That(change is null ? null : $"{change.Kind}|{change.Path}|{change.PreviousPath}").IsEqualTo(expected);
        await Assert.That(shell.Unlocked).IsEquivalentTo([1]);
    }

    /// <summary>Verifies the functions of Windows: names of real items, no data for a wrong message, and no error for an unknown registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowsApi_WrongInput_IsRefusedAsync()
    {
        const uint UnknownRegistration = 0xFFFF_FFF0;
        var api = new WindowsShellChangeApi();
        using var folder = new ShellIdentifierList(new ShellLaunchApi(), Path.GetPathRoot(Environment.SystemDirectory)!);
        var result = api.GetName(folder.List, out var name);
        var text = Marshal.PtrToStringUni(name);
        Marshal.FreeCoTaskMem(name);

        await Assert.That(result.Value).IsEqualTo(0);
        await Assert.That(text).IsEqualTo(Path.GetPathRoot(Environment.SystemDirectory));
        await Assert.That(api.Lock(IntPtr.Zero, 0, out _, out _)).IsEqualTo(IntPtr.Zero);
        await Assert.That(() => api.Unregister(UnknownRegistration)).ThrowsNothing();
    }

    /// <summary>
    /// Verifies the stream of association changes is one shared stream, and Windows accepts the registration for the whole shell and the
    /// reports. Windows can refuse the registration in a session without a shell.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAssociationChanges_NotifyAssociationsChanged_AcceptsBothAsync()
    {
        var hasWindow = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? failure = null;
        var stream = ShellChangeMonitor.ObserveAssociationChanges();
        using var subscription = stream.Subscribe(static _ => { }, error =>
        {
            Volatile.Write(ref failure, error);
            _ = hasWindow.TrySetResult(false);
        });
        using var handles = SharedMessageWindow.ObserveHandleChanges().Subscribe(handle => _ = handle != 0 && hasWindow.TrySetResult(true));
        _ = await TaskTimeout.WithinAsync(hasWindow.Task, Timeout);
        ShellChangeMonitor.NotifyAssociationsChanged();
        ShellChangeMonitor.NotifyRenamed(MissingFile, $"{MissingFile}.new");

        await Assert.That(ShellChangeMonitor.ObserveAssociationChanges()).IsSameReferenceAs(stream);
        await Assert.That(Volatile.Read(ref failure) is null or NativeWin32Exception { NativeErrorCode: NotEnoughMemory }).IsTrue();
    }

    /// <summary>Verifies the shell gets the full path as text (<c>SHCNF_PATHW</c>, 5) and the kind of change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notify_EachChange_PassesFullPathsAsync()
    {
        using var shell = new FakeShellChangeApi();
        var folder = Path.GetTempPath().TrimEnd('\\');
        ShellChangeMonitor.NotifyChanged(shell, ShellChangeKinds.FreeSpaceChanged, @"C:\");
        ShellChangeMonitor.NotifyChanged(shell, ShellChangeKinds.ItemDeleted, "gone.txt");
        ShellChangeMonitor.NotifyRenamed(shell, "old.txt", MissingFile);
        ShellChangeMonitor.NotifyRenamed(shell, @"C:\Old", folder);

        await Assert.That(shell.Notifications.ConvertAll(static change => $"{change.Change}|{(uint)change.ItemType}|{change.First}|{change.Second ?? "none"}")).IsEquivalentTo(
        [
            @"SHCNE_FREESPACE|5|C:\|none",
            $"SHCNE_DELETE|5|{Path.GetFullPath("gone.txt")}|none",
            $"SHCNE_RENAMEITEM|5|{Path.GetFullPath("old.txt")}|{MissingFile}",
            $@"SHCNE_RENAMEFOLDER|5|C:\Old|{folder}",
        ]);
    }

    /// <summary>Verifies a kind that needs other data than one path is refused.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ShellChangeKinds.None)]
    [Arguments(ShellChangeKinds.ItemCreated | ShellChangeKinds.ItemDeleted)]
    [Arguments(ShellChangeKinds.ItemRenamed)]
    [Arguments(ShellChangeKinds.FolderRenamed)]
    [Arguments(ShellChangeKinds.ImageChanged)]
    [Arguments(ShellChangeKinds.AssociationsChanged)]
    [Arguments(ShellChangeKinds.All)]
    [Arguments((ShellChangeKinds)0x10000)]
    public async Task NotifyChanged_WrongKind_ThrowsAsync(ShellChangeKinds kind) =>
        await Assert.That(() => ShellChangeMonitor.NotifyChanged(kind, MissingFile)).ThrowsExactly<ArgumentOutOfRangeException>();

    /// <summary>Verifies wrong paths are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notify_WrongPath_ThrowsAsync()
    {
        await Assert.That(static () => ShellChangeMonitor.NotifyChanged(ShellChangeKinds.ItemCreated, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ShellChangeMonitor.NotifyChanged(ShellChangeKinds.ItemCreated, "a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellChangeMonitor.NotifyRenamed(null!, MissingFile)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ShellChangeMonitor.NotifyRenamed(MissingFile, string.Empty)).ThrowsExactly<ArgumentException>();
        var previous = await Assert.That(static () => ShellChangeMonitor.NotifyRenamed("a\0b", MissingFile)).ThrowsExactly<ArgumentException>();
        var next = await Assert.That(static () => ShellChangeMonitor.NotifyRenamed(MissingFile, "a\0b")).ThrowsExactly<ArgumentException>();

        await Assert.That(previous!.ParamName).IsEqualTo("previousPath");
        await Assert.That(next!.ParamName).IsEqualTo("newPath");
    }

    /// <summary>Describes a change without the folder of its item.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The kind, the name and the previous path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Describe(ShellChange change) => $"{change.Kind} {Path.GetFileName(change.Path)} {change.PreviousPath ?? "none"}";

    /// <summary>Creates an empty file.</summary>
    /// <param name="path">The path.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void CreateFile(string path) => File.Create(path).Dispose();

    /// <summary>
    /// A registration at Windows. Its window also accepts the messages of Explorer when the tests run with administrator rights. The library
    /// does not do this, because every program could then send forged messages.
    /// </summary>
    private sealed class RealRegistration : IDisposable
    {
        /// <summary>Ends when the window is registered.</summary>
        private readonly TaskCompletionSource<bool> _isRegistered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Holds the first change of the expected item.</summary>
        private readonly TaskCompletionSource<ShellChange> _expected = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The changes.</summary>
        private readonly Signal<ShellChange> _changes = new();

        /// <summary>The registration.</summary>
        private readonly ShellChangeRegistration _registration;

        /// <summary>The messages of the window.</summary>
        private readonly IDisposable _messages;

        /// <summary>The number of changes of other items.</summary>
        private int _others;

        /// <summary>Initializes a new instance of the <see cref="RealRegistration"/> class.</summary>
        /// <param name="filter">The requested changes.</param>
        /// <param name="path">The path of the expected item.</param>
        internal RealRegistration(ShellChangeFilter filter, string path)
        {
            _registration = new(new WindowsShellChangeApi(), filter);
            _ = _changes.Subscribe(change => Add(change, path), error => _expected.TrySetException(error));
            _messages = SharedMessageWindow.ObserveWindowMessages(
                handle =>
                {
                    _ = TaskbarCreatedMessage.Allow((IntPtr)handle, _registration.Message);
                    _registration.Attach(handle);
                    _ = _isRegistered.TrySetResult(true);
                },
                _ => _registration.Detach()).Subscribe(message => _registration.Receive(message, _changes), error => _isRegistered.TrySetException(error));
        }

        /// <summary>Gets the first change of the expected item.</summary>
        internal Task<ShellChange> Expected => _expected.Task;

        /// <summary>Gets the number of changes of other items.</summary>
        internal int Others => Volatile.Read(ref _others);

        /// <inheritdoc />
        public void Dispose()
        {
            _messages.Dispose();
            _registration.Dispose();
            _changes.Dispose();
        }

        /// <summary>Waits until the window is registered.</summary>
        /// <returns>The wait, which fails when Windows refused the registration.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Task<bool> WaitForWindowAsync() => TaskTimeout.WithinAsync(_isRegistered.Task, Timeout);

        /// <summary>Keeps the change of the expected item and counts the other ones.</summary>
        /// <param name="change">The change.</param>
        /// <param name="path">The path of the expected item.</param>
        private void Add(ShellChange change, string path)
        {
            if (string.Equals(change.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                _ = _expected.TrySetResult(change);
                return;
            }

            _ = Interlocked.Increment(ref _others);
        }
    }

    /// <summary>Stands in for the shared message window.</summary>
    private sealed class TestWindow : IDisposable
    {
        /// <summary>Restores the native window.</summary>
        private readonly IDisposable _scope;

        /// <summary>Initializes a new instance of the <see cref="TestWindow"/> class.</summary>
        /// <param name="handle">The first handle, or zero for no window.</param>
        internal TestWindow(nint handle)
        {
            Handles = new(handle);
            _scope = SharedMessageWindow.OverrideStreamsForTesting(Messages, Handles, handle);
        }

        /// <summary>Gets the messages.</summary>
        internal ManualObservable<WindowMessage> Messages { get; } = new();

        /// <summary>Gets the handles.</summary>
        internal BehaviorSignal<nint> Handles { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            _scope.Dispose();
            Messages.Dispose();
            Handles.Dispose();
        }

        /// <summary>Observes the changes of a shell.</summary>
        /// <param name="shell">The shell.</param>
        /// <param name="filter">The requested changes.</param>
        /// <returns>The changes.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static IObservable<ShellChange> Observe(FakeShellChangeApi shell, ShellChangeFilter filter) =>
            ShellChangeMonitor.Create(SharedMessageWindow.ObserveWindowMessages, shell, filter);

        /// <summary>Sends a message.</summary>
        /// <param name="number">The message number.</param>
        /// <param name="wordParameter">The first parameter.</param>
        /// <param name="longParameter">The second parameter.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Send(uint number, nint wordParameter, nint longParameter) =>
            Messages.OnNext(new(Handles.Value, (WindowsMessages)number, wordParameter, longParameter));
    }
}
