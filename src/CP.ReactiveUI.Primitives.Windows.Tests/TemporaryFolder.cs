// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>A new empty folder that is deleted at the end of a test.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="TemporaryFolder"/> class.</summary>
    internal TemporaryFolder() => _ = Directory.CreateDirectory(FullPath);

    /// <summary>Gets the full path of the folder.</summary>
    internal string FullPath { get; } = Path.Combine(Path.GetFullPath(Path.GetTempPath()), $"CP-Files-{Guid.NewGuid():N}");

    /// <inheritdoc />
    public void Dispose()
    {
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
