// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Security.AccessControl;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the registry values for the file types and URI schemes of an application.</summary>
public sealed class ApplicationAssociationsTests
{
    /// <summary>The name of the application.</summary>
    private const string Name = "Contoso Editor";

    /// <summary>The path of the program.</summary>
    private const string Program = @"C:\Contoso\Editor.exe";

    /// <summary>The extension of the tests.</summary>
    private const string Extension = ".contoso";

    /// <summary>The URI scheme of the tests.</summary>
    private const string Scheme = "contoso";

    /// <summary>The identifier of the file type.</summary>
    private const string DocumentId = "Contoso.Document.1";

    /// <summary>The identifier of the URI scheme.</summary>
    private const string LinkId = "Contoso.Link.1";

    /// <summary>The identifier of another application.</summary>
    private const string OtherId = "Other.Document.1";

    /// <summary>The identifier of the links of another application.</summary>
    private const string OtherLinkId = "Other.Link.1";

    /// <summary>The command of the program.</summary>
    private const string Command = "\"C:\\Contoso\\Editor.exe\" \"%1\"";

    /// <summary>The value that marks a key as a URI scheme.</summary>
    private const string ProtocolValue = "URL Protocol";

    /// <summary>The place of the list of applications.</summary>
    private const string RegisteredPlace = "Registered";

    /// <summary>The longest time to wait for a change.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies every value that Windows needs, and that nothing is left after the removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_NewAssociations_WritesAllValuesAsync()
    {
        using var root = new TemporaryRoot();
        var associations = root.CreateAssociations(Program);
        await Assert.That(associations.ApplicationName).IsEqualTo(Name);
        await Assert.That(associations.IsRegistered()).IsFalse();
        await Assert.That(root.ReadAll()).IsEmpty();

        associations.Register();

        await Assert.That(root.ReadAll()).IsEquivalentTo(
        [
            $"Classes|{Extension}||{DocumentId}",
            $@"Classes|{Extension}\OpenWithProgids|{DocumentId}|None",
            $"Classes|{DocumentId}||Contoso Document",
            $@"Classes|{DocumentId}\DefaultIcon||{Program},0",
            $@"Classes|{DocumentId}\shell\open\command||{Command}",
            $"Classes|{Scheme}||URL:Contoso Link",
            $"Classes|{Scheme}|{ProtocolValue}|",
            $@"Classes|{Scheme}\DefaultIcon||C:\Contoso\Link.ico",
            $@"Classes|{Scheme}\shell\open\command||""{Program}"" ""--link"" ""%1""",
            $"Classes|{LinkId}||URL:Contoso Link",
            $"Classes|{LinkId}|{ProtocolValue}|",
            $@"Classes|{LinkId}\DefaultIcon||C:\Contoso\Link.ico",
            $@"Classes|{LinkId}\shell\open\command||""{Program}"" ""--link"" ""%1""",
            $@"Applications|{Name}\Capabilities|ApplicationName|{Name}",
            $@"Applications|{Name}\Capabilities|ApplicationDescription|Edits documents.",
            $@"Applications|{Name}\Capabilities\FileAssociations|{Extension}|{DocumentId}",
            $@"Applications|{Name}\Capabilities\UrlAssociations|{Scheme}|{LinkId}",
            $@"Registered||{Name}|{root.Path}\Applications\{Name}\Capabilities",
        ]);
        await Assert.That(associations.IsRegistered()).IsTrue();
        await Assert.That(root.Notifications).IsEqualTo(1);

        associations.Unregister();
        await Assert.That(root.ReadAll()).IsEmpty();
        await Assert.That(root.CountKeys()).IsEqualTo((0, 0));
        associations.Unregister();
        await Assert.That(root.Notifications).IsEqualTo(Three);
        await Assert.That(associations.IsRegistered()).IsFalse();
    }

