// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Shell;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests Shell32 Tests behavior.</summary>
public class Shell32Tests
{
    /// <summary>Test AppBarr.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TestAppBarAsync() =>
        await Assert.That(Shell32Api.TaskbarPosition.Bounds.IsEmpty).IsFalse();

    /// <summary>Verifies that the icon count of the shell library covers all its icons, and that these icons can be extracted together.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractIconEx_ExtractsSeveralCountedIconsAsync()
    {
        var shellLibrary = Path.Combine(Environment.SystemDirectory, "shell32.dll");
        var largeIcons = new IntPtr[Two];
        var smallIcons = new IntPtr[Two];

        var iconCount = Shell32Api.GetIconCount(shellLibrary);
        _ = Shell32Api.ExtractIconEx(shellLibrary, Zero, largeIcons, smallIcons);
        var areExtracted = true;
        foreach (var icon in (IntPtr[])[.. largeIcons, .. smallIcons])
        {
            using var iconHandle = new SafeIconHandle(icon);
            areExtracted &= !iconHandle.IsInvalid;
        }

        await Assert.That(iconCount).IsGreaterThan(Two);
        await Assert.That(areExtracted).IsTrue();
        await Assert.That(Icons.IconHelper.CountAssociatedIcons(shellLibrary)).IsEqualTo(iconCount);
    }
}
