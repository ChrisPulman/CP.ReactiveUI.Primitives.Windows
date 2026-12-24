// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Extension methods to test the windows version.</summary>
public static class WindowsVersion
{
    /// <summary>The Windows XP major version number.</summary>
    private const int WindowsXpMajor = 5;

    /// <summary>The Windows XP minor version number.</summary>
    private const int WindowsXpMinor = 1;

    /// <summary>The Windows Vista through Windows 8.1 major version number.</summary>
    private const int WindowsVistaMajor = 6;

    /// <summary>The Windows Vista minor version number.</summary>
    private const int WindowsVistaMinor = 0;

    /// <summary>The Windows 7 minor version number.</summary>
    private const int Windows7Minor = 1;

    /// <summary>The Windows 8 minor version number.</summary>
    private const int Windows8Minor = 2;

    /// <summary>The Windows 8.1 minor version number.</summary>
    private const int Windows81Minor = 3;

    /// <summary>The Windows 10 major version number.</summary>
    private const int Windows10Major = 10;

    /// <summary>The first Windows 11 build number.</summary>
    private const int Windows11MinimumBuild = 22_000;

    /// <summary>Provides the operating-system version for the current async flow.</summary>
    private static readonly AsyncLocal<Func<Version>> VersionProvider = new();

    /// <summary>Provides the production operating-system version.</summary>
    private static readonly Func<Version> SystemVersionProvider = static () => SystemVersion;

    /// <summary>Gets the version of the running Windows. It does not depend on the manifest of the application.</summary>
    public static Version WinVersion => (VersionProvider.Value ?? SystemVersionProvider)();

    /// <summary>
    /// Gets a value indicating whether the major version of Windows is 10, which is also the major version of Windows 11.
    /// Use <see cref="IsWindows11OrLater" /> to tell the two apart.
    /// </summary>
    /// <returns>true if we are running on Windows 10 or Windows 11.</returns>
    public static bool IsWindows10 => WinVersion.Major == Windows10Major;

    /// <summary>Gets test if the current OS is Windows 11 or later.</summary>
    /// <returns>true if we are running on Windows 11 or later.</returns>
    public static bool IsWindows11OrLater =>
        WinVersion.Major > Windows10Major
        || (WinVersion.Major == Windows10Major && WinVersion.Build >= Windows11MinimumBuild);

    /// <summary>Gets test if the current OS is Windows 10 or later.</summary>
    /// <returns>true if we are running on Windows 10 or later.</returns>
    public static bool IsWindows10OrLater => WinVersion.Major >= Windows10Major;

    /// <summary>Gets test if the current OS is Windows 7 or later.</summary>
    /// <returns>true if we are running on Windows 7 or later.</returns>
    public static bool IsWindows7OrLater =>
        (WinVersion.Major == WindowsVistaMajor && WinVersion.Minor >= Windows7Minor)
        || WinVersion.Major > WindowsVistaMajor;

    /// <summary>Gets test if the current OS is Windows 8.0.</summary>
    /// <returns>true if we are running on Windows 8.0.</returns>
    public static bool IsWindows8 =>
        WinVersion.Major == WindowsVistaMajor && WinVersion.Minor == Windows8Minor;

    /// <summary>Gets test if the current OS is Windows 8(.1).</summary>
    /// <returns>true if we are running on Windows 8(.1).</returns>
    public static bool IsWindows81 =>
        WinVersion.Major == WindowsVistaMajor && WinVersion.Minor == Windows81Minor;

    /// <summary>Gets test if the current OS is Windows 8.0 or 8.1.</summary>
    /// <returns>true if we are running on Windows 8.1 or 8.0.</returns>
    public static bool IsWindows8X => IsWindows8 || IsWindows81;

    /// <summary>Gets test if the current OS is Windows 8.1 or later.</summary>
    /// <returns>true if we are running on Windows 8.1 or later.</returns>
    public static bool IsWindows81OrLater =>
        (WinVersion.Major == WindowsVistaMajor && WinVersion.Minor >= Windows81Minor)
        || WinVersion.Major > WindowsVistaMajor;

    /// <summary>Gets test if the current OS is Windows 8 or later.</summary>
    /// <returns>true if we are running on Windows 8 or later.</returns>
    public static bool IsWindows8OrLater =>
        (WinVersion.Major == WindowsVistaMajor && WinVersion.Minor >= Windows8Minor)
        || WinVersion.Major > WindowsVistaMajor;