    /// <summary>Verifies a second registration repairs all values after the program moved, also the ones of the URI scheme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_MovedProgram_RepairsValuesAsync()
    {
        using var root = new TemporaryRoot();
        root.CreateAssociations(@"D:\Old\Editor.exe").Register();
        var moved = root.CreateAssociations(Program);
        await Assert.That(moved.IsRegistered()).IsFalse();

        moved.Register();

        await Assert.That(moved.IsRegistered()).IsTrue();
        await Assert.That(string.Concat(root.ReadAll())).DoesNotContain(@"D:\Old");
        await Assert.That(root.CreateAssociations(Program.ToUpperInvariant()).IsRegistered()).IsFalse();
    }

    /// <summary>Verifies the defaults of other applications stay when the application registers and unregisters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_ForeignDefaults_StayAsync()
    {
        const string OtherCommand = "other.exe";
        using var root = new TemporaryRoot();
        root.Write($@"Classes\{Extension}", string.Empty, OtherId);
        root.Write($@"Classes\{Scheme}\shell\open\command", string.Empty, OtherCommand);
        root.Write($@"Applications\{Name}", "Setting", "1");
        var before = root.ReadAll();
        var associations = root.CreateAssociations(Program);
        associations.Register();

        await Assert.That(associations.IsRegistered()).IsTrue();
        await Assert.That(root.Read($@"Classes\{Extension}", string.Empty)).IsEqualTo(OtherId);
        await Assert.That(root.Read($@"Classes\{Extension}\OpenWithProgids", DocumentId)).IsNotNull();
        await Assert.That(root.Read($@"Classes\{Scheme}\shell\open\command", string.Empty)).IsEqualTo(OtherCommand);

        associations.Unregister();
        await Assert.That(root.ReadAll()).IsEquivalentTo(before);
    }

    /// <summary>Verifies an extension and a URI scheme that belong to all users keep their defaults.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_MachineDefaults_StayAsync()
    {
        using var root = new TemporaryRoot();
        var associations = root.CreateApplication(Program)
            .WithFileType(new(".lnk", DocumentId, Name))
            .WithUriScheme(new("lnkfile", LinkId, Name));
        associations.Register();

        await Assert.That(root.Read(@"Classes\.lnk", string.Empty)).IsNull();
        await Assert.That(root.Read(@"Classes\lnkfile", string.Empty)).IsNull();
        await Assert.That(root.Read(@"Classes\.lnk\OpenWithProgids", DocumentId)).IsNotNull();
        await Assert.That(associations.IsRegistered()).IsTrue();
    }

    /// <summary>
    /// Verifies a URI scheme with values of another application stays as it is, also without a command. The Windows App SDK registers a scheme in this
    /// way and writes the command below another key.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_SchemeWithoutCommand_StaysAsync()
    {
        const string Other = "other";
        using var root = new TemporaryRoot();
        root.Write($@"Classes\{Scheme}", string.Empty, $"URL:{Scheme}");
        root.Write($@"Classes\{Scheme}", ProtocolValue, string.Empty);
        root.Write($@"Classes\{Other}\shell\open\command", "DelegateExecute", Guid.Empty.ToString("B"));
        var before = root.ReadAll();
        var associations = root.CreateAssociations(Program).WithUriScheme(new(Other, "Contoso.Other.1", Name));
        associations.Register();

        await Assert.That(root.ReadAll().FindAll(static value => value.StartsWith($"Classes|{Scheme}", StringComparison.Ordinal)
            || value.StartsWith($"Classes|{Other}", StringComparison.Ordinal))).IsEquivalentTo(before);
        await Assert.That(root.Read($@"Applications\{Name}\Capabilities\UrlAssociations", Scheme)).IsEqualTo(LinkId);
        await Assert.That(associations.IsRegistered()).IsTrue();

        associations.Unregister();
        await Assert.That(root.ReadAll()).IsEquivalentTo(before);
    }

