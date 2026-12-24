// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Security;
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Software;
#endif
/// <summary>A helper class to evaluate the installed software.</summary>
public static class InstallationInformation
{
    /// <summary>Registry path containing uninstall entries.</summary>
    private const string UninstallKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall";

    /// <summary>Logging source for registry parsing issues.</summary>
    private static readonly HostLogger Log = new(typeof(InstallationInformation));

    /// <summary>The registry locations on 64-bit Windows: both machine views, then the current user, whose view is shared.</summary>
    private static readonly (RegistryHive Hive, RegistryView View)[] SixtyFourBitLocations =
    [
        (RegistryHive.LocalMachine, RegistryView.Registry64),
        (RegistryHive.LocalMachine, RegistryView.Registry32),
        (RegistryHive.CurrentUser, RegistryView.Default),
    ];

    /// <summary>The registry locations on 32-bit Windows, which has one machine view.</summary>
    private static readonly (RegistryHive Hive, RegistryView View)[] ThirtyTwoBitLocations =
    [
        (RegistryHive.LocalMachine, RegistryView.Default),
        (RegistryHive.CurrentUser, RegistryView.Default),
    ];

    /// <summary>The registry reader override used by deterministic tests.</summary>
    private static IInstalledSoftwareRegistry _registryOverride;

    /// <summary>
    /// Reads the uninstall entries of all installed software: 64-bit and 32-bit programs for all users, then programs for the current user.
    /// A program that registers in several locations is returned once for each. An entry that cannot be read is skipped and logged.
    /// </summary>
    /// <returns>The installed software, which is read while the sequence is enumerated.</returns>
    public static IEnumerable<SoftwareDetails> InstalledSoftware()
    {
        foreach (var (hive, view) in GetLocations(Environment.Is64BitOperatingSystem))
        {
            using var uninstallKey = OpenUninstallKey(hive, view);
            if (uninstallKey is null)
            {
                continue;
            }

            foreach (var subKeyName in uninstallKey.GetSubKeyNames())
            {
                var softwareDetails = ReadEntry(uninstallKey, subKeyName);
                if (softwareDetails is not null)
                {
                    yield return softwareDetails;
                }
            }
        }
    }

    /// <summary>Gets the registry locations that hold uninstall entries.</summary>
    /// <param name="is64BitSystem">Whether Windows is a 64-bit system.</param>
    /// <returns>The hives and views to read.</returns>
    internal static (RegistryHive Hive, RegistryView View)[] GetLocations(bool is64BitSystem) =>
        is64BitSystem ? SixtyFourBitLocations : ThirtyTwoBitLocations;

    /// <summary>Maps registry-like values into software details.</summary>
    /// <param name="subkeyName">The registry subkey name.</param>
    /// <param name="valueNames">Available value names.</param>
    /// <param name="getValue">Reads a registry value.</param>
    /// <param name="getValueKind">Reads a registry value kind.</param>
    /// <returns>The mapped software details.</returns>
    internal static SoftwareDetails MapFromRegistryValues(
        string subkeyName,
        IEnumerable<string> valueNames,
        Func<string, object> getValue,
        Func<string, RegistryValueKind> getValueKind)
    {
        var softwareDetails = CreateSoftwareDetails(subkeyName);
        foreach (var valueName in valueNames)
        {
            if (SoftwareDetailsFields.TryFind(valueName, out var assign))
            {
                CopyValue(softwareDetails, valueName, assign, getValue, getValueKind);
            }
        }

        return softwareDetails;
    }

    /// <summary>Replaces the registry reader for deterministic tests.</summary>
    /// <param name="registry">The replacement registry reader.</param>
    /// <returns>The previous registry reader.</returns>
    internal static IInstalledSoftwareRegistry SetRegistryForTesting(IInstalledSoftwareRegistry registry)
    {
        Throw.IfNull(registry);
        var registry2 = GetRegistry();
        _registryOverride = registry == WindowsInstalledSoftwareRegistry.Instance ? null : registry;
        return registry2;
    }

    /// <summary>Recognizes a key that is deleted during the scan, or that the current user cannot read.</summary>
    /// <param name="exception">The registry failure.</param>
    /// <returns><see langword="true"/> when the scan can continue with the next key or value.</returns>
    private static bool IsUnreadable(Exception exception) => exception is IOException or UnauthorizedAccessException or SecurityException;

