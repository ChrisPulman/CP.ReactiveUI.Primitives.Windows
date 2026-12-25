// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the values of a shortcut file with real files and with a replaced shell link.</summary>
public sealed class ShellShortcutTests
{
    /// <summary>The name of the shortcut file.</summary>
    private const string FileName = "Test.lnk";

    /// <summary>A target that does not have to exist.</summary>
    private const string Target = @"C:\Program Files\Contoso\Sync.exe";

    /// <summary>Another target that does not have to exist.</summary>
    private const string OtherTarget = @"C:\Other.exe";

    /// <summary>The parameter for the target.</summary>
    private const string TargetParameter = "targetPath";

    /// <summary>The parameter for the shortcut file.</summary>
    private const string PathParameter = "shortcutPath";

    /// <summary>The position of the native method that loads a file.</summary>
    private const int LoadSlot = 5;

    /// <summary>The position of the native method that saves a file.</summary>
    private const int SaveSlot = 6;

    /// <summary>The position of the native method that sets the target.</summary>
    private const int SetPathSlot = 20;

    /// <summary>The Application User Model ID of the tests.</summary>
    private const string ApplicationId = "CP.ReactiveUI.Primitives.Windows.Tests";

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The native result for a refused access.</summary>
    private const int AccessDeniedResult = unchecked((int)0x80070005);

    /// <summary>The native result for a missing interface.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The keyboard shortcut Ctrl+Alt+K.</summary>
    private const ushort Hotkey = 0x064B;

    /// <summary>The number of methods of the native shell link.</summary>
    private const int ShellLinkSlots = 21;

    /// <summary>The references of the fake shell link and its three other interfaces when everything is released.</summary>
    private const string OneReferenceEach = "1 1 1 1";

    /// <summary>The number of methods of the native file.</summary>
    private const int PersistFileSlots = 9;

    /// <summary>Reads a text into a buffer.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The buffer.</param>
    /// <param name="length">The size of the buffer.</param>
    /// <param name="data">Not used.</param>
    /// <param name="flags">The options.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadPathCall(IntPtr self, IntPtr text, int length, IntPtr data, uint flags);

    /// <summary>Sets a text.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The text.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetTextCall(IntPtr self, IntPtr text);

    /// <summary>Loads or saves a file.</summary>
    /// <param name="self">The object.</param>
    /// <param name="path">The path.</param>
    /// <param name="option">The mode, or whether the path is remembered.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int UseFileCall(IntPtr self, IntPtr path, int option);

    /// <summary>Verifies all values come back from a real shortcut file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Save_AllValues_LoadReturnsThemAsync()
    {
        using var folder = new TestFolder();
        var path = folder.GetPath(FileName);
        new ShellShortcut(Target)
            .WithArguments("--background \"two words\"")
            .WithWorkingDirectory(@"C:\Program Files\Contoso")
            .WithDescription("Starts the synchronization")
            .WithIcon(@"%SystemRoot%\System32\shell32.dll", Three)
            .WithWindowState(ShowWindowCommands.ShowMinNoActivation)
            .WithApplicationUserModelId(ApplicationId)
            .WithRunAsAdministrator(true)
            .Save(path);
        var saved = ShellShortcut.Load(path);

        await Assert.That(Expand(saved.TargetPath)).IsEqualTo(Target).IgnoringCase();
        await Assert.That(saved.Arguments).IsEqualTo("--background \"two words\"");
        await Assert.That(Expand(saved.WorkingDirectory)).IsEqualTo(@"C:\Program Files\Contoso");
        await Assert.That(saved.Description).IsEqualTo("Starts the synchronization");
        await Assert.That(Expand(saved.IconPath)).IsEqualTo(Path.Combine(Environment.SystemDirectory, "shell32.dll")).IgnoringCase();
        await Assert.That(saved.IconIndex).IsEqualTo(Three);
        await Assert.That(saved.WindowState).IsEqualTo(ShowWindowCommands.ShowMinNoActivation);
        await Assert.That(saved.ApplicationUserModelId).IsEqualTo(ApplicationId);
        await Assert.That(saved.RunsAsAdministrator).IsTrue();
    }

