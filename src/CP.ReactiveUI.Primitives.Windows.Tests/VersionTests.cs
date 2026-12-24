// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests Version Tests behavior.</summary>
public class VersionTests
{
    /// <summary>Defines the TestValue6 test value.</summary>
    private const int TestValue6 = 6;

    /// <summary>Test GetVersionEx.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TestOsVersionInfoExAsync()
    {
        var versionInfo = OsVersionInfoEx.Create();
        await Assert.That(Kernel32Api.GetVersionEx(ref versionInfo)).IsTrue();
        await Assert.That(versionInfo.MajorVersion >= TestValue6).IsTrue();
    }

    /// <summary>Verifies that the version of this computer is between the oldest supported version and a version that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowsRuntimeVersion_IsAtLeast_ComparesTheWindowsVersionAsync()
    {
        await Assert.That(WindowsRuntimeVersion.IsAtLeast(TestValue6, 1, 0, 0)).IsTrue();
        await Assert.That(WindowsRuntimeVersion.IsAtLeast(int.MaxValue, 0, 0, 0)).IsFalse();
    }
}
