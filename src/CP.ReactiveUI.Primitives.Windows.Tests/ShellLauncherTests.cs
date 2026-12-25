// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that targets open, that each outcome is reported, and that Explorer shows items.</summary>
public sealed class ShellLauncherTests
{
    /// <summary>The path of a folder that no test opens.</summary>
    private const string SampleFolder = @"C:\Folder";

    /// <summary>The name of the first file.</summary>
    private const string FileA = "a.txt";

    /// <summary>The name of the second file.</summary>
    private const string FileB = "b.txt";

    /// <summary>The Windows error for a missing file.</summary>
    private const int FileNotFound = 2;

    /// <summary>The Windows error for a missing folder.</summary>
    private const int PathNotFound = 3;

    /// <summary>The Windows error for a denied access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a share on a computer that does not exist.</summary>
    private const int NetworkPathNotFound = 53;

    /// <summary>The Windows error for a share that does not exist.</summary>
    private const int NetworkNameNotFound = 67;

    /// <summary>The Windows error for a name that no file can have.</summary>
    private const int InvalidName = 123;

    /// <summary>The Windows error for a path that no file can have.</summary>
    private const int InvalidPath = 161;

    /// <summary>The Windows error for a file type without an application.</summary>
    private const int NoAssociation = 1155;

    /// <summary>The Windows error for an operation that the user cancelled.</summary>
    private const int Cancelled = 1223;

    /// <summary>The flags of every launch: a process handle, and no return before the launch ended.</summary>
    private const uint BasicMask = 0x140;

    /// <summary>The flag that hides the error messages of Windows.</summary>
    private const uint NoErrorMessages = 0x400;

    /// <summary>The flag for a target that is an identifier list.</summary>
    private const uint UseIdentifierList = 0x4;

    /// <summary>The flag that takes the action from the shortcut menu.</summary>
    private const uint InvokeIdentifierList = 0xC;

    /// <summary>The size of the native structure in a 64-bit process.</summary>
    private const int NativeSize = 112;

    /// <summary>The positions of the fields of SHELLEXECUTEINFOW in a 64-bit process.</summary>
    private static readonly int[] FieldOffsets = [0, 4, 8, 16, 24, 32, 40, 48, 56, 64, 72, 80, 88, 96, 104];