    /// <summary>Opens the uninstall key of a registry location.</summary>
    /// <param name="hive">The registry hive.</param>
    /// <param name="view">The registry view.</param>
    /// <returns>The uninstall key, or null when it is missing or cannot be read.</returns>
    private static IInstalledSoftwareRegistryKey OpenUninstallKey(RegistryHive hive, RegistryView view)
    {
        try
        {
            return GetRegistry().OpenSubKey(hive, view, UninstallKey);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            Log.RegistryKeySkipped(exception, UninstallKey);
            return null;
        }
    }

    /// <summary>Reads one uninstall entry.</summary>
    /// <param name="uninstallKey">The uninstall key.</param>
    /// <param name="subKeyName">The name of the entry.</param>
    /// <returns>The software details, or null when the entry is missing or cannot be read.</returns>
    private static SoftwareDetails ReadEntry(IInstalledSoftwareRegistryKey uninstallKey, string subKeyName)
    {
        try
        {
            using var subKey = uninstallKey.OpenSubKey(subKeyName);
            return subKey is null
                ? null
                : MapFromRegistryValues(subKeyName, subKey.GetValueNames(), subKey.GetValue, subKey.GetValueKind);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            Log.RegistryKeySkipped(exception, subKeyName);
            return null;
        }
    }

    /// <summary>Copies one registry value, or logs why it does not fit the software details.</summary>
    /// <param name="softwareDetails">The destination.</param>
    /// <param name="valueName">The registry value name.</param>
    /// <param name="assign">The assignment for the value.</param>
    /// <param name="getValue">Reads a registry value.</param>
    /// <param name="getValueKind">Reads a registry value kind.</param>
    private static void CopyValue(
        SoftwareDetails softwareDetails,
        string valueName,
        Action<SoftwareDetails, object> assign,
        Func<string, object> getValue,
        Func<string, RegistryValueKind> getValueKind)
    {
        object value = null;
        try
        {
            value = getValue(valueName);
            if (value is not null && SoftwareDetailsFields.Reduce(getValueKind(valueName), value) is { } reduced)
            {
                assign(softwareDetails, reduced);
            }
        }
        catch (Exception exception) when (IsUnreadable(exception) || exception is FormatException or OverflowException or InvalidCastException)
        {
            Log.RegistryValueSkipped(exception, valueName, value);
        }
    }

    /// <summary>Creates base software details for the registry subkey.</summary>
    /// <param name="subkeyName">Subkey name.</param>
    /// <returns>The initialized software details.</returns>
    private static SoftwareDetails CreateSoftwareDetails(string subkeyName)
    {
        var softwareDetails = new SoftwareDetails { DisplayName = subkeyName };
        if (Guid.TryParse(subkeyName, out var id))
        {
            softwareDetails.Id = id;
        }

        return softwareDetails;
    }

    /// <summary>Gets the active installed-software registry reader.</summary>
    /// <returns>The active registry reader.</returns>
    private static IInstalledSoftwareRegistry GetRegistry() =>
        _registryOverride ?? WindowsInstalledSoftwareRegistry.Instance;

    /// <summary>Production installed-software registry reader.</summary>
    private sealed class WindowsInstalledSoftwareRegistry : IInstalledSoftwareRegistry
    {
        /// <summary>The shared production registry reader.</summary>
        internal static readonly WindowsInstalledSoftwareRegistry Instance = new();

        /// <inheritdoc />
        public IInstalledSoftwareRegistryKey OpenSubKey(RegistryHive hive, RegistryView view, string subkeyName)
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            var registryKey = baseKey.OpenSubKey(subkeyName);
            return registryKey is not null ? new WindowsInstalledSoftwareRegistryKey(registryKey) : null;
        }
    }

    /// <summary>Production registry key reader.</summary>
    /// <param name="registryKey">The wrapped registry key.</param>
    private sealed class WindowsInstalledSoftwareRegistryKey(RegistryKey registryKey) : IInstalledSoftwareRegistryKey
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => registryKey.Dispose();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string[] GetSubKeyNames() => registryKey.GetSubKeyNames();

        /// <inheritdoc />
        public IInstalledSoftwareRegistryKey OpenSubKey(string subkeyName)
        {
            var subKey = registryKey.OpenSubKey(subkeyName);
            return subKey is not null ? new WindowsInstalledSoftwareRegistryKey(subKey) : null;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public object GetValue(string valueName) => registryKey.GetValue(valueName);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public RegistryValueKind GetValueKind(string valueName) => registryKey.GetValueKind(valueName);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string[] GetValueNames() => registryKey.GetValueNames();
    }
}
