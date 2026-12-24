// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Imaging;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests App Window Tests behavior.</summary>
#if NETFRAMEWORK
public class AppWindowTests
#else
public partial class AppWindowTests
#endif
{
    /// <summary>The HRESULT for denied access.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>Verifies the launcher is reported as visible only when Windows says so.</summary>
    /// <param name="isVisible">The answer of Windows.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task IsLauncherVisible_ReturnsTheAnswerOfWindowsAsync(bool isVisible)
    {
        using var scope = OverrideAppVisibility(new FakeAppVisibility(0, isVisible));

        await Assert.That(AppQueryExtensions.IsLauncherVisible).IsEqualTo(isVisible);
    }

    /// <summary>Verifies the launcher is reported as hidden when Windows has no app visibility service.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsLauncherVisible_IsFalseWithoutAppVisibilityAsync()
    {
        using (OverrideAppVisibility(null))
        {
            await Assert.That(AppQueryExtensions.IsLauncherVisible).IsFalse();
        }

        using (AppQueryExtensions.OverridePublicOperationsForTesting(static () => null, static () => [], static (_, _) => IntPtr.Zero))
        {
            await Assert.That(AppQueryExtensions.IsLauncherVisible).IsFalse();
        }
    }

    /// <summary>Verifies a failed query is not reported as a hidden launcher.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsLauncherVisible_ReportsAFailedQueryAsync()
    {
        using var scope = OverrideAppVisibility(new FakeAppVisibility(AccessDenied, false));

        await Assert.That(static () => AppQueryExtensions.IsLauncherVisible).Throws<UnauthorizedAccessException>();
    }

    /// <summary>All apps we find, should give true when IsApp and have a logo.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TestAppWindowListAsync()
    {
        foreach (var interopWindow in AppQueryExtensions.WindowsStoreApps)
        {
            TestLogging.Write("{0} - {1}", interopWindow.GetCaption(), interopWindow.GetClassname());
            await Assert.That(interopWindow.IsApp()).IsTrue();
            _ = interopWindow.GetIcon(default(BitmapSource));
        }
    }

    /// <summary>Ensures the top-level window query returns only valid native window handles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TestTopLevelWindowsAsync()
    {
        var allHandlesAreValid = true;
        foreach (var window in InteropWindowQueryExtensions.GetTopLevelWindows())
        {
            if (window.Handle != IntPtr.Zero)
            {
                continue;
            }

            allHandlesAreValid = false;
            break;
        }

        await Assert.That(allHandlesAreValid).IsTrue();
    }

    /// <summary>Replaces the app visibility service of Windows.</summary>
    /// <param name="appVisibility">The replacement.</param>
    /// <returns>A scope that restores the service.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable OverrideAppVisibility(IAppVisibility appVisibility) =>
        AppQueryExtensions.OverridePublicOperationsForTesting(
            () => new FakeDisposableAppVisibility(appVisibility),
            static () => [],
            static (_, _) => IntPtr.Zero);

    /// <summary>Answers app visibility queries.</summary>
    /// <param name="result">The HRESULT of every query.</param>
    /// <param name="isLauncherVisible">The answer about the launcher.</param>
#if NET
    [System.Runtime.InteropServices.Marshalling.GeneratedComClass]
#endif
#if NETFRAMEWORK
    private sealed class FakeAppVisibility(int result, bool isLauncherVisible) : IAppVisibility
#else
    private sealed partial class FakeAppVisibility(int result, bool isLauncherVisible) : IAppVisibility
#endif
    {
        /// <inheritdoc />
        public int GetAppVisibilityOnMonitor(IntPtr monitorHandle, out MonitorAppVisibility visibility)
        {
            visibility = MonitorAppVisibility.MAV_NO_APP_VISIBLE;
            return result;
        }

        /// <inheritdoc />
        public int IsLauncherVisible(out bool isVisible)
        {
            isVisible = isLauncherVisible;
            return result;
        }
    }

    /// <summary>Holds an app visibility service.</summary>
    /// <param name="appVisibility">The service, or null.</param>
    private sealed class FakeDisposableAppVisibility(IAppVisibility appVisibility) : IDisposableCom<IAppVisibility>
    {
        /// <inheritdoc />
        public IAppVisibility ComObject => appVisibility;

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
