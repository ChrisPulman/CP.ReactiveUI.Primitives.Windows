// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Contains a point-in-time, read-only Windows inventory.</summary>
[DebuggerDisplay("{UserName,nq} on {OperatingSystem,nq}")]
public sealed class EnvironmentSnapshot
{
    /// <summary>Gets or sets the operating system description.</summary>
    public string OperatingSystem { get; set; }

    /// <summary>Gets or sets the process architecture.</summary>
    public string Architecture { get; set; }

    /// <summary>Gets or sets the current identity.</summary>
    public string UserName { get; set; }

    /// <summary>Gets or sets the native process identifier.</summary>
    public int ProcessId { get; set; }

    /// <summary>Gets or sets the native thread identifier captured by the inspection worker.</summary>
    public int ThreadId { get; set; }

    /// <summary>Gets or sets a value indicating whether the token is an administrator token.</summary>
    public bool IsAdministrator { get; set; }

    /// <summary>Gets or sets the logon session SID.</summary>
    public string SessionId { get; set; }

    /// <summary>Gets or sets the product count from the standard Windows package.</summary>
    public int InstalledProductCount { get; set; }

    /// <summary>Gets or sets the number of sampled products with version or product-code metadata.</summary>
    public int PackageMetadataCount { get; set; }

    /// <summary>Gets or sets the bounded native window sample count.</summary>
    public int VisibleWindowSample { get; set; }

    /// <summary>Gets or sets the read-only legacy browser compatibility information.</summary>
    public string BrowserVersion { get; set; }

    /// <summary>Gets or sets the available system-drive bytes.</summary>
    public long AvailableSystemDriveBytes { get; set; }
}
