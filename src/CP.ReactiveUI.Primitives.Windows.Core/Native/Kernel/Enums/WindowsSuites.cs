// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

/// <summary>
///     A bit mask that identifies the product suites available on the system. This member can be a combination of the
///     following values.
///     See
///     <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms724833(v=vs.85).aspx">OSVERSIONINFOEX structure</a>
/// </summary>
[Flags]
public enum WindowsSuites
{
    /// <summary>Microsoft Small Business Server was once installed on the system..</summary>
    None = 0,

    /// <summary>Microsoft Small Business Server was once installed on the system..</summary>
    [Description("Microsoft Small Business Server was once installed on the system.")]
    SmallBusiness = 1 << 0,

    /// <summary>Enterprise Edition, or Advanced Server is installed..</summary>
    [Description("Enterprise Edition, or Advanced Server is installed.")]
    Enterprise = 1 << 1,

    /// <summary>Microsoft BackOffice components are installed..</summary>
    [Description("Microsoft BackOffice components are installed.")]
    BackOffice = 1 << 2,

    /// <summary>The CommunicationServer value.</summary>
    [Description("CommunicationServer")]
    CommunicationServer = 1 << 3,

    /// <summary>Terminal Services is installed..</summary>
    [Description("Terminal Services is installed.")]
    TerminalServer = 1 << 4,

    /// <summary>Microsoft Small Business Server is installed with the restrictive client license in force..</summary>
    [Description(
        "Microsoft Small Business Server is installed with the restrictive client license in force.")]
    SmallBusinessRestricted = 1 << 5,

    /// <summary>Windows XP Embedded is installed..</summary>
    [Description("Windows XP Embedded is installed.")]
    EmbeddedNT = 1 << 6,

    /// <summary>Windows Server 2008 Datacenter, Windows Server 2003, Datacenter Edition, or Windows 2000 Datacenter Server is installed..</summary>
    [Description(
        "Windows Server 2008 Datacenter, Windows Server 2003, Datacenter Edition, or Windows 2000 Datacenter Server is installed.")]
    DataCenter = 1 << 7,

    /// <summary>Remote Desktop is supported, but only one interactive session is supported..</summary>
    [Description("Remote Desktop is supported, but only one interactive session is supported.")]
    SingleUserTS = 1 << 8,

    /// <summary>Home Edition is installed.</summary>
    [Description(" Home Edition is installed")]
    Personal = 1 << 9,

    /// <summary>Web Edition is installed..</summary>
    [Description("Web Edition is installed.")]
    Blade = 1 << 10,

    /// <summary>Embedded 'restricted'..</summary>
    [Description("Embedded 'restricted'.")]
    EmbeddedRestricted = 1 << 11,

    /// <summary>Security appliance.</summary>
    [Description("Security appliance")]
    SecurityAppliance = 1 << 12,

    /// <summary>Storage Server is installed.</summary>
    [Description("Storage Server is installed")]
    StorageServer = 1 << 13,

    /// <summary>Windows Server 2003, Compute Cluster Edition is installed..</summary>
    [Description("Windows Server 2003, Compute Cluster Edition is installed.")]
    ComputeServer = 1 << 14,

    /// <summary>Windows Home Server is installed..</summary>
    [Description("Windows Home Server is installed.")]
    WHServer = 1 << 15,
}