    /// <summary>Verifies a new shortcut has only a target, whose environment variables stay in the file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Save_OnlyTarget_KeepsEnvironmentVariablesAsync()
    {
        using var folder = new TestFolder();
        var path = folder.GetPath(FileName);
        new ShellShortcut(@"%SystemRoot%\System32\cmd.exe").Save(path);
        var saved = ShellShortcut.Load(path);

        await Assert.That(saved.TargetPath).StartsWith("%");
        await Assert.That(Expand(saved.TargetPath)).IsEqualTo(Path.Combine(Environment.SystemDirectory, "cmd.exe")).IgnoringCase();
        await Assert.That($"{saved.Arguments}{saved.WorkingDirectory}{saved.Description}{saved.IconPath}{saved.ApplicationUserModelId}").IsEqualTo(string.Empty);
        await Assert.That(saved.IconIndex).IsEqualTo(0);
        await Assert.That(saved.WindowState).IsEqualTo(ShowWindowCommands.Normal);
        await Assert.That(saved.RunsAsAdministrator).IsFalse();
    }

    /// <summary>Verifies saving over a file replaces the values of the class and keeps the keyboard shortcut, which the class does not know.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Save_ExistingFile_KeepsUnknownValuesAsync()
    {
        using var folder = new TestFolder();
        var path = folder.GetPath(FileName);
        var first = new ShellShortcut(Target).WithIcon(Target, One).WithApplicationUserModelId(ApplicationId).WithRunAsAdministrator(true);
        first.Save(path);
        _ = AccessHotkey(path, Hotkey);
        first.WithTarget(OtherTarget)
            .WithIcon(string.Empty, 0).WithRunAsAdministrator(false).WithWindowState(ShowWindowCommands.Maximize).Save(path);
        var changed = ShellShortcut.Load(path);
        new ShellShortcut(OtherTarget).Save(path);
        var reset = ShellShortcut.Load(path);

        await Assert.That(Expand(changed.TargetPath)).IsEqualTo(OtherTarget).IgnoringCase();
        await Assert.That(changed.IconPath).IsEqualTo(string.Empty);
        await Assert.That(changed.RunsAsAdministrator).IsFalse();
        await Assert.That(changed.WindowState).IsEqualTo(ShowWindowCommands.Maximize);
        await Assert.That(changed.ApplicationUserModelId).IsEqualTo(ApplicationId);
        await Assert.That(reset.ApplicationUserModelId).IsEqualTo(string.Empty);
        await Assert.That(AccessHotkey(path, 0)).IsEqualTo(Hotkey);
    }

    /// <summary>Verifies a With method changes a copy only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_Value_DoesNotChangeOriginalAsync()
    {
        var original = new ShellShortcut(Target);
        var changed = original.WithTarget(@"C:\Folder\..\Other.exe").WithArguments("a");

        await Assert.That((original.TargetPath, original.Arguments)).IsEqualTo((Target, string.Empty));
        await Assert.That((changed.TargetPath, changed.Arguments)).IsEqualTo((OtherTarget, "a"));
    }

