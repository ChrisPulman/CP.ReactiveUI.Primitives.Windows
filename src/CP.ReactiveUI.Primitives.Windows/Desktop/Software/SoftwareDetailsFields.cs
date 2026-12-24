// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Software;
#endif

/// <summary>Assigns registry values to the matching installed-software details without reflection.</summary>
internal static class SoftwareDetailsFields
{
    /// <summary>The typed assignment for each registry value name.</summary>
    private static readonly Dictionary<string, Action<SoftwareDetails, object>> Assignments = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(SoftwareDetails.AuthorizedCDFPrefix)] = static (details, value) => details.AuthorizedCDFPrefix = ToText(value),
        [nameof(SoftwareDetails.Contact)] = static (details, value) => details.Contact = ToText(value),
        [nameof(SoftwareDetails.Comments)] = static (details, value) => details.Comments = ToText(value),
        [nameof(SoftwareDetails.DisplayName)] = static (details, value) => details.DisplayName = ToText(value),
        [nameof(SoftwareDetails.DisplayVersion)] = static (details, value) => details.DisplayVersion = ToText(value),
        [nameof(SoftwareDetails.EstimatedSize)] = static (details, value) => details.EstimatedSize = ToInt32(value),
        [nameof(SoftwareDetails.HelpLink)] = static (details, value) => details.HelpLink = ToText(value),
        [nameof(SoftwareDetails.HelpTelephone)] = static (details, value) => details.HelpTelephone = ToText(value),
        [nameof(SoftwareDetails.InstallDate)] = static (details, value) => details.InstallDate = ToText(value),
        [nameof(SoftwareDetails.SystemComponent)] = static (details, value) => details.SystemComponent = ToBoolean(value),
        [nameof(SoftwareDetails.InstallLocation)] = static (details, value) => details.InstallLocation = ToText(value),
        [nameof(SoftwareDetails.InstallSource)] = static (details, value) => details.InstallSource = ToText(value),
        [nameof(SoftwareDetails.Language)] = static (details, value) => details.Language = ToInt32(value),
        [nameof(SoftwareDetails.ModifyPath)] = static (details, value) => details.ModifyPath = ToText(value),
        [nameof(SoftwareDetails.Publisher)] = static (details, value) => details.Publisher = ToText(value),
        [nameof(SoftwareDetails.Readme)] = static (details, value) => details.Readme = ToText(value),
        [nameof(SoftwareDetails.Size)] = static (details, value) => details.Size = ToInt64(value),
        [nameof(SoftwareDetails.UninstallString)] = static (details, value) => details.UninstallString = ToText(value),
        [nameof(SoftwareDetails.URLInfoAbout)] = static (details, value) => details.URLInfoAbout = ToText(value),
        [nameof(SoftwareDetails.URLUpdateInfo)] = static (details, value) => details.URLUpdateInfo = ToText(value),
        [nameof(SoftwareDetails.Version)] = static (details, value) => details.Version = ToInt32(value),
        [nameof(SoftwareDetails.VersionMajor)] = static (details, value) => details.VersionMajor = ToInt32(value),
        [nameof(SoftwareDetails.VersionMinor)] = static (details, value) => details.VersionMinor = ToInt32(value),
        [nameof(SoftwareDetails.WindowsInstaller)] = static (details, value) => details.WindowsInstaller = ToBoolean(value),
        [nameof(SoftwareDetails.NoModify)] = static (details, value) => details.NoModify = ToBoolean(value),
        [nameof(SoftwareDetails.NoRepair)] = static (details, value) => details.NoRepair = ToBoolean(value),
    };

    /// <summary>Finds the assignment for a registry value.</summary>
    /// <param name="valueName">The registry value name, in any letter case.</param>
    /// <param name="assign">Receives the assignment, which fails when a value does not fit the property.</param>
    /// <returns><see langword="true"/> when the details have a property for the value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryFind(string valueName, out Action<SoftwareDetails, object> assign) => Assignments.TryGetValue(valueName, out assign);

    /// <summary>Reduces a registry value to a 64-bit integer or a text.</summary>
    /// <param name="valueKind">The registry value kind.</param>
    /// <param name="value">The registry value.</param>
    /// <returns>The reduced value, or null for an empty text and for a kind that no property uses.</returns>
    internal static object Reduce(RegistryValueKind valueKind, object value) => valueKind switch
    {
        RegistryValueKind.DWord or RegistryValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture),
        _ => value is string { Length: > 0 } text ? text : null,
    };

    /// <summary>Converts a reduced value to text.</summary>
    /// <param name="value">The reduced value.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ToText(object value) => Convert.ToString(value, CultureInfo.InvariantCulture);

    /// <summary>Converts a reduced value to a 32-bit integer.</summary>
    /// <param name="value">The reduced value.</param>
    /// <returns>The integer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ToInt32(object value) => Convert.ToInt32(value, CultureInfo.InvariantCulture);

    /// <summary>Converts a reduced value to a 64-bit integer.</summary>
    /// <param name="value">The reduced value.</param>
    /// <returns>The integer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static long ToInt64(object value) => Convert.ToInt64(value, CultureInfo.InvariantCulture);

    /// <summary>Converts a reduced value to a flag.</summary>
    /// <param name="value">The reduced value.</param>
    /// <returns><see langword="true"/> for the number one and for the text <c>True</c>.</returns>
    private static bool ToBoolean(object value) => value is long number ? number == 1L : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
}