    /// <summary>Gets test if the current OS is Windows Vista.</summary>
    /// <returns>true if we are running on Windows Vista.</returns>
    public static bool IsWindowsVista =>
        WinVersion.Major == WindowsVistaMajor && WinVersion.Minor == WindowsVistaMinor;

    /// <summary>Gets test if the current OS is Windows Vista or later.</summary>
    /// <returns>true if we are running on Windows Vista or later.</returns>
    public static bool IsWindowsVistaOrLater => WinVersion.Major >= WindowsVistaMajor;

    /// <summary>Gets test if the current OS is from before Windows Vista (e.g. Windows XP).</summary>
    /// <returns>true if we are running on Windows from before Vista.</returns>
    public static bool IsWindowsBeforeVista => WinVersion.Major < WindowsVistaMajor;

    /// <summary>Gets test if the current OS is Windows XP or Windows Server 2003.</summary>
    /// <returns>true if we are running on Windows XP or Windows Server 2003.</returns>
    public static bool IsWindowsXp =>
        WinVersion.Major == WindowsXpMajor && WinVersion.Minor >= WindowsXpMinor;

    /// <summary>Gets test if the current OS is Windows XP or later.</summary>
    /// <returns>true if we are running on Windows XP or later.</returns>
    public static bool IsWindowsXpOrLater =>
        WinVersion.Major > WindowsXpMajor
        || (WinVersion.Major == WindowsXpMajor && WinVersion.Minor >= WindowsXpMinor);

    /// <summary>Gets the version of the running operating system, which test overrides do not change.</summary>
    internal static Version SystemVersion { get; } = ReadSystemVersion();

    /// <summary>
    ///     Tests if the current OS is Windows 10 or Windows 11 with the build number or a later one.
    ///     Windows 11 starts at build 22000.
    ///     See the build numbers <a href="https://en.wikipedia.org/wiki/Windows_10_version_history">here</a>
    /// </summary>
    /// <param name="minimalBuildNumber">The lowest build number to accept.</param>
    /// <returns>true if the build number is <paramref name="minimalBuildNumber" /> or later.</returns>
    public static bool IsWindows10BuildOrLater(int minimalBuildNumber) =>
        IsWindows10 && WinVersion.Build >= minimalBuildNumber;

    /// <summary>Overrides the operating-system version within the current async flow for deterministic tests.</summary>
    /// <param name="versionProvider">The version provider to use while the returned scope is active.</param>
    /// <returns>A scope that restores the previous provider.</returns>
    internal static IDisposable OverrideVersionProviderForTesting(Func<Version> versionProvider)
    {
        Throw.IfNull(versionProvider);
        var previousProvider = VersionProvider.Value;
        VersionProvider.Value = versionProvider;
        return Scope.Create(previousProvider, static previous => VersionProvider.Value = previous);
    }

#if NETFRAMEWORK
    /// <summary>Reads the operating-system version from the kernel, because Environment.OSVersion depends on the application manifest.</summary>
    /// <returns>The operating-system version.</returns>
    private static Version ReadSystemVersion()
    {
        var information = new OperatingSystemInformation { Size = checked((uint)Marshal.SizeOf<OperatingSystemInformation>()) };
        _ = NativeMethods.RtlGetVersion(ref information);
        return checked(new((int)information.MajorVersion, (int)information.MinorVersion, (int)information.BuildNumber, 0));
    }

    /// <summary>Represents the native RTL_OSVERSIONINFOW structure.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 276)]
    private struct OperatingSystemInformation
    {
        /// <summary>Gets or sets the size of the structure in bytes.</summary>
        internal uint Size { get; set; }

        /// <summary>Gets or sets the major version number.</summary>
        internal uint MajorVersion { get; set; }

        /// <summary>Gets or sets the minor version number.</summary>
        internal uint MinorVersion { get; set; }

        /// <summary>Gets or sets the build number.</summary>
        internal uint BuildNumber { get; set; }
    }

    /// <summary>Contains the native version entry point.</summary>
    private static class NativeMethods
    {
        /// <summary>Invokes the native <c>RtlGetVersion</c> entry point, which always succeeds.</summary>
        /// <param name="information">The version information.</param>
        /// <returns>The native status.</returns>
        [DllImport("ntdll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int RtlGetVersion(ref OperatingSystemInformation information);
    }
#else
    /// <summary>Reads the operating-system version.</summary>
    /// <returns>The operating-system version.</returns>
    private static Version ReadSystemVersion() => Environment.OSVersion.Version;
#endif
}
