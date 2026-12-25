// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Forms;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the Application User Model IDs of this process and of real windows.</summary>
public sealed class AppUserModelIdTests
{
    /// <summary>A valid ID.</summary>
    private const string Identifier = "CP.ReactiveUI.Primitives.Windows.Tests";

    /// <summary>The ID of the test window.</summary>
    private const string Product = "Company.Product";

    /// <summary>Verifies the process has the ID that it set. The test process keeps it, because there is no way back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetForProcess_ValidId_IsReturnedAsync()
    {
        var before = AppUserModelId.GetForProcess();
        AppUserModelId.SetForProcess(Identifier);

        await Assert.That(before is null or Identifier).IsTrue();
        await Assert.That(AppUserModelId.GetForProcess()).IsEqualTo(Identifier);
    }

    /// <summary>Verifies a window has its own ID until the disposal, also when another thread set it and an earlier one is disposed after that.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetForWindow_Form_HasIdentityUntilDisposalAsync()
    {
        using Form form = new();
        var windowHandle = form.Handle;
        var before = AppUserModelId.GetForWindow(windowHandle);
        string? own;
        using (AppUserModelId.SetForWindow(
            windowHandle,
            new(Product) { RelaunchCommand = "notepad.exe", RelaunchDisplayName = "Product", RelaunchIcon = "notepad.exe,0" }))
        {
            own = AppUserModelId.GetForWindow(windowHandle);
        }

        var after = AppUserModelId.GetForWindow(windowHandle);
        using var identity = await Task.Run(() =>
        {
            using var replaced = AppUserModelId.SetForWindow(windowHandle, new(Product));
            return AppUserModelId.SetForWindow(windowHandle, new("Company.Other") { PreventsPinning = true });
        });

        await Assert.That(before).IsNull();
        await Assert.That(own).IsEqualTo(Product);
        await Assert.That(after).IsNull();
        await Assert.That(AppUserModelId.GetForWindow(windowHandle)).IsEqualTo("Company.Other");
    }

    /// <summary>Verifies the rules for an ID and for the relaunch information.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WrongArguments_ThrowAsync()
    {
        string longest = new('a', AppUserModelId.MaximumLength);

        await Assert.That(new WindowAppIdentity(longest).ApplicationId).IsEqualTo(longest);
        await Assert.That(() => new WindowAppIdentity($"{longest}a")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => new WindowAppIdentity(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => AppUserModelId.SetForProcess(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => AppUserModelId.SetForProcess("two words")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => AppUserModelId.SetForWindow(IntPtr.Zero, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => AppUserModelId.SetForWindow(IntPtr.Zero, new("a") { RelaunchCommand = "a" })).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => AppUserModelId.SetForWindow(IntPtr.Zero, new("a") { RelaunchDisplayName = "a" })).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => AppUserModelId.SetForWindow(IntPtr.Zero, new("a") { RelaunchCommand = "a\0b", RelaunchDisplayName = "a" }))
            .ThrowsExactly<ArgumentException>()
            .WithParameterName("identity");
        await Assert.That(static () => AppUserModelId.SetForWindow(IntPtr.Zero, new("a"))).Throws<Win32Exception>();
        await Assert.That(static () => AppUserModelId.GetForWindow(IntPtr.Zero)).Throws<Win32Exception>();
    }
}
