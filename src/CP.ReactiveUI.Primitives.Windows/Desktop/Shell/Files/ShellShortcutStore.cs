// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads and writes shortcut files with the shell link object of Windows.</summary>
/// <param name="createShellLink">Creates a shell link, whose reference the store owns.</param>
internal sealed class ShellShortcutStore(Func<IntPtr> createShellLink)
{
    /// <summary>Gets the store that uses the shell link of Windows.</summary>
    internal static ShellShortcutStore Windows { get; } = new(ShellShortcutLink.CreateNative);

    /// <summary>Reads a shortcut file.</summary>
    /// <param name="path">The full path.</param>
    /// <returns>The values.</returns>
    /// <exception cref="Win32Exception">The file cannot be read or is no shortcut.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ShellShortcutData Load(string path) => ComApartment.Run(ApartmentState.STA, () =>
    {
        using var link = new ShellShortcutLink(createShellLink());
        link.Load(path, isChanged: false);
        return link.Read();
    });

    /// <summary>Writes a shortcut file. Other values of an existing file stay.</summary>
    /// <param name="path">The full path.</param>
    /// <param name="data">The values.</param>
    /// <exception cref="Win32Exception">The file cannot be written, or an existing file cannot be read.</exception>
    /// <exception cref="InvalidOperationException">There is no target, and the file is new or has one.</exception>
    internal void Save(string path, ShellShortcutData data)
    {
        var exists = File.Exists(path);
        if (!exists && data.TargetPath.Length == 0)
        {
            throw new InvalidOperationException("A new shortcut file needs a target path.");
        }

        _ = ComApartment.Run(ApartmentState.STA, () =>
        {
            using var link = new ShellShortcutLink(createShellLink());
            if (exists)
            {
                link.Load(path, isChanged: true);
            }

            link.Write(data);
            link.Save(path);
            return true;
        });
    }
}
