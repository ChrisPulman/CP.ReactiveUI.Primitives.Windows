// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Changes who can use a key of the current user.</summary>
internal static class RegistryAccess
{
    /// <summary>Refuses this user access to a key, which also counts in an elevated process.</summary>
    /// <param name="path">The path below <c>HKEY_CURRENT_USER</c>.</param>
    /// <param name="rights">The refused rights.</param>
    /// <returns>An object that allows it again.</returns>
    internal static IDisposable Deny(string path, RegistryRights rights)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var rule = new RegistryAccessRule(identity.User!, rights, AccessControlType.Deny);
        var key = Registry.CurrentUser.OpenSubKey(path, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadPermissions)!;
        var security = key.GetAccessControl(AccessControlSections.Access);
        security.AddAccessRule(rule);
        key.SetAccessControl(security);
        return Scope.Create((Key: key, Security: security, Rule: rule), static access =>
        {
            _ = access.Security.RemoveAccessRule(access.Rule);
            access.Key.SetAccessControl(access.Security);
            access.Key.Dispose();
        });
    }
}