    /// <summary>The longest wait for Windows.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Verifies Windows reports a missing file.</summary>
    /// <param name="path">The path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"C:\CP.ReactiveUI.Primitives.Windows\missing.txt")]
    [Arguments("missing CP.ReactiveUI.Primitives.Windows.txt")]
    public async Task Open_MissingFile_ReportsNotFoundAsync(string path)
    {
        var result = ShellLauncher.Open(path);

        await Assert.That(result.Status).IsEqualTo(ShellLaunchStatus.NotFound);
        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.ErrorCode).IsBetween(FileNotFound, PathNotFound);
        await Assert.That(result.Message).IsEqualTo(new NativeWin32Exception(result.ErrorCode).Message);
        await Assert.That(result.ProcessId).IsNull();
    }

    /// <summary>Verifies an address, a name of the shell and a name that no file can have open nothing. They are results and not exceptions.</summary>
    /// <param name="path">The path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("https://example.com/page")]
    [Arguments("shell:startup")]
    [Arguments("a|b.txt")]
    public async Task Open_InvalidName_ReportsFailureAsync(string path)
    {
        var result = ShellLauncher.Open(path);

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Status is ShellLaunchStatus.NotFound or ShellLaunchStatus.Failed).IsTrue();
        await Assert.That(result.ErrorCode).IsNotEqualTo(Zero);
        await Assert.That(result.ProcessId).IsNull();
    }

    /// <summary>Verifies a script runs, and that a path without an extension starts neither the script nor the program with this name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_Script_RunsOnlyWithItsOwnPathAsync()
    {
        const string MarkerName = "done.txt";
        using var folder = ProcessTestFolder.Create();
        var script = folder.Write("tool.cmd", $"@echo done>\"%~dp0{MarkerName}\"\r\n");
        File.Copy(Path.Combine(Environment.SystemDirectory, "hostname.exe"), Path.Combine(folder.FullPath, "program.exe"));

        await Assert.That(ShellLauncher.Open(Path.Combine(folder.FullPath, "program")).Status).IsEqualTo(ShellLaunchStatus.NotFound);
        await Assert.That(ShellLauncher.Open(Path.Combine(folder.FullPath, "tool")).Status).IsEqualTo(ShellLaunchStatus.NotFound);
        await Assert.That(File.Exists(Path.Combine(folder.FullPath, MarkerName))).IsFalse();
        var opened = ShellLauncher.Open(script);

        await Assert.That(opened.Message).IsEmpty();
        await Assert.That(opened.Status).IsEqualTo(ShellLaunchStatus.Started);
        await Assert.That(SpinWait.SpinUntil(() => new FileInfo(Path.Combine(folder.FullPath, MarkerName)) is { Exists: true, Length: > 0 }, Timeout)).IsTrue();
    }

    /// <summary>Verifies Windows gets the item of the path, which is released, and that a missing item starts nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_Path_PassesItemAsync()
    {
        const string MissingPath = @"C:\missing";
        var api = new FakeShellLaunchApi { FailingPath = MissingPath, Outcome = new(true, Zero, Two) };
        ShellLaunchResult opened;
        ShellLaunchResult missing;
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            opened = ShellLauncher.Open($@"{SampleFolder}\..\{FileA}");
            missing = ShellLauncher.Open(MissingPath);
        }

        await Assert.That(opened.ProcessId).IsEqualTo(Two);
        await Assert.That(missing.Status).IsEqualTo(ShellLaunchStatus.NotFound);
        await Assert.That(missing.ErrorCode).IsEqualTo(FileNotFound);
        await Assert.That(api.ParsedPaths).IsEquivalentTo([$@"C:\{FileA}", MissingPath]);
        await Assert.That(api.Requests.Count).IsEqualTo(One);
        await Assert.That(api.Requests[Zero]).IsEqualTo(new(null, null, string.Empty, null, ShowWindowCommands.Normal, Zero, ShowsErrors: false) { Item = new(One) });
        await Assert.That(api.Requests[Zero].Mask).IsEqualTo(BasicMask | NoErrorMessages | UseIdentifierList);
        await Assert.That(api.Released).IsEquivalentTo([One]);
        await Assert.That(api.Apartments).IsEquivalentTo([ApartmentState.STA]);
    }

    /// <summary>Verifies a file without an application is a result. Windows can also ask the user for an application, which the test closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_UnknownFileType_ReportsResultAsync()
    {
        using var folder = ProcessTestFolder.Create();
        var choosers = FindChoosers();
        var result = ShellLauncher.Open(folder.Write($"a.{Guid.NewGuid():N}", "text"));
        if (result.IsSuccess)
        {
            await CloseChooserAsync(choosers);
        }

        await Assert.That(result.Status).IsEqualTo(result.ErrorCode switch
        {
            Zero => ShellLaunchStatus.Started,
            NoAssociation => ShellLaunchStatus.NoAssociation,
            _ => ShellLaunchStatus.Failed,
        });
    }

    /// <summary>Verifies a real program gets its arguments and its working folder, and that its process is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_Program_RunsWithArgumentsAndFolderAsync()
    {
        using var folder = ProcessTestFolder.Create();
        var result = new ShellLaunchBuilder(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
            .WithArguments("/d", "/c", "cd>folder.txt")
            .WithWorkingDirectory(folder.FullPath)
            .WithWindowState(ShowWindowCommands.Hide)
            .Start();

        await Assert.That(result.Message).IsEmpty();
        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.ErrorCode).IsEqualTo(Zero);
        await Assert.That(result.ProcessId).IsNotNull();
        await Assert.That(WaitForExit(result.ProcessId!.Value)).IsTrue();
        await Assert.That(folder.Read("folder.txt")).EndsWith(Path.GetFileName(folder.FullPath));
    }

    /// <summary>Verifies each answer of Windows has its status.</summary>
    /// <param name="errorCode">The Windows error.</param>
    /// <param name="expected">The expected status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(FileNotFound, ShellLaunchStatus.NotFound)]
    [Arguments(PathNotFound, ShellLaunchStatus.NotFound)]
    [Arguments(NetworkPathNotFound, ShellLaunchStatus.NotFound)]
    [Arguments(NetworkNameNotFound, ShellLaunchStatus.NotFound)]
    [Arguments(InvalidName, ShellLaunchStatus.NotFound)]
    [Arguments(InvalidPath, ShellLaunchStatus.NotFound)]
    [Arguments(AccessDenied, ShellLaunchStatus.AccessDenied)]
    [Arguments(NoAssociation, ShellLaunchStatus.NoAssociation)]
    [Arguments(Cancelled, ShellLaunchStatus.Cancelled)]
    [Arguments(Zero, ShellLaunchStatus.Failed)]
    [Arguments(One, ShellLaunchStatus.Failed)]
    [Arguments(Four, ShellLaunchStatus.Failed)]
    [Arguments(Fifty, ShellLaunchStatus.Failed)]
    [Arguments(Hundred, ShellLaunchStatus.Failed)]
    [Arguments(int.MaxValue, ShellLaunchStatus.Failed)]
    public async Task Start_Failure_HasStatusAsync(int errorCode, ShellLaunchStatus expected)
    {
        var api = new FakeShellLaunchApi { Outcome = new(false, errorCode, One) };
        var result = new ShellLaunchBuilder("setup").Start(api);

        await Assert.That(result.Status).IsEqualTo(expected);
        await Assert.That(result.ErrorCode).IsEqualTo(errorCode);
        await Assert.That(result.Message).IsNotEmpty();
        await Assert.That(result.ProcessId).IsNull();
        await Assert.That(result.IsSuccess).IsFalse();
    }

    /// <summary>Verifies a launch without a process is a success, and that an old error of the thread is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_RunningApplication_HasNoProcessAsync()
    {
        var builder = new ShellLaunchBuilder(FileA);
        var reused = builder.Start(new FakeShellLaunchApi { Outcome = new(true, AccessDenied, Zero) });
        var started = builder.Start(new FakeShellLaunchApi { Outcome = new(true, Zero, Two) });

        await Assert.That(reused.Status).IsEqualTo(ShellLaunchStatus.Started);
        await Assert.That(reused.ErrorCode).IsEqualTo(Zero);
        await Assert.That(reused.Message).IsEmpty();
        await Assert.That(reused.ProcessId).IsNull();
        await Assert.That(started.ProcessId).IsEqualTo(Two);
    }

    /// <summary>Verifies the builder passes each value on a single-threaded apartment thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_ConfiguredBuilder_PassesEachValueAsync()
    {
        var api = new FakeShellLaunchApi();
        var builder = new ShellLaunchBuilder("https://example.com/?a=b|c")
            .WithVerb("Properties")
            .WithArguments("a b", "c")
            .WithWorkingDirectory(@"C:\Work")
            .WithWindowState(ShowWindowCommands.Maximize)
            .WithOwner(new(Three))
            .WithErrorDialogs();
        _ = await Task.Run(() => builder.Start(api));
        _ = new ShellLaunchBuilder("notepad").Start(api);

        await Assert.That(api.Requests[Zero]).IsEqualTo(new(
            "https://example.com/?a=b|c",
            "Properties",
            "\"a b\" c",
            @"C:\Work",
            ShowWindowCommands.Maximize,
            Three,
            ShowsErrors: true));
        await Assert.That(api.Requests[Zero].Mask).IsEqualTo(BasicMask | InvokeIdentifierList);
        await Assert.That(api.Requests[One]).IsEqualTo(new("notepad", null, string.Empty, null, ShowWindowCommands.Normal, Zero, ShowsErrors: false));
        await Assert.That(api.Requests[One].Mask).IsEqualTo(BasicMask | NoErrorMessages);
        await Assert.That(api.Apartments.TrueForAll(static apartment => apartment == ApartmentState.STA)).IsTrue();
    }

    /// <summary>Verifies a full path is normalized, and that a text in another form is passed unchanged.</summary>
    /// <param name="target">The target of the builder.</param>
    /// <param name="expected">The target for Windows, where a star stands for the current drive.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"C:\Folder\..\a.txt", @"C:\a.txt")]
    [Arguments("C:/a.txt", @"C:\a.txt")]
    [Arguments(@"\\server\share\x\..\a.txt", @"\\server\share\a.txt")]
    [Arguments("/a.txt", @"*\a.txt")]
    [Arguments("a", "a")]
    [Arguments(@"Folder\..\a.txt", @"Folder\..\a.txt")]
    [Arguments("mailto:a@example.com", "mailto:a@example.com")]
    public async Task Start_Target_NormalizesOnlyFullPathsAsync(string target, string expected)
    {
        var api = new FakeShellLaunchApi();
        _ = new ShellLaunchBuilder(target).Start(api);

        await Assert.That(api.Requests[Zero].Target).IsEqualTo(expected.Replace("*", Environment.CurrentDirectory.Substring(Zero, Two)));
    }

    /// <summary>Verifies only addresses of web pages open in the browser, in their escaped form.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenWebPage_Address_AcceptsOnlyWebPagesAsync()
    {
        var api = new FakeShellLaunchApi();
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            await Assert.That(ShellLauncher.OpenWebPage(new("https://example.com/a \"b\"")).IsSuccess).IsTrue();
            await Assert.That(ShellLauncher.OpenWebPage(new("http://example.com")).IsSuccess).IsTrue();
            Uri[] refused =
            [
                new("file:///C:/Windows/System32/cmd.exe"),
                new("ftp://example.com"),
                new("mailto:a@example.com"),
                new("page.html", UriKind.Relative),
            ];
            foreach (var address in refused)
            {
                await Assert.That(() => ShellLauncher.OpenWebPage(address)).ThrowsExactly<ArgumentException>();
            }

            await Assert.That(static () => ShellLauncher.OpenWebPage(null!)).Throws<ArgumentNullException>();
        }

        await Assert.That(api.Requests.ConvertAll(static request => request.Target!)).IsEquivalentTo(["https://example.com/a%20%22b%22", "http://example.com/"]);
        await Assert.That(ShellLauncher.Api).IsNotSameReferenceAs(api);
    }

    /// <summary>Verifies the verb and the arguments of an elevated start, and that a refusal is a result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsAdministrator_Refused_ReportsCancelledAsync()
    {
        var api = new FakeShellLaunchApi { Outcome = new(false, Cancelled, Zero) };
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            await Assert.That(ShellLauncher.RunAsAdministrator(@"C:\Tools\setup.exe", "--repair", "All users").Status).IsEqualTo(ShellLaunchStatus.Cancelled);
        }

        await Assert.That(api.Requests[Zero].Target).IsEqualTo(@"C:\Tools\setup.exe");
        await Assert.That(api.Requests[Zero].Verb).IsEqualTo("runas");
        await Assert.That(api.Requests[Zero].Arguments).IsEqualTo("--repair \"All users\"");
    }

    /// <summary>Verifies wrong texts are refused before Windows sees them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongText_ThrowAsync()
    {
        var builder = new ShellLaunchBuilder("a");
        await Assert.That(static () => new ShellLaunchBuilder(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ShellLaunchBuilder(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new ShellLaunchBuilder("a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => builder.WithVerb("a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => builder.WithArguments("a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => builder.WithArguments(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => builder.WithWorkingDirectory("a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellLauncher.Open(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellLauncher.Open("a\0b")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellLauncher.ShowInExplorer(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellLauncher.ShowInExplorer(" ", "a")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellLauncher.ShowInExplorer("a", (string[])null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies an item must be a name inside the folder.</summary>
    /// <param name="itemName">The name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(".")]
    [Arguments("..")]
    [Arguments(@"a\b")]
    [Arguments("a/b")]
    [Arguments("a:b")]
    [Arguments("a\0b")]
    [Arguments("a|b")]
    [Arguments("a*")]
    public async Task ShowInExplorer_ItemThatIsNoName_ThrowsAsync(string? itemName)
    {
        var failure = await Assert.That(() => ShellLauncher.ShowInExplorer(@"C:\", "a", itemName!)).ThrowsExactly<ArgumentException>();

        await Assert.That(failure!.ParamName).IsEqualTo("itemNames");
    }

    /// <summary>Verifies one item is selected through its own list, which is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_OneItem_SelectsItAsync()
    {
        var api = new FakeShellLaunchApi();
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            ShellLauncher.ShowInExplorer($@"{SampleFolder}\{FileA}");
        }

        await Assert.That(api.ParsedPaths).IsEquivalentTo([$@"{SampleFolder}\{FileA}"]);
        await Assert.That(api.OpenedFolder).IsEqualTo(One);
        await Assert.That(api.SelectedItems).IsEmpty();
        await Assert.That(api.Released).IsEquivalentTo([One]);
    }

    /// <summary>Verifies several items are selected inside their folder, and all lists are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_SeveralItems_SelectsThemInTheirFolderAsync()
    {
        var api = new FakeShellLaunchApi();
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            ShellLauncher.ShowInExplorer(SampleFolder, FileA, FileB);
        }

        await Assert.That(api.ParsedPaths).IsEquivalentTo([SampleFolder, $@"{SampleFolder}\{FileA}", $@"{SampleFolder}\{FileB}"]);
        await Assert.That(api.OpenedFolder).IsEqualTo(One);
        await Assert.That(api.SelectedItems).IsEquivalentTo([Hundred + Two, Hundred + Three]);
        await Assert.That(api.Released).IsEquivalentTo([One, Two, Three]);
    }

    /// <summary>Verifies a missing item and a refusal of Explorer throw, and that nothing stays allocated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_NativeFailure_ThrowsAndReleasesAsync()
    {
        FakeShellLaunchApi[] failures =
        [
            new() { FailingPath = SampleFolder },
            new() { FailingPath = $@"{SampleFolder}\{FileB}" },
            new() { OpenResult = FakeShellLaunchApi.AccessDeniedResult },
        ];
        foreach (var api in failures)
        {
            using var replaced = ShellLauncher.OverrideApiForTesting(api);
            var failure = await Assert.That(static () => ShellLauncher.ShowInExplorer(SampleFolder, FileA, FileB)).ThrowsExactly<NativeWin32Exception>();

            await Assert.That(failure!.NativeErrorCode).IsEqualTo(api.OpenResult == Zero ? FileNotFound : AccessDenied);
            await Assert.That(api.Released.Count).IsEqualTo(api.Created);
        }

        var single = new FakeShellLaunchApi { OpenResult = FakeShellLaunchApi.AccessDeniedResult };
        using (ShellLauncher.OverrideApiForTesting(single))
        {
            await Assert.That(static () => ShellLauncher.ShowInExplorer(SampleFolder)).ThrowsExactly<NativeWin32Exception>();
        }

        await Assert.That(single.Released).IsEquivalentTo([One]);
    }

    /// <summary>Verifies an empty list opens the folder itself, and that a failure is thrown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_NoItems_OpensFolderAsync()
    {
        var api = new FakeShellLaunchApi();
        using (ShellLauncher.OverrideApiForTesting(api))
        {
            ShellLauncher.ShowInExplorer(SampleFolder, []);
            api.Outcome = new(false, PathNotFound, Zero);
            var failure = await Assert.That(static () => ShellLauncher.ShowInExplorer(SampleFolder, [])).ThrowsExactly<NativeWin32Exception>();

            await Assert.That(failure!.NativeErrorCode).IsEqualTo(PathNotFound);
        }

        await Assert.That(api.ParsedPaths).IsEquivalentTo([SampleFolder, SampleFolder]);
        await Assert.That(api.Requests.ConvertAll(static request => request.Item.ToInt32())).IsEquivalentTo([One, Two]);
        await Assert.That(api.OpenedFolder).IsEqualTo(Zero);
    }

    /// <summary>Verifies Windows reports a missing item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_MissingItem_ReportsWindowsErrorAsync()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var failure = await Assert.That(() => ShellLauncher.ShowInExplorer(missing)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsBetween(FileNotFound, PathNotFound);
    }

    /// <summary>
    /// Verifies the real functions show one item and two items. Whether Explorer can open a window depends on the session, so both the
    /// window and an error are right. The test closes the window.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowInExplorer_RealItems_OpensWindowOrReportsErrorAsync()
    {
        using var folder = ProcessTestFolder.Create();
        var first = folder.Write(FileA, FileA);
        _ = folder.Write(FileB, FileB);
        NativeWin32Exception? single = null;
        NativeWin32Exception? several = null;
        try
        {
            single = await TaskTimeout.WithinAsync(Task.Run(() => TryShow(() => ShellLauncher.ShowInExplorer(first))), Timeout);
            several = await TaskTimeout.WithinAsync(Task.Run(() => TryShow(() => ShellLauncher.ShowInExplorer(folder.FullPath, FileA, FileB))), Timeout);
        }
        finally
        {
            if (single is null || several is null)
            {
                await CloseWindowsAsync(folder.Name);
            }
        }

        await Assert.That(single?.NativeErrorCode).IsNotEqualTo(Zero);
        await Assert.That(several?.NativeErrorCode).IsNotEqualTo(Zero);
    }

    /// <summary>Verifies the native structure has the size and the order of the Windows header.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShellExecuteInfo_Layout_MatchesWindowsAsync()
    {
        var (size, fields) = ReadLayout();

        await Assert.That(size).IsEqualTo(IntPtr.Size == Eight ? NativeSize : Fifteen * Four);
        await Assert.That(fields).IsEquivalentTo([One, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Eleven, Twelve, Thirteen, Fourteen]);
    }

    /// <summary>Writes 1, 2, 3 and so on to the native positions of the fields after the size, and reads them through the structure.</summary>
    /// <returns>The size of the structure and the numbers of its fields.</returns>
    private static unsafe (int Size, List<int> Fields) ReadLayout()
    {
        ShellExecuteInfo info = default;
        for (var index = 1; index < FieldOffsets.Length; index++)
        {
            *(int*)((byte*)&info + (IntPtr.Size == Eight ? FieldOffsets[index] : index * sizeof(int))) = index;
        }

        return (sizeof(ShellExecuteInfo) + checked((int)info.Size),
        [
            (int)info.Mask,
            (int)info.Owner.Value,
            (int)info.Verb.Value,
            (int)info.File.Value,
            (int)info.Parameters.Value,
            (int)info.Directory.Value,
            info.Show,
            (int)info.Instance.Value,
            (int)info.IdentifierList.Value,
            (int)info.ClassName.Value,
            (int)info.ClassKey.Value,
            (int)info.HotKey,
            (int)info.IconOrMonitor.Value,
            (int)info.Process.Value,
        ]);
    }

    /// <summary>Waits for the end of a process that can be gone already.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>Whether the process ended in time.</returns>
    private static bool WaitForExit(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.WaitForExit((int)Timeout.TotalMilliseconds);
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Runs a call and returns its exception.</summary>
    /// <param name="show">The call.</param>
    /// <returns>The exception, or null.</returns>
    private static NativeWin32Exception? TryShow(Action show)
    {
        try
        {
            show();
            return null;
        }
        catch (NativeWin32Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Closes the Explorer windows of a folder, which can appear a moment after the call. A session without Explorer has none.</summary>
    /// <param name="folderName">The name of the folder, which is a part of the title.</param>
    /// <returns>A task representing the operation.</returns>
    private static async Task CloseWindowsAsync(string folderName)
    {
        const int Attempts = 100;
        const int QuietAttempts = 10;
        var isFound = false;
        var quietAttempts = 0;
        for (var attempt = 0; attempt < Attempts && quietAttempts < QuietAttempts; attempt++)
        {
            await Task.Delay(Hundred);
            List<IntPtr> windows = [.. WindowsEnumerator.EnumerateWindowHandles(null!, window => ShowsFolder(window, folderName))];
            windows.ForEach(static window => _ = PInvoke.PostMessage((HWND)window, (uint)WindowsMessages.WM_CLOSE, default, default));
            isFound |= windows.Count != 0;
            quietAttempts = isFound && windows.Count == 0 ? quietAttempts + 1 : 0;
        }
    }

    /// <summary>
    /// Checks whether Explorer shows a folder in a window. Other windows are not asked for their text, because a window of this process
    /// whose thread is busy would not answer.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="folderName">The name of the folder, which is a part of the title.</param>
    /// <returns><see langword="true"/> for the window of the folder.</returns>
    private static bool ShowsFolder(IntPtr window, string folderName) =>
        User32Api.GetClassname(window) == "CabinetWClass" && User32Api.GetTextFromWindow(window)?.Contains(folderName) == true;

    /// <summary>Finds the windows in which Windows asks the user for an application.</summary>
    /// <returns>The identifiers of their processes.</returns>
    private static HashSet<int> FindChoosers()
    {
        HashSet<int> identifiers = [];
        foreach (var process in Process.GetProcessesByName("OpenWith"))
        {
            using (process)
            {
                _ = identifiers.Add(process.Id);
            }
        }

        return identifiers;
    }

    /// <summary>Ends the window that a launch opened to ask for an application. It can appear a moment after the launch.</summary>
    /// <param name="earlier">The windows from before the launch, which stay open.</param>
    /// <returns>A task representing the operation.</returns>
    private static async Task CloseChooserAsync(HashSet<int> earlier)
    {
        const int Attempts = 100;
        HashSet<int> choosers = [];
        for (var attempt = 0; attempt < Attempts && choosers.Count == 0; attempt++)
        {
            await Task.Delay(Hundred);
            choosers = FindChoosers();
            choosers.ExceptWith(earlier);
        }

        foreach (var identifier in choosers)
        {
            using var process = Process.GetProcessById(identifier);
            process.Kill();
        }
    }
}