    /// <summary>Verifies a missing file and a file with other content are reported as Windows errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_MissingOrDamagedFile_ThrowsAsync()
    {
        using var folder = new TestFolder();
        var path = folder.GetPath(FileName);
        await Assert.That(() => ShellShortcut.Load(path)).ThrowsExactly<NativeWin32Exception>();

        WriteText(path);
        await Assert.That(() => ShellShortcut.Load(path)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(() => new ShellShortcut(Target).Save(path)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(() => new ShellShortcut(Target).Save(folder.GetPath(@"Missing\Test.lnk"))).ThrowsExactly<NativeWin32Exception>();
    }

    /// <summary>Verifies wrong values are refused with the name of the parameter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_WrongValue_ThrowsAsync()
    {
        const string Cut = "a\0b";
        var shortcut = new ShellShortcut(Target);
        (string Parameter, Action Call)[] calls =
        [
            (TargetParameter, static () => _ = new ShellShortcut("notepad.exe")),
            (TargetParameter, static () => _ = new ShellShortcut(" ")),
            (TargetParameter, static () => _ = new ShellShortcut("C:Sync.exe")),
            (TargetParameter, () => shortcut.WithTarget(@"\Contoso\Sync.exe")),
            (TargetParameter, () => shortcut.WithTarget(Cut)),
            ("arguments", () => shortcut.WithArguments(Cut)),
            ("directory", () => shortcut.WithWorkingDirectory(Cut)),
            ("description", () => shortcut.WithDescription(Cut)),
            ("path", () => shortcut.WithIcon(Cut, 0)),
            ("applicationUserModelId", () => shortcut.WithApplicationUserModelId("two words")),
            ("applicationUserModelId", () => shortcut.WithApplicationUserModelId(Cut)),
            (PathParameter, static () => ShellShortcut.Load(@"C:\Test.txt")),
            (PathParameter, static () => ShellShortcut.Load("a\0b.lnk")),
            (PathParameter, () => shortcut.Save(@"C:\Test")),
        ];
        foreach (var (parameter, call) in calls)
        {
            var exception = await Assert.That(call).ThrowsExactly<ArgumentException>();
            await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        }

        await Assert.That(() => shortcut.WithArguments(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => shortcut.WithWindowState(ShowWindowCommands.Hide)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => new ShellShortcut(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies a target that is not a file is empty, stays in its file, and cannot be written to a new file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Save_WithoutTargetPath_NeedsExistingFileAsync()
    {
        using var folder = new TestFolder();
        var path = folder.GetPath(FileName);
        var store = new ShellShortcutStore(static () => throw new InvalidOperationException("The shell link is not needed."));

        var exception = await Assert.That(() => store.Save(path, new())).ThrowsExactly<InvalidOperationException>();

        await Assert.That(exception!.Message).Contains("target path");
        await Assert.That(File.Exists(path)).IsFalse();
    }

    /// <summary>Verifies the order in which a file is written, and that an unchanged target and an unchanged ID are not written again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_FakeShellLink_WritesOnlyChangedTargetAndIdAsync()
    {
        const int OtherFlag = 0x80;
        const int RunAsFlag = 0x2000;
        using var folder = new TestFolder();
        using var link = new FakeShellLink { Flags = OtherFlag };
        var path = folder.GetPath(FileName);
        var store = new ShellShortcutStore(() => TakeReference(link.Pointer));
        ShellShortcutData data = new()
        {
            TargetPath = Target,
            Arguments = "arguments",
            WorkingDirectory = "folder",
            Description = "description",
            IconPath = "icon",
            IconIndex = Two,
            WindowState = ShowWindowCommands.Maximize,
            ApplicationUserModelId = ApplicationId,
            RunsAsAdministrator = true,
        };
        store.Save(path, data);
        await Assert.That(string.Join(",", link.Actions)).IsEqualTo("Target,Arguments,Working folder,Description,Icon file,Id,commit,save Test.lnk");
        await Assert.That(link.Flags).IsEqualTo(OtherFlag | RunAsFlag);

        WriteText(path);
        link.Actions.Clear();
        await Assert.That(store.Load(path)).IsEqualTo(data);
        store.Save(path, data with { RunsAsAdministrator = false });
        await Assert.That(string.Join(",", link.Actions)).IsEqualTo("load Test.lnk,load for writing Test.lnk,Arguments,Working folder,Description,Icon file,save Test.lnk");
        await Assert.That(link.Flags).IsEqualTo(OtherFlag);

        link.Actions.Clear();
        store.Save(path, new() { TargetPath = Target });
        await Assert.That(string.Join(",", link.Actions)).IsEqualTo("load for writing Test.lnk,Arguments,Working folder,Description,Icon file,remove Id,commit,save Test.lnk");
        await Assert.That(link.References).IsEqualTo(OneReferenceEach);
    }

    /// <summary>Verifies a shortcut without a path can be written to a file whose target is no file, but not over another target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_NoTargetPath_NeverReplacesTargetAsync()
    {
        using var folder = new TestFolder();
        using var link = new FakeShellLink();
        var path = folder.GetPath(FileName);
        var store = new ShellShortcutStore(() => TakeReference(link.Pointer));
        WriteText(path);
        store.Save(path, new());
        await Assert.That(string.Join(",", link.Actions)).IsEqualTo("load for writing Test.lnk,Arguments,Working folder,Description,Icon file,save Test.lnk");

        store.Save(path, new() { TargetPath = Target });
        link.Actions.Clear();
        await Assert.That(() => store.Save(path, new())).ThrowsExactly<InvalidOperationException>();
        await Assert.That(string.Join(",", link.Actions)).IsEqualTo("load for writing Test.lnk");
        await Assert.That(link.References).IsEqualTo(OneReferenceEach);
    }

    /// <summary>Verifies missing values are empty texts, because Windows then does not write into the buffer, which has the text before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_FakeShellLinkWithoutValues_ReturnsEmptyTextsAsync()
    {
        using var link = new FakeShellLink();
        var store = new ShellShortcutStore(() => TakeReference(link.Pointer));

        await Assert.That(store.Load(FileName)).IsEqualTo(new());
        link.Texts["Target"] = Target;
        await Assert.That(store.Load(FileName)).IsEqualTo(new() { TargetPath = Target });
        await Assert.That(link.References).IsEqualTo(OneReferenceEach);
    }

    /// <summary>Verifies a failure of Windows is reported, and that the shell link and its file are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_NativeFailure_ThrowsAndReleasesAsync()
    {
        using var file = new ComObjectStub(
            IPersistFile.IID_Guid,
            PersistFileSlots,
            (LoadSlot, new UseFileCall(static (_, _, _) => 0)),
            (SaveSlot, new UseFileCall(static (_, _, _) => AccessDeniedResult)));
        using var link = new ComObjectStub(
            IShellLinkW.IID_Guid,
            ShellLinkSlots,
            (Three, new ReadPathCall(static (_, _, _, _, _) => One)),
            (SetPathSlot, new SetTextCall(static (_, _) => AccessDeniedResult)));
        link.Expose(IPersistFile.IID_Guid, file);

        using (var shortcut = new ShellShortcutLink(link.Pointer))
        {
            var written = await Assert.That(() => shortcut.Write(new() { TargetPath = Target })).ThrowsExactly<NativeWin32Exception>();
            var saved = await Assert.That(() => shortcut.Save(FileName)).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(written!.NativeErrorCode).IsEqualTo(AccessDenied);
            await Assert.That(saved!.NativeErrorCode).IsEqualTo(AccessDenied);
        }

        await Assert.That((link.References, file.References)).IsEqualTo((0, One));
    }

    /// <summary>Verifies a shell link without a needed interface is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Store_MissingInterface_ThrowsAsync()
    {
        using var link = new ComObjectStub(IShellLinkW.IID_Guid, ShellLinkSlots);
        var store = new ShellShortcutStore(() => link.Pointer);

        var exception = await Assert.That(() => store.Load(FileName)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(exception!.NativeErrorCode).IsEqualTo(NoInterface);
        await Assert.That(link.References).IsEqualTo(0);
    }

    /// <summary>Adds the reference that the store releases.</summary>
    /// <param name="link">The shell link.</param>
    /// <returns>The same shell link.</returns>
    private static IntPtr TakeReference(IntPtr link)
    {
        _ = Marshal.AddRef(link);
        return link;
    }

    /// <summary>Expands the environment variables that Windows can put into a path.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Expand(string path) => Environment.ExpandEnvironmentVariables(path);

    /// <summary>Writes a text file that is no shortcut.</summary>
    /// <param name="path">The file.</param>
    private static void WriteText(string path)
    {
        using var writer = File.CreateText(path);
        writer.Write("This is no shortcut.");
    }

    /// <summary>Reads the keyboard shortcut of a file, and changes it when a value is given.</summary>
    /// <param name="path">The file.</param>
    /// <param name="replacement">The new value, or zero.</param>
    /// <returns>The previous value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe ushort AccessHotkey(string path, ushort replacement) => ComApartment.Run(ApartmentState.STA, () =>
    {
        NativeError.ThrowIfFailed(ShellLink.CreateInstance<IShellLinkW>(out var link));
        NativeError.ThrowIfFailed(link->QueryInterface<IPersistFile>(out var file));
        NativeError.ThrowIfFailed(file->Load(path, STGM.STGM_READ));
        ushort current;
        NativeError.ThrowIfFailed(link->GetHotkey(&current));
        if (replacement != 0)
        {
            NativeError.ThrowIfFailed(link->SetHotkey(replacement));
            NativeError.ThrowIfFailed(file->Save(path, true));
        }

        _ = file->Release();
        _ = link->Release();
        return current;
    });

    /// <summary>A temporary folder that is deleted at the end.</summary>
    private sealed class TestFolder : IDisposable
    {
        /// <summary>The folder.</summary>
        private readonly DirectoryInfo _folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"Shortcuts {Guid.NewGuid():N}"));

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _folder.Delete(recursive: true);

        /// <summary>Gets the path of a file.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The full path.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal string GetPath(string name) => Path.Combine(_folder.FullName, name);
    }
}
