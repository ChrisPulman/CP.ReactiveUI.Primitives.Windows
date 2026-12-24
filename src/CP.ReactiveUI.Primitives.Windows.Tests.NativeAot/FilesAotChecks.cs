// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for files and folders: file operations, known folders, file system changes and free space.</summary>
internal static class FilesAotChecks
{
    /// <summary>The name of the file that the checks write.</summary>
    private const string FileName = "File.txt";

    /// <summary>The name of the folder that gets the copies.</summary>
    private const string TargetName = "Target";

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Known folder", static () => Expect(Environment.SystemDirectory.ToUpperInvariant(), KnownFolderPaths.GetPath(KnownFolder.System).ToUpperInvariant())),
        new("File operation", static () => RunInFolder(CopyFile)),
        new("File system change", static () => RunInFolder(ObserveNewFile)),
        new("Complete file", static () => RunInFolder(ObserveCompleteFile)),
        new("Free space", static () => $"{Positive((ulong)StorageMonitoring.CaptureSpace(Path.GetTempPath()).TotalBytes)} bytes"),
        new("Recycle Bin", ReadRecycleBin),
    ];

    /// <summary>Copies a file with the engine of Explorer, which calls a managed object.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string CopyFile(string folder)
    {
        var target = Directory.CreateDirectory(Path.Combine(folder, TargetName)).FullName;
        var result = new ShellFileOperationBuilder().Copy(WriteFile(folder), target).WithoutUserInterface().Execute();
        return Expect("True 1 True", $"{result.IsSuccess} {result.Items.Count} {File.Exists(Path.Combine(target, FileName))}");
    }

    /// <summary>Observes a new file.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string ObserveNewFile(string folder)
    {
        using var received = new ManualResetEventSlim();
        var path = string.Empty;
        using var subscription = FileSystemMonitor.ObserveChanges(folder, "*.txt").Subscribe(change =>
        {
            Volatile.Write(ref path, change.FullPath);
            received.Set();
        });
        var expected = WriteFile(folder);
        Wait(received, "new file");
        return Path.GetFileName(Expect(expected, Volatile.Read(ref path)));
    }

    /// <summary>Observes a file that is complete.</summary>
    /// <param name="folder">The temporary folder.</param>
    /// <returns>The result.</returns>
    private static string ObserveCompleteFile(string folder)
    {
        using var received = new ManualResetEventSlim();
        var path = string.Empty;
        var expected = WriteFile(folder);
        using var subscription = FileSystemMonitor.ObserveReadyFiles(folder, "*.txt").Subscribe(file =>
        {
            Volatile.Write(ref path, file);
            received.Set();
        });
        Wait(received, "complete file");
        return Path.GetFileName(Expect(expected, Volatile.Read(ref path)));
    }

    /// <summary>Reads the Recycle Bins. Windows can refuse this for an account without a profile.</summary>
    /// <returns>The result.</returns>
    private static string ReadRecycleBin()
    {
        try
        {
            return $"{RecycleBin.GetInfo().ItemCount} items";
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return $"Windows error {exception.NativeErrorCode}";
        }
    }

    /// <summary>Writes a small file.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The full path.</returns>
    private static string WriteFile(string folder)
    {
        var path = Path.Combine(folder, FileName);
        File.WriteAllText(path, FileName);
        return path;
    }

    /// <summary>Runs a check in a new folder and deletes the folder.</summary>
    /// <param name="check">The check.</param>
    /// <returns>The result of the check.</returns>
    private static string RunInFolder(Func<string, string> check)
    {
        var folder = Directory.CreateTempSubdirectory("CP-Files-").FullName;
        try
        {
            return check(folder);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
