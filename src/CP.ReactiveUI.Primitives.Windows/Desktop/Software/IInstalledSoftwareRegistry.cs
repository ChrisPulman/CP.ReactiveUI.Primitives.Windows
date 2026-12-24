// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Software;
#endif
/// <summary>Composes installed-software registry access for production and deterministic tests.</summary>
internal interface IInstalledSoftwareRegistry
{
    /// <summary>Opens a registry key for reading.</summary>
    /// <param name="hive">The registry hive.</param>
    /// <param name="view">The 32-bit or 64-bit registry view.</param>
    /// <param name="subkeyName">The subkey path.</param>
    /// <returns>The opened subkey, or null when it is unavailable.</returns>
    IInstalledSoftwareRegistryKey OpenSubKey(RegistryHive hive, RegistryView view, string subkeyName);
}