    /// <summary>
    /// Verifies the application does not become the default one for an extension without a default when another application can open it. The default
    /// value of the list and the own entry do not count.
    /// </summary>
    /// <param name="entry">The entry in the list of programs of the extension.</param>
    /// <param name="expected">The expected default of the extension.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(OtherId, null)]
    [Arguments("", DocumentId)]
    [Arguments("CONTOSO.Document.1", DocumentId)]
    public async Task Register_ExtensionWithEntry_IsTakenOnlyWithoutOtherApplicationAsync(string entry, string? expected)
    {
        using var root = new TemporaryRoot();
        root.Write($@"Classes\{Extension}\OpenWithProgids", entry, string.Empty);
        var associations = root.CreateAssociations(Program);
        associations.Register();

        await Assert.That(root.Read($@"Classes\{Extension}", string.Empty)).IsEqualTo(expected);
        await Assert.That(root.Read($@"Classes\{Extension}\OpenWithProgids", DocumentId)).IsNotNull();
        await Assert.That(root.Read($@"Applications\{Name}\Capabilities\FileAssociations", Extension)).IsEqualTo(DocumentId);
        await Assert.That(associations.IsRegistered()).IsTrue();
    }

    /// <summary>
    /// Verifies a registration that stopped at any place, also between a key and its value, can be completed and removed. Two URI schemes share an
    /// identifier, so the first one must not hide the earlier command of the second one.
    /// </summary>
    /// <param name="previousProgram">The path of the program in an earlier registration, or null without one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments(@"D:\Old\Editor.exe")]
    public async Task Register_AfterStop_CompletesAllValuesAsync(string? previousProgram)
    {
        const int ValueCount = 23;
        var secondScheme = new UriSchemeAssociation("contoso2", LinkId, Name) { Arguments = ["--link", "%1"] };
        for (var written = 0; written <= ValueCount; written++)
        {
            using var root = new TemporaryRoot();
            var associations = root.CreateAssociations(Program).WithUriScheme(secondScheme);
            if (previousProgram is null)
            {
                WriteFirst(associations, written);
                associations.Unregister();
                await Assert.That((root.ReadAll().Count, root.CountKeys())).IsEqualTo((0, (0, 0))).Because($"{written} values were written");
            }
            else
            {
                root.CreateAssociations(previousProgram).WithUriScheme(secondScheme).Register();
            }

            WriteFirst(associations, written);
            associations.Register();
            var values = root.ReadAll();
            await Assert.That((values.Count, associations.IsRegistered())).IsEqualTo((ValueCount, true)).Because($"{written} values were written");
            await Assert.That(string.Concat(values)).DoesNotContain(@"D:\Old").Because($"{written} values were written");

            associations.Unregister();
            await Assert.That((root.ReadAll().Count, root.CountKeys())).IsEqualTo((0, (0, 0))).Because($"{written} values were written");
        }
    }

    /// <summary>
    /// Verifies a removal that Windows stopped can be repeated, and that the application can register again after it. The refused key
    /// comes after the one with the command, which is gone then.
    /// </summary>
    /// <param name="name">The name of the file class or URI scheme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DocumentId)]
    [Arguments(LinkId)]
    [Arguments(Scheme)]
    public async Task Unregister_AfterStop_RemovesAllValuesAsync(string name)
    {
        using var root = new TemporaryRoot();
        var associations = root.CreateAssociations(Program);
        associations.Register();
        var all = root.ReadAll();
        var lastKey = $@"{root.Path}\Classes\{name}\shellex";

        await StopAsync();
        associations.Register();
        await Assert.That(root.ReadAll()).IsEquivalentTo(all);

        await StopAsync();
        associations.Unregister();
        await Assert.That((root.ReadAll().Count, root.CountKeys())).IsEqualTo((0, (0, 0)));

        async Task StopAsync()
        {
            Registry.CurrentUser.CreateSubKey(lastKey).Dispose();
            using var denial = RegistryAccess.Deny(lastKey, RegistryRights.SetValue);
            await Assert.That(associations.Unregister).ThrowsExactly<NativeWin32Exception>();
        }
    }

