// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Interop.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Apps;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Apps;
#endif
/// <summary>Helper class to support with Windows Store apps.</summary>
public static class AppQueryExtensions
{
    /// <summary>Provides operations for IAppVisibility values.</summary>
    /// <param name="appVisibility">The value used by these operations.</param>
    extension(IAppVisibility appVisibility)
    {

        /// <summary>Gets the monitor-visibility operation from an app visibility wrapper.</summary>
        /// <returns>The monitor-visibility operation, or null.</returns>
        internal Func<IntPtr, MonitorAppVisibility> GetVisibilityOnMonitor() =>
            appVisibility is null ? null : monitorHandle =>
            {
                Marshal.ThrowExceptionForHR(appVisibility.GetAppVisibilityOnMonitor(monitorHandle, out var visibility));
                return visibility;
            };

        /// <summary>Enumerates visible Windows Store app windows from supplied operating-system observations.</summary>
        /// <param name="appWindows">Candidate app windows.</param>
        /// <param name="findGutter">Function returning the gutter handle.</param>
        /// <param name="createWindow">Function creating a window wrapper.</param>
        /// <returns>The visible Windows Store app windows.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IEnumerable<IInteropWindow> EnumerateWindowsStoreApps(
            IEnumerable<IInteropWindow> appWindows,
            Func<IntPtr> findGutter,
            Func<IntPtr, IInteropWindow> createWindow) =>
            EnumerateWindowsStoreApps(appVisibility is not null, appWindows, findGutter, createWindow);
    }

    /// <summary>Provides operations for disposable app visibility objects.</summary>
    /// <param name="appVisibility">The disposable app visibility object.</param>
    extension(IDisposableCom<IAppVisibility> appVisibility)
    {

        /// <summary>Gets an app visibility COM object from its disposable wrapper.</summary>
        /// <returns>The wrapped COM object, or null.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IAppVisibility GetAppVisibility() => appVisibility?.ComObject;
    }

    /// <summary>Provides operations for IInteropWindow values.</summary>
    /// <param name="interopWindow">The value used by these operations.</param>
    extension(IInteropWindow interopWindow)
    {
        /// <summary>Checks if the window is an App (Win8 or Win10).</summary>
        /// <returns>true when the window is an App.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsApp() =>
            IsApp(WindowsVersion.IsWindows8OrLater, interopWindow.IsWin8App, interopWindow.IsWin10App);

        /// <summary>Tests if this window is for the App-Launcher.</summary>
        /// <returns>true when this window is for the App-Launcher.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsAppLauncher() => AppLauncherClass.Equals(interopWindow.GetClassname());

        /// <summary>Checks if the window is the metro gutter (sizeable separator).</summary>
        /// <returns>true when the window is the metro gutter.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsGutter() => GutterClass.Equals(interopWindow.GetClassname());

        /// <summary>Checks if the window is a Windows 10 App.</summary>
        /// <returns>true when the window is a Windows 10 App.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsWin10App() => IsWin10App(WindowsVersion.IsWindows10OrLater, interopWindow);

        /// <summary>Checks if the window is a background Windows 10 App.</summary>
        /// <returns>true when the window is a background Windows 10 App.</returns>
        public bool IsBackgroundWin10App() =>
            WindowsVersion.IsWindows10OrLater
            && AppFrameWindowClass.Equals(interopWindow.GetClassname())
            && !HasChildClass(interopWindow, AppWindowClass);

        /// <summary>Checks if the window is a Windows 8 App, not Windows 10.</summary>
        /// <returns>true when the window is a Windows 8 App.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsWin8App() => IsWin8App(WindowsVersion.IsWindows8 || WindowsVersion.IsWindows81, interopWindow);
    }

    /// <summary>Provides operations for NativeRect values.</summary>
    /// <param name="windowBounds">The value used by these operations.</param>
    extension(NativeRect windowBounds)
    {

        /// <summary>Check if a Windows Store App (WinRT) is visible.</summary>
        /// <returns>true if an app, covering the supplied rect, is visible.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AppVisible() =>
            AppVisible(windowBounds, _appVisibilityProvider()?.ComObject, _displaySnapshotProvider(), GetMonitor);

        /// <summary>Determines app visibility using supplied operating-system observations.</summary>
        /// <param name="appVisibility">App visibility COM wrapper, or null when unavailable.</param>
        /// <param name="displays">Display snapshot to inspect.</param>
        /// <param name="monitorFromBounds">Function returning the monitor for fullscreen bounds.</param>
        /// <returns>true when the app should be treated as visible.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool AppVisible(IAppVisibility appVisibility, IReadOnlyList<DisplayInfo> displays, Func<NativeRect, IntPtr> monitorFromBounds) =>
            AppVisibleFromObservations(
                windowBounds,
                GetVisibilityOnMonitor(appVisibility),
                displays,
                monitorFromBounds);

        /// <summary>Determines app visibility using supplied display and monitor-visibility observations.</summary>
        /// <param name="getVisibilityOnMonitor">Function returning the app visibility for a monitor, or null when unavailable.</param>
        /// <param name="displays">Display snapshot to inspect.</param>
        /// <param name="monitorFromBounds">Function returning the monitor for fullscreen bounds.</param>
        /// <returns>true when the app should be treated as visible.</returns>
        internal bool AppVisibleFromObservations(
            Func<IntPtr, MonitorAppVisibility> getVisibilityOnMonitor,
            IReadOnlyList<DisplayInfo> displays,
            Func<NativeRect, IntPtr> monitorFromBounds)
        {
            if (getVisibilityOnMonitor is null)
            {
                return true;
            }

            foreach (var screen in displays)
            {
                if (!screen.Bounds.Contains(windowBounds))
                {
                    continue;
                }

                if (!windowBounds.Equals(screen.Bounds))
                {
                    return true;
                }

                var monitor = monitorFromBounds(screen.Bounds);
                if (monitor != IntPtr.Zero && getVisibilityOnMonitor(monitor) == MonitorAppVisibility.MAV_APP_VISIBLE)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets the monitor containing the supplied bounds.</summary>
        /// <returns>The containing monitor handle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IntPtr GetMonitor() => User32Api.MonitorFromRect(ref windowBounds, MonitorFrom.None);
    }

    /// <summary>Provides operations for bool values.</summary>
    /// <param name="isWindows8OrLater">The value used by these operations.</param>
    extension(bool isWindows8OrLater)
    {

        /// <summary>Determines whether an app is supported from supplied operating-system observations.</summary>
        /// <param name="isWin8App">Determines whether the window is a Windows 8 app.</param>
        /// <param name="isWin10App">Determines whether the window is a Windows 10 app.</param>
        /// <returns>true when the window is a supported Windows Store app.</returns>
        internal bool IsApp(Func<bool> isWin8App, Func<bool> isWin10App)
        {
            Throw.IfNull(isWin8App);
            Throw.IfNull(isWin10App);

            return isWindows8OrLater && (isWin8App() || isWin10App());
        }

        /// <summary>Determines whether a window is a Windows 10 app from supplied operating-system observations.</summary>
        /// <param name="interopWindow">The window to classify.</param>
        /// <returns>true when the window is a Windows 10 app.</returns>
        internal bool IsWin10App(IInteropWindow interopWindow)
        {
            Throw.IfNull(interopWindow);

            return isWindows8OrLater
                && (AppWindowClass.Equals(interopWindow.GetClassname()) || HasChildClass(interopWindow, AppWindowClass));
        }

        /// <summary>Determines whether a window is a Windows 8 app from supplied operating-system observations.</summary>
        /// <param name="interopWindow">The window to classify.</param>
        /// <returns>true when the window is a Windows 8 app.</returns>
        internal bool IsWin8App(IInteropWindow interopWindow)
        {
            Throw.IfNull(interopWindow);

            return isWindows8OrLater && AppWindowClass.Equals(interopWindow.GetClassname());
        }

        /// <summary>Gets the class used to enumerate Windows Store app windows.</summary>
        /// <returns>The app-window class for the operating system.</returns>
        internal string GetAppWindowIdentifierClass() =>
            isWindows8OrLater ? AppWindowClass : AppFrameWindowClass;

        /// <summary>Gets the app launcher when app visibility support is available.</summary>
        /// <param name="findLauncher">Function returning the launcher handle.</param>
        /// <param name="createWindow">Function creating a window wrapper.</param>
        /// <returns>The app launcher window, or null.</returns>
        internal IInteropWindow GetAppLauncher(Func<IntPtr> findLauncher, Func<IntPtr, IInteropWindow> createWindow)
        {
            var appLauncher = GetAppLauncherHandle(isWindows8OrLater, findLauncher);
            return appLauncher == IntPtr.Zero ? null : createWindow(appLauncher);
        }

        /// <summary>Gets an app-launcher handle when app visibility support is available.</summary>
        /// <param name="findWindow">The native app-launcher lookup.</param>
        /// <returns>The launcher handle, or zero when unsupported.</returns>
        internal IntPtr GetAppLauncherHandle(Func<IntPtr> findWindow)
        {
            Throw.IfNull(findWindow);

            return isWindows8OrLater ? findWindow() : IntPtr.Zero;
        }

        /// <summary>Enumerates candidate app windows when app visibility support is available.</summary>
        /// <param name="appWindows">Candidate app windows.</param>
        /// <param name="findGutter">Function returning the gutter handle.</param>
        /// <param name="createWindow">Function creating a window wrapper.</param>
        /// <returns>The visible Windows Store app windows.</returns>
        internal IEnumerable<IInteropWindow> EnumerateWindowsStoreApps(
            IEnumerable<IInteropWindow> appWindows,
            Func<IntPtr> findGutter,
            Func<IntPtr, IInteropWindow> createWindow)
        {
            if (!isWindows8OrLater)
            {
                yield break;
            }

            foreach (var currentAppWindow in appWindows)
            {
                if (currentAppWindow.IsApp())
                {
                    yield return currentAppWindow;
                }
            }

            var gutterHandle = findGutter();
            if (gutterHandle != IntPtr.Zero)
            {
                yield return createWindow(gutterHandle);
            }
        }
    }

    /// <summary>Provides operations for bool? values.</summary>
    /// <param name="isVisible">The value used by these operations.</param>
    extension(bool? isVisible)
    {

        /// <summary>Gets the launcher-visibility result from a nullable native observation.</summary>
        /// <returns>true when the launcher is visible.</returns>
        internal bool GetLauncherVisibility() => isVisible ?? false;
    }

    /// <summary>Used for Windows 8(.1) and Windows 10 (but as child of "ApplicationFrameWindow").</summary>
    public static readonly string AppWindowClass = "Windows.UI.Core.CoreWindow";

    /// <summary>Windows 10 uses ApplicationFrameWindow to host the App.</summary>
    public static readonly string AppFrameWindowClass = "ApplicationFrameWindow";

    /// <summary>Window class name for the immersive launcher.</summary>
    private const string AppLauncherClass = "ImmersiveLauncher";

    /// <summary>Window class name for the immersive gutter.</summary>
    private const string GutterClass = "ImmersiveGutter";

    /// <summary>COM class identifier used by <see cref="IAppVisibility" />.</summary>
    private static readonly Guid CoClassGuidIAppVisibility = new("7E5FE3D9-985F-4908-91F9-EE19F9FD1514");

    /// <summary>Creates the COM app visibility wrapper only when a public app query first needs it.</summary>
    private static readonly Lazy<IDisposableCom<IAppVisibility>> AppVisibility = new(CreateAppVisibility);

    /// <summary>Provides the cached app-launcher lookup delegate.</summary>
    private static readonly Func<IntPtr> FindAppLauncherOperation = FindAppLauncherWindow;

    /// <summary>Provides the cached interop-window factory delegate.</summary>
    private static readonly Func<IntPtr, IInteropWindow> CreateInteropWindowOperation = InteropWindowFactory.CreateFor;

    /// <summary>Provides the current app visibility wrapper.</summary>
    private static Func<IDisposableCom<IAppVisibility>> _appVisibilityProvider = static () => AppVisibility.Value;

    /// <summary>Provides the current display snapshot.</summary>
    private static Func<IReadOnlyList<DisplayInfo>> _displaySnapshotProvider = DisplayTopology.GetSnapshot;

    /// <summary>Provides native class-name window lookup.</summary>
    private static Func<string, string, IntPtr> _findWindowOperation = User32Api.FindWindow;

    /// <summary>Gets the windowHandle for the AppLauncer.</summary>
    public static IntPtr AppLauncher =>
        GetAppLauncherHandle(_appVisibilityProvider() is not null, FindAppLauncherOperation);

    /// <summary>Gets a value indicating whether the app-launcher is visible.</summary>
    public static bool IsLauncherVisible
    {
        get
        {
            var appVisibility = _appVisibilityProvider()?.ComObject;
            if (appVisibility is null)
            {
                return false;
            }

            Marshal.ThrowExceptionForHR(appVisibility.IsLauncherVisible(out var isVisible));
            return isVisible;
        }
    }

    /// <summary>Gets handles of all Windows store apps.</summary>
    public static IEnumerable<IInteropWindow> WindowsStoreApps => EnumerateWindowsStoreApps();

    /// <summary>Gets the window class of a top-level app window on the running Windows version.</summary>
    internal static string AppWindowIdentifierClass => GetAppWindowIdentifierClass(WindowsVersion.IsWindows8X);

    /// <summary>Gets the app launcher window, whether or not it is visible.</summary>
    /// <returns>The app launcher window, or null when Windows has no app launcher window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IInteropWindow GetAppLauncher() =>
        GetAppLauncher(_appVisibilityProvider() is not null, FindAppLauncherOperation, CreateInteropWindowOperation);

    /// <summary>Creates the app visibility COM wrapper from a supplied activation operation.</summary>
    /// <param name="createInstance">The operation that activates the app visibility COM object.</param>
    /// <returns>The app visibility wrapper, or null when it is unavailable.</returns>
    internal static IDisposableCom<IAppVisibility> CreateAppVisibility(Func<Guid, object> createInstance)
    {
        Throw.IfNull(createInstance);

        if (!WindowsVersion.IsWindows8OrLater)
        {
            return null;
        }

        try
        {
            return DisposableCom.Create(
                (IAppVisibility)createInstance(CoClassGuidIAppVisibility));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Overrides public app-query dependencies while the returned scope is alive.</summary>
    /// <param name="appVisibilityProvider">Provides the app visibility wrapper.</param>
    /// <param name="displaySnapshotProvider">Provides the display snapshot.</param>
    /// <param name="findWindowOperation">Provides native class-name window lookup.</param>
    /// <returns>A scope that restores the previous dependencies.</returns>
    internal static IDisposable OverridePublicOperationsForTesting(
        Func<IDisposableCom<IAppVisibility>> appVisibilityProvider,
        Func<IReadOnlyList<DisplayInfo>> displaySnapshotProvider,
        Func<string, string, IntPtr> findWindowOperation)
    {
        Throw.IfNull(appVisibilityProvider);
        Throw.IfNull(displaySnapshotProvider);
        Throw.IfNull(findWindowOperation);
        var previous = (
            AppVisibilityProvider: _appVisibilityProvider,
            DisplaySnapshotProvider: _displaySnapshotProvider,
            FindWindowOperation: _findWindowOperation);
        _appVisibilityProvider = appVisibilityProvider;
        _displaySnapshotProvider = displaySnapshotProvider;
        _findWindowOperation = findWindowOperation;
        return Scope.Create(previous, static operations =>
        {
            _appVisibilityProvider = operations.AppVisibilityProvider;
            _displaySnapshotProvider = operations.DisplaySnapshotProvider;
            _findWindowOperation = operations.FindWindowOperation;
        });
    }

    /// <summary>Enumerates candidate app windows by class name.</summary>
    /// <returns>The candidate app windows.</returns>
    private static IEnumerable<IInteropWindow> EnumerateAppWindows()
    {
        var windowClass = AppWindowIdentifierClass;
        var nextHandle = User32Api.FindWindow(windowClass, null);
        while (nextHandle != IntPtr.Zero)
        {
            yield return InteropWindowFactory.CreateFor(nextHandle);
            nextHandle = User32Api.FindWindowEx(IntPtr.Zero, nextHandle, windowClass, null);
        }
    }

    /// <summary>Enumerates visible Windows Store app windows.</summary>
    /// <returns>The visible Windows Store app windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IEnumerable<IInteropWindow> EnumerateWindowsStoreApps() =>
        EnumerateWindowsStoreApps(
            GetAppVisibility(_appVisibilityProvider()),
            EnumerateAppWindows(),
            static () => _findWindowOperation(GutterClass, null),
            InteropWindowFactory.CreateFor);

    /// <summary>Creates the app visibility COM wrapper when the OS supports it.</summary>
    /// <returns>The COM wrapper, or null when it is unavailable.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposableCom<IAppVisibility> CreateAppVisibility() =>
        CreateAppVisibility(ComObjects.CreateInstance);

    /// <summary>Finds the immersive app-launcher window.</summary>
    /// <returns>The app-launcher window handle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr FindAppLauncherWindow() => _findWindowOperation(AppLauncherClass, null);

    /// <summary>Checks whether any child window has the specified class name.</summary>
    /// <param name="interopWindow">Window to inspect.</param>
    /// <param name="className">Class name to find.</param>
    /// <returns>true when a child with the class name is found.</returns>
    private static bool HasChildClass(IInteropWindow interopWindow, string className)
    {
        foreach (var child in interopWindow.GetChildren())
        {
            if (string.Equals(child.GetClassname(), className, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
