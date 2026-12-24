// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

/// <summary>This structure is returned when WFQuerySessionInformation is called with WFInfoClasses.UserInfo.</summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
[System.Diagnostics.DebuggerDisplay("Connection: {ConnectionName,nq}")]
public readonly struct UserInfo : IEquatable<UserInfo>
{
    /// <summary>The user name.</summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    private readonly string _userName;

    /// <summary>The domain name.</summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    private readonly string _domainName;

    /// <summary>The connection name.</summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    private readonly string _connectionName;

    /// <summary>Initializes a new instance of the <see cref="UserInfo"/> struct.</summary>
    /// <param name="userName">The user name.</param>
    /// <param name="domainName">The domain name.</param>
    /// <param name="connectionName">The connection name.</param>
    internal UserInfo(string userName, string domainName, string connectionName)
    {
        _userName = userName;
        _domainName = domainName;
        _connectionName = connectionName;
    }

    /// <summary>Gets the user name, or an empty string when WFAPI gives none.</summary>
    public string Username => _userName ?? string.Empty;

    /// <summary>Gets the domain name, or an empty string when WFAPI gives none.</summary>
    public string Domain => _domainName ?? string.Empty;

    /// <summary>Gets the value of <see cref="Domain" />, which is the property to use.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string Domainname => Domain;

    /// <summary>Gets the connection name, or an empty string when WFAPI gives none.</summary>
    public string ConnectionName => _connectionName ?? string.Empty;

    /// <summary>Determines whether two values are equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are equal; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(UserInfo left, UserInfo right) => left.Equals(right);

    /// <summary>Determines whether two values are not equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(UserInfo left, UserInfo right) => !left.Equals(right);

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is UserInfo other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(UserInfo other) =>
        string.Equals(Username, other.Username, StringComparison.Ordinal)
        && string.Equals(Domain, other.Domain, StringComparison.Ordinal)
        && string.Equals(ConnectionName, other.ConnectionName, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(
        StringComparer.Ordinal.GetHashCode(Username),
        StringComparer.Ordinal.GetHashCode(Domain),
        StringComparer.Ordinal.GetHashCode(ConnectionName));

    /// <inheritdoc/>
    public override string ToString() => $"{Username}|{Domain}|{ConnectionName}";
}