    /// <summary>Verifies the removal keeps a file class without a command, because the application did not write it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unregister_ClassWithoutCommand_KeepsItAsync()
    {
        using var root = new TemporaryRoot();
        root.Write($@"Classes\{DocumentId}\DefaultIcon", string.Empty, "other.ico");
        root.Write($@"Classes\{Extension}\OpenWithProgids", DocumentId, string.Empty);

        root.CreateAssociations(Program).Unregister();

        await Assert.That(root.ReadAll()).IsEquivalentTo([$@"Classes|{DocumentId}\DefaultIcon||other.ico"]);
        await Assert.That(root.CountKeys()).IsEqualTo((1, 0));
    }

    /// <summary>
    /// Verifies the removal keeps the name and the mark of a URI scheme that another application of the user also opens. Windows does not start any
    /// application for a scheme without the mark.
    /// </summary>
    /// <param name="icon">The icon that the scheme has at the end, or null when it still is the one of this application.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("other.ico")]
    public async Task Unregister_SchemeOfTwoApplications_KeepsMarkAsync(string? icon)
    {
        using var root = new TemporaryRoot();
        root.Write(RegisteredPlace, "Without scheme", $@"{root.Path}\Applications\Missing\Capabilities");
        root.Write(RegisteredPlace, "Other", $@"{root.Path}\Applications\Other\Capabilities");
        root.Write(@"Applications\Other\Capabilities\UrlAssociations", Scheme, OtherLinkId);
        var before = root.ReadAll();
        var associations = root.CreateAssociations(Program);
        associations.Register();
        if (icon is not null)
        {
            root.Write($@"Classes\{Scheme}\DefaultIcon", string.Empty, icon);
        }

        associations.Unregister();

        string[] kept = icon is null ? [] : [$@"Classes|{Scheme}\DefaultIcon||{icon}"];
        await Assert.That(root.ReadAll()).IsEquivalentTo([.. before, $"Classes|{Scheme}||URL:Contoso Link", $"Classes|{Scheme}|{ProtocolValue}|", .. kept]);
        using var scheme = Registry.CurrentUser.OpenSubKey($@"{root.Path}\Classes\{Scheme}");
        await Assert.That(scheme!.SubKeyCount).IsEqualTo(kept.Length);
    }

    /// <summary>Verifies a removal that Windows stopped can be repeated for a URI scheme that another application also opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unregister_SchemeOfTwoApplicationsAfterStop_RemovesIconAsync()
    {
        using var root = new TemporaryRoot();
        root.Write(RegisteredPlace, "Other", $@"{root.Path}\Applications\Other\Capabilities");
        root.Write(@"Applications\Other\Capabilities\UrlAssociations", Scheme, OtherLinkId);
        var associations = root.CreateAssociations(Program);
        associations.Register();
        using (RegistryAccess.Deny($@"{root.Path}\Classes\{Scheme}\DefaultIcon", RegistryRights.SetValue))
        {
            await Assert.That(associations.Unregister).ThrowsExactly<NativeWin32Exception>();
        }

        associations.Unregister();

        using var scheme = Registry.CurrentUser.OpenSubKey($@"{root.Path}\Classes\{Scheme}");
        await Assert.That((scheme!.ValueCount, scheme.SubKeyCount)).IsEqualTo((Two, 0));
    }

