// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the checks of paths for the shell functions.</summary>
public sealed class ShellPathTests
{
    /// <summary>Verifies only a path that needs neither the current drive nor the current folder is a full path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="expected">Whether it is a full path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"C:\", true)]
    [Arguments("z:/Editor.exe", true)]
    [Arguments(@"\\server\share\Editor.exe", true)]
    [Arguments("//server/share/Editor.exe", true)]
    [Arguments(@"\\?\C:\Editor.exe", true)]
    [Arguments("C:\\a|\"b", true)]
    [Arguments("", false)]
    [Arguments("C:", false)]
    [Arguments("C:Editor.exe", false)]
    [Arguments(@"1:\Editor.exe", false)]
    [Arguments(@"[:\Editor.exe", false)]
    [Arguments(@"{:\Editor.exe", false)]
    [Arguments(@"\Contoso\Editor.exe", false)]
    [Arguments("/Editor.exe", false)]
    [Arguments(@"\\", false)]
    [Arguments("Editor.exe", false)]
    [Arguments(@"Contoso\Editor.exe", false)]
    [Arguments(" C:\\Editor.exe", false)]
    public async Task IsFullPath_EachPath_IsCheckedAsync(string path, bool expected) => await Assert.That(ShellPath.IsFullPath(path)).IsEqualTo(expected);
}
