// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>A new empty folder that is deleted at the end of a test.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    /// <summary>The longest wait for the program that creates a link, in milliseconds.</summary>
    private const int LinkTimeoutMilliseconds = 30_000;

    /// <summary>The links in the folder. They are deleted first, so that nothing behind them is in danger.</summary>
    private readonly List<string> _links = [];

    /// <summary>Initializes a new instance of the <see cref="TemporaryFolder"/> class.</summary>
    internal TemporaryFolder() => _ = Directory.CreateDirectory(FullPath);

    /// <summary>
    /// Gets the full path of the folder. It is not built from the variable <c>TEMP</c>, which can contain a short name such as
    /// <c>RUNNER~1</c>, because Windows reports the paths of files with the long names.
    /// </summary>
    internal string FullPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp", $"CP-Files-{Guid.NewGuid():N}");

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var link in _links)
        {
            Directory.Delete(link);
        }

        if (!Directory.Exists(FullPath))
        {
            return;
        }

        Directory.Delete(FullPath, true);
    }

    /// <summary>Gets the path of a file or folder in this folder.</summary>
    /// <param name="name">The path below this folder.</param>
    /// <returns>The full path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string GetPath(string name) => Path.Combine(FullPath, name);

    /// <summary>Creates a link to a folder with the command <c>mklink</c>, which needs no administrator rights for this kind of link.</summary>
    /// <param name="name">The path of the link below this folder.</param>
    /// <param name="target">The full path of the folder behind the link.</param>
    /// <returns>The full path of the link.</returns>
    /// <exception cref="InvalidOperationException">The command did not create the link.</exception>
    internal string CreateLink(string name, string target)
    {
        var path = GetPath(name);
        var arguments = $"/d /c mklink /J \"{path}\" \"{target}\"";
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), arguments) { CreateNoWindow = true, UseShellExecute = false };
        using var command = Process.Start(start)!;
        if (!command.WaitForExit(LinkTimeoutMilliseconds) || !Directory.Exists(path))
        {
            throw new InvalidOperationException("The command 'mklink' did not create the link.");
        }

        _links.Add(path);
        return path;
    }

    /// <summary>Opens a file, as another program does. A missing file is created.</summary>
    /// <param name="name">The path below this folder.</param>
    /// <param name="access">Whether the file is open for reading or for writing.</param>
    /// <returns>The open file.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IDisposable OpenFile(string name, FileAccess access) => File.Open(GetPath(name), FileMode.OpenOrCreate, access, FileShare.ReadWrite);

    /// <summary>Writes a small file. Its folder is created when it is missing.</summary>
    /// <param name="name">The path below this folder.</param>
    /// <returns>The full path.</returns>
    internal string WriteFile(string name)
    {
        var path = GetPath(name);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, name);
        return path;
    }
}
