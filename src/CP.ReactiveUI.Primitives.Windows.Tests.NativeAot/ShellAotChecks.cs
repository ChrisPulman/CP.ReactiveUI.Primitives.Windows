// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features of the Windows shell: shell changes, shortcuts, file associations, thumbnails and file properties.</summary>
internal static class ShellAotChecks
{
    /// <summary>The longest time to wait for Explorer.</summary>
    private static readonly TimeSpan ExplorerTimeout = TimeSpan.FromSeconds(3);

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Shell change", static () => RunInFolder(ObserveNewFile)),
        new("Shortcut", static () => RunInFolder(RoundTripShortcut)),
        new("File association", RegisterFileType),
        new("File icon", static () => RunInFolder(ReadIcon)),
        new("File properties", static () => RunInFolder(ReadProperties)),
    ];

    /// <summary>
    /// Registers for the changes of a folder and reports a new file to the shell. Explorer delivers the change, so nothing arrives without
    /// Explorer or in an elevated process. An error of the registration always fails the check.
    /// </summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">Windows refused the registration.</exception>
    private static string ObserveNewFile(string folder)
    {
        using var registered = new ManualResetEventSlim();
        using var received = new ManualResetEventSlim();
        Exception failure = null;
        var name = string.Empty;
        using var subscription = ShellChangeMonitor.ObserveFolderTree(folder, ShellChangeKinds.ItemCreated).Subscribe(
            change =>
            {
                Volatile.Write(ref name, Path.GetFileName(change.Path) ?? string.Empty);
                received.Set();
            },
            error =>
            {
                Volatile.Write(ref failure, error);
                received.Set();
            });
        using var window = SharedMessageWindow.ObserveHandleChanges().Subscribe(handle =>
        {
            if (handle != 0)
            {
                registered.Set();
            }
        });
        Wait(registered, "message window");
        var path = Path.Combine(folder, "New.txt");
        File.WriteAllText(path, string.Empty);
        ShellChangeMonitor.NotifyChanged(ShellChangeKinds.ItemCreated, path);
        if (!received.Wait(ExplorerTimeout))
        {
            return "registered, Explorer sent nothing";
        }

        return Volatile.Read(ref failure) is { } error ? throw new InvalidOperationException(error.Message, error) : Expect("New.txt", Volatile.Read(ref name));
    }

    /// <summary>Writes and reads a shortcut file with the native shell link.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string RoundTripShortcut(string folder)
    {
        var path = Path.Combine(folder, "Test.lnk");
        new ShellShortcut(Path.Combine(folder, "Program.exe"))
            .WithArguments("--background")
            .WithApplicationUserModelId("Contoso.Sync")
            .WithRunAsAdministrator(true)
            .Save(path);
        var saved = ShellShortcut.Load(path);
        return Expect("Program.exe --background Contoso.Sync True", $"{Path.GetFileName(saved.TargetPath)} {saved.Arguments} {saved.ApplicationUserModelId} {saved.RunsAsAdministrator}");
    }

    /// <summary>Registers a new file type and asks Windows for its program.</summary>
    /// <returns>The result.</returns>
    private static string RegisterFileType()
    {
        var id = Guid.NewGuid().ToString("N");
        var program = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        var associations = ApplicationAssociations.ForCurrentUser($"Native AOT {id}", "Checks file types.", program)
            .WithFileType(new($".aot{id}", $"Aot{id}.Document", "Native AOT"));
        associations.Register();
        try
        {
            var association = FileAssociations.GetAssociation($".aot{id}");
            return Expect("True cmd.exe Native AOT", $"{associations.IsRegistered()} {Path.GetFileName(association.ExecutablePath)?.ToLowerInvariant()} {association.TypeName}");
        }
        finally
        {
            associations.Unregister();
        }
    }

    /// <summary>Reads the icon of a file.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string ReadIcon(string folder)
    {
        const int Size = 32;
        var path = Path.Combine(folder, "Text.txt");
        File.WriteAllText(path, string.Empty);
        using var icon = FileThumbnail.GetBitmap(path, Size, FileImageKind.Icon);
        return $"{Positive((ulong)icon.Width)} x {Positive((ulong)icon.Height)}";
    }

    /// <summary>Reads properties of a file.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string ReadProperties(string folder)
    {
        const string Content = "Native AOT";
        var path = Path.Combine(folder, "Properties.txt");
        File.WriteAllText(path, Content);
        var values = $"{ShellFileProperties.GetNumber(path, "System.Size")} {ShellFileProperties.GetText(path, "System.Title") ?? "none"}";
        return Expect($"{Content.Length} none", values);
    }

    /// <summary>Runs a check in a temporary folder.</summary>
    /// <param name="check">The check, which gets the path of the folder.</param>
    /// <returns>The result.</returns>
    private static string RunInFolder(Func<string, string> check)
    {
        var folder = Directory.CreateTempSubdirectory("ShellAot");
        try
        {
            return check(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