    /// <summary>Verifies an application that was never registered does not remove another one that has the same name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unregister_OtherApplicationWithSameName_KeepsItsValuesAsync()
    {
        using var root = new TemporaryRoot();
        var other = root.CreateApplication(@"D:\Other.exe");
        foreach (var registered in new[] { other.WithFileType(new(Extension, OtherId, Name)), other.WithUriScheme(new(Scheme, OtherLinkId, Name)) })
        {
            registered.Register();
            var before = root.ReadAll();
            root.CreateAssociations(Program).Unregister();
            root.CreateApplication(Program).Unregister();
            await Assert.That(root.ReadAll()).IsEquivalentTo(before);
            registered.Unregister();
        }

        await Assert.That(root.ReadAll()).IsEmpty();
        root.Write(RegisteredPlace, Name, @"Software\Contoso\Editor\Capabilities");
        root.CreateAssociations(Program).Unregister();
        await Assert.That(root.ReadAll()).IsEquivalentTo([$@"{RegisteredPlace}||{Name}|Software\Contoso\Editor\Capabilities"]);
    }

    /// <summary>Verifies an application without associations is listed and removed again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unregister_WithoutAssociations_RemovesDescriptionAsync()
    {
        using var root = new TemporaryRoot();
        var application = root.CreateApplication(Program);
        application.Register();
        await Assert.That(root.ReadAll().Count).IsEqualTo(Three);

        application.Unregister();
        await Assert.That((root.ReadAll().Count, root.CountKeys())).IsEqualTo((0, (0, 0)));
    }

    /// <summary>Verifies the removal keeps what another copy of the application registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Unregister_OtherCopyRegistered_KeepsItsValuesAsync()
    {
        using var root = new TemporaryRoot();
        root.CreateAssociations(@"D:\Other\Editor.exe").Register();
        var before = root.ReadAll();

        root.CreateAssociations(Program).Unregister();

        await Assert.That(root.ReadAll()).IsEquivalentTo(before);
    }

    /// <summary>Verifies an entry of the same extension replaces the earlier one, and two extensions can share an identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithFileType_SameExtension_ReplacesItAsync()
    {
        using var root = new TemporaryRoot();
        var first = root.CreateApplication(Program).WithFileType(new(Extension, OtherId, Name));
        var second = first.WithFileType(new(".CONTOSO", DocumentId, Name)).WithFileType(new(".contoso2", DocumentId, Name));
        second.Register();

        await Assert.That(root.Read($@"Classes\{OtherId}", string.Empty)).IsNull();
        await Assert.That(root.Read($@"Classes\{Extension}", string.Empty)).IsEqualTo(DocumentId);
        await Assert.That(root.Read(@"Classes\.contoso2", string.Empty)).IsEqualTo(DocumentId);
        await Assert.That(first.IsRegistered()).IsFalse();
        second.Unregister();
        await Assert.That(root.ReadAll()).IsEmpty();
    }

