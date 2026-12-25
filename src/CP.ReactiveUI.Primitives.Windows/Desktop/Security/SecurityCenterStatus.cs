// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>The state of Windows Security Center. A value is null when Security Center does not give an answer for it.</summary>
/// <param name="Firewall">The health of all firewalls together.</param>
/// <param name="Antivirus">The health of all antivirus products together.</param>
/// <param name="AutomaticUpdates">The health of the Windows Update settings.</param>
/// <param name="InternetSettings">The health of the internet zone settings.</param>
/// <param name="UserAccountControl">The health of the User Account Control settings.</param>
[DebuggerDisplay("Firewall: {Firewall}, antivirus: {Antivirus}")]
public sealed record SecurityCenterStatus(
    SecurityHealth? Firewall,
    SecurityHealth? Antivirus,
    SecurityHealth? AutomaticUpdates,
    SecurityHealth? InternetSettings,
    SecurityHealth? UserAccountControl)
{
    /// <summary>
    /// Gets a value indicating whether Windows Security Center answered. Windows Server has no Security Center, and on other editions its
    /// service does not run for a short time after Windows started.
    /// </summary>
    public bool IsAvailable => Firewall is not null;
}
