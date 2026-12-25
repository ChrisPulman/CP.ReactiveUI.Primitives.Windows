// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Owns a new temporary folder and deletes it with its files.</summary>
internal sealed class ProcessTestFolder : IDisposable
{
    /// <summary>Gets the name of the folder, which has a space.</summary>
    internal string Name { get; } = $"CP {Guid.NewGuid():N}";

    /// <summary>Gets the full path of the folder.</summary>
    internal string FullPath => Path.Combine(Path.GetTempPath(), Name);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = SpinWait.SpinUntil(TryDelete, TimeSpan.FromSeconds(Ten));

    /// <summary>Creates a folder.</summary>
    /// <returns>The folder.</returns>
    internal static ProcessTestFolder Create()
    {
        var folder = new ProcessTestFolder();
        _ = Directory.CreateDirectory(folder.FullPath);
        return folder;
    }

    /// <summary>Writes a file.</summary>
    /// <param name="name">The name of the file.</param>
    /// <param name="text">The text.</param>
    /// <returns>The full path.</returns>
    internal string Write(string name, string text)
    {
        var path = Path.Combine(FullPath, name);
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>Reads a file without the white space around its text.</summary>
    /// <param name="name">The name of the file.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string Read(string name) => File.ReadAllText(Path.Combine(FullPath, name)).Trim();

    /// <summary>Deletes the folder. A process that ended just now can still use it.</summary>
    /// <returns>Whether the folder is deleted.</returns>
    private bool TryDelete()
    {
        try
        {
            Directory.Delete(FullPath, recursive: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