    /// <summary>Verifies a value that the registry cannot store is reported as a Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_RegistryRefusesName_ThrowsAsync()
    {
        const int InvalidParameter = 87;
        const int TooLong = 256;
        using var root = new TemporaryRoot();
        var associations = root.CreateApplication(Program).WithFileType(new($".{new string('x', TooLong)}", DocumentId, Name));

        var exception = await Assert.That(associations.Register).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(exception!.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(exception.Message).IsNotEmpty();
    }

    /// <summary>
    /// Verifies a key that this process may not write, or not even read, is reported as a refused access. .NET has two exceptions for it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operations_RefusedAccess_ReportWindowsErrorAsync()
    {
        const int AccessDenied = 5;
        using var root = new TemporaryRoot();
        var associations = root.CreateAssociations(Program);
        associations.Register();
        (string Path, RegistryRights Rights, Action Operation)[] operations =
        [
            (RegisteredPlace, RegistryRights.SetValue, associations.Register),
            (RegisteredPlace, RegistryRights.ReadKey, () => associations.IsRegistered()),
            ($@"Classes\{LinkId}\shell", RegistryRights.SetValue, associations.Unregister),
            ($@"Classes\{Scheme}", RegistryRights.SetValue, associations.Unregister),
            (RegisteredPlace, RegistryRights.SetValue, associations.Unregister),
        ];
        foreach (var (path, rights, operation) in operations)
        {
            using (RegistryAccess.Deny($@"{root.Path}\{path}", rights))
            {
                var failure = await Assert.That(operation).ThrowsExactly<NativeWin32Exception>();
                await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
            }
        }

        associations.Unregister();
        await Assert.That(root.ReadAll()).IsEmpty();
    }

    /// <summary>Verifies Windows and the stream use the values below the real keys of the current user.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_CurrentUser_IsReadByWindowsAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var extension = $".cp{id}";
        var program = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        var associations = ApplicationAssociations.ForCurrentUser($"CP Test {id}", "Tests associations.", program)
            .WithFileType(new(extension, $"CP{id}.Document", "Test document"))
            .WithUriScheme(new($"cp{id}", $"CP{id}.Link", "Test link"));
        var isRegistered = new TaskCompletionSource<FileAssociation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var isRemoved = new TaskCompletionSource<FileAssociation>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = FileAssociations.ObserveAssociation(extension).Subscribe(value =>
        {
            var hasProgram = string.Equals(value.ExecutablePath, program, StringComparison.OrdinalIgnoreCase);
            _ = hasProgram ? isRegistered.TrySetResult(value) : isRegistered.Task.IsCompleted && isRemoved.TrySetResult(value);
        });
        try
        {
            associations.Register();
            await Assert.That(associations.IsRegistered()).IsTrue();
            var added = await TaskTimeout.WithinAsync(isRegistered.Task, Timeout);
            await Assert.That(added.Name).IsEqualTo(extension);
            await Assert.That(FileAssociations.GetAssociation($"cp{id}").Command).IsEqualTo($"\"{program}\" \"%1\"").IgnoringCase();
        }
        finally
        {
            associations.Unregister();
        }

        await Assert.That(associations.IsRegistered()).IsFalse();
        await Assert.That((await TaskTimeout.WithinAsync(isRemoved.Task, Timeout)).Name).IsEqualTo(extension);
    }

    /// <summary>Verifies the settings page gets the escaped name of the application, and a failure is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenSettings_EachOutcome_UsesLauncherAsync()
    {
        const int NoAssociation = 1155;
        var api = new FakeShellLaunchApi();
        using var scope = ShellLauncher.OverrideApiForTesting(api);
        var associations = ApplicationAssociations.ForCurrentUser("Contoso & Editor", "Edits documents.", Program);

        associations.OpenSettings();
        await Assert.That(api.Requests[0].Target).IsEqualTo("ms-settings:defaultapps?registeredAppUser=Contoso%20%26%20Editor");

        api.Outcome = new(IsStarted: false, NoAssociation, ProcessId: 0);
        var exception = await Assert.That(associations.OpenSettings).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(exception!.NativeErrorCode).IsEqualTo(NoAssociation);
        await Assert.That(exception.Message).IsNotEmpty();
    }

    /// <summary>Verifies the values of a description, and that a change of the passed list has no effect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Descriptions_Values_AreKeptAsync()
    {
        string[] arguments = ["--open", "%1"];
        var fileType = new FileTypeAssociation(Extension, DocumentId, Name) { IconLocation = null, Arguments = arguments };
        var scheme = new UriSchemeAssociation(Scheme, LinkId, Name) { IconLocation = null, Arguments = arguments };
        arguments[0] = "changed";

        await Assert.That($"{fileType.Extension} {fileType.ProgramId} {fileType.Description} {fileType.IconLocation} {string.Join(" ", fileType.Arguments)}")
            .IsEqualTo($"{Extension} {DocumentId} {Name}  --open %1");
        await Assert.That($"{scheme.Scheme} {scheme.ProgramId} {scheme.Description} {scheme.IconLocation} {string.Join(" ", scheme.Arguments)}")
            .IsEqualTo($"{Scheme} {LinkId} {Name}  --open %1");
    }

    /// <summary>Verifies wrong values are refused with the name of the parameter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Descriptions_WrongValues_ThrowAsync()
    {
        const string ProgramIdParameter = "programId";
        const string PathParameter = "executablePath";
        const string ValueParameter = "value";
        (string Parameter, Action Call)[] calls =
        [
            ("extension", static () => _ = new FileTypeAssociation("txt", DocumentId, Name)),
            ("scheme", static () => _ = new UriSchemeAssociation("contoso:", LinkId, Name)),
            (ProgramIdParameter, static () => _ = new FileTypeAssociation(Extension, "Contoso", Name)),
            (ProgramIdParameter, static () => _ = new FileTypeAssociation(Extension, ".txt", Name)),
            (ProgramIdParameter, static () => _ = new FileTypeAssociation(Extension, "Contoso.", Name)),
            (ProgramIdParameter, static () => _ = new UriSchemeAssociation(Scheme, @"Contoso.Link\shell", Name)),
            ("description", static () => _ = new UriSchemeAssociation(Scheme, LinkId, " ")),
            (ValueParameter, static () => _ = new FileTypeAssociation(Extension, DocumentId, Name) { IconLocation = "a\0b" }),
            (ValueParameter, static () => _ = new UriSchemeAssociation(Scheme, LinkId, Name) { Arguments = ["a\0b"] }),
            ("applicationName", static () => _ = ApplicationAssociations.ForCurrentUser(@"Contoso\Editor", Name, Program)),
            (PathParameter, static () => _ = ApplicationAssociations.ForCurrentUser(Name, Name, "Editor.exe")),
            (PathParameter, static () => _ = ApplicationAssociations.ForCurrentUser(Name, Name, "C:Editor.exe")),
            (PathParameter, static () => _ = ApplicationAssociations.ForCurrentUser(Name, Name, @"\Contoso\Editor.exe")),
            (PathParameter, static () => _ = ApplicationAssociations.ForCurrentUser(Name, Name, "C:\\\"Editor.exe")),
        ];
        foreach (var (parameter, call) in calls)
        {
            var exception = await Assert.That(call).ThrowsExactly<ArgumentException>();
            await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        }

        var associations = ApplicationAssociations.ForCurrentUser(Name, Name, Program);
        await Assert.That(() => associations.WithFileType(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => associations.WithUriScheme(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>
    /// Verifies an identifier is never the name of a URI scheme. Both would be the same registry key, so the application would take the scheme from
    /// another one.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_IdentifierIsScheme_ThrowsAsync()
    {
        const string DottedScheme = "contoso.link.1";
        const string SchemeParameter = "uriScheme";
        var application = ApplicationAssociations.ForCurrentUser(Name, Name, Program);
        var link = application.WithUriScheme(new(DottedScheme, OtherId, Name));
        (string Parameter, Action Call)[] calls =
        [
            (SchemeParameter, () => application.WithUriScheme(new(DottedScheme, LinkId, Name))),
            (SchemeParameter, () => application.WithFileType(new(Extension, LinkId, Name)).WithUriScheme(new(DottedScheme, OtherId, Name))),
            ("fileType", () => link.WithFileType(new(Extension, LinkId, Name))),
        ];
        foreach (var (parameter, call) in calls)
        {
            var exception = await Assert.That(call).ThrowsExactly<ArgumentException>();
            await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        }
    }

    /// <summary>Writes a part of the values, as a registration does that Windows stops. The key of the next value exists already.</summary>
    /// <param name="associations">The associations.</param>
    /// <param name="count">The number of values.</param>
    private static void WriteFirst(ApplicationAssociations associations, int count)
    {
        foreach (var value in associations.CreateRegistration().GetValues())
        {
            if (count == 0)
            {
                Registry.CurrentUser.CreateSubKey(value.Key.Path).Dispose();
                return;
            }

            AssociationKeys.Write(value.Key.Path, value.Key.Name, value.Value);
            count--;
        }
    }

    /// <summary>Stands in for the places in the registry that Windows reads. The keys are deleted afterwards.</summary>
    private sealed class TemporaryRoot : IDisposable
    {
        /// <summary>The path of the key with the keys of all tests.</summary>
        private const string Parent = @"Software\CP.ReactiveUI.Primitives.Windows.Tests";

        /// <summary>Gets the path of the test key.</summary>
        internal string Path { get; } = $@"{Parent}\{Guid.NewGuid():N}";

        /// <summary>Gets the number of notifications for the shell.</summary>
        internal int Notifications { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            AssociationKeys.DeleteTree(Path);
            AssociationKeys.DeleteEmpty(Parent);
        }

        /// <summary>Creates an application with a file type and a URI scheme.</summary>
        /// <param name="program">The path of the program.</param>
        /// <returns>The associations.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ApplicationAssociations CreateAssociations(string program) => CreateApplication(program)
            .WithFileType(new(Extension, DocumentId, "Contoso Document"))
            .WithUriScheme(new(Scheme, LinkId, "Contoso Link") { IconLocation = @"C:\Contoso\Link.ico", Arguments = ["--link", "%1"] });

        /// <summary>Creates an application without associations.</summary>
        /// <param name="program">The path of the program.</param>
        /// <returns>The associations.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ApplicationAssociations CreateApplication(string program) =>
            new(new($@"{Path}\Classes", $@"{Path}\Applications", $@"{Path}\Registered", () => Notifications++), Name, "Edits documents.", program);

        /// <summary>Writes a value.</summary>
        /// <param name="path">The path below the test key.</param>
        /// <param name="name">The name of the value.</param>
        /// <param name="value">The value.</param>
        internal void Write(string path, string name, string value)
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"{Path}\{path}");
            key.SetValue(name, value);
        }

        /// <summary>Reads a value.</summary>
        /// <param name="path">The path below the test key.</param>
        /// <param name="name">The name of the value.</param>
        /// <returns>The value, or null.</returns>
        internal object? Read(string path, string name)
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"{Path}\{path}");
            return key?.GetValue(name);
        }

        /// <summary>Counts the keys that are left for file classes and applications.</summary>
        /// <returns>The number of keys.</returns>
        internal (int Classes, int Applications) CountKeys()
        {
            using var classes = Registry.CurrentUser.OpenSubKey($@"{Path}\Classes");
            using var applications = Registry.CurrentUser.OpenSubKey($@"{Path}\Applications");
            return (classes?.SubKeyCount ?? 0, applications?.SubKeyCount ?? 0);
        }

        /// <summary>Reads all values.</summary>
        /// <returns>The place, key, name and content of each value.</returns>
        internal List<string> ReadAll()
        {
            var values = new List<string>();
            foreach (var place in new[] { "Classes", "Applications", RegisteredPlace })
            {
                using var key = Registry.CurrentUser.OpenSubKey($@"{Path}\{place}");
                Collect(key, place, string.Empty, values);
            }

            return values;
        }

        /// <summary>Collects the values of a key and its subkeys.</summary>
        /// <param name="key">The key, or null.</param>
        /// <param name="place">The place.</param>
        /// <param name="path">The path below the place.</param>
        /// <param name="values">Receives the values.</param>
        private static void Collect(RegistryKey? key, string place, string path, List<string> values)
        {
            foreach (var name in key?.GetValueNames() ?? [])
            {
                var kind = key!.GetValueKind(name);
                values.Add($"{place}|{path}|{name}|{(kind == RegistryValueKind.String ? key.GetValue(name) : kind)}");
            }

            foreach (var name in key?.GetSubKeyNames() ?? [])
            {
                using var child = key!.OpenSubKey(name);
                Collect(child, place, path.Length == 0 ? name : $@"{path}\{name}", values);
            }
        }
    }
}
