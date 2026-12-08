// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;

/// <summary>Used by RegOpenKeyEx.</summary>
[Flags]
public enum RegistryKeySecurityAccessRights
{
    /// <summary>Required to query the values of a registry key.</summary>
    None = 0,

    /// <summary>Required to query the values of a registry key.</summary>
    QueryValue = 1 << 0,

    /// <summary>Required to create, delete, or set a registry value.</summary>
    SetValue = 1 << 1,

    /// <summary>Required to create a subkey of a registry key.</summary>
    CreateSubKey = 1 << 2,

    /// <summary>Required to enumerate the subkeys of a registry key.</summary>
    EnumerateSubKeys = 1 << 3,

    /// <summary>Required to request change notifications for a registry key or for subkeys of a registry key.</summary>
    Notify = 1 << 4,

    /// <summary>Reserved for system use.</summary>
    CreateLink = 1 << 5,

    /// <summary>Required to delete an object.</summary>
    Delete = 1 << 16,

    /// <summary>Indicates that an application on 64-bit Windows should operate on the 32-bit registry view.</summary>
    WoW6432 = 1 << 9,

    /// <summary>Indicates that an application on 64-bit Windows should operate on the 64-bit registry view.</summary>
    Wow6464 = 1 << 8,

    /// <summary>Required to read security descriptor information.</summary>
    ReadControl = 1 << 17,

    /// <summary>Required to modify the discretionary access control list.</summary>
    WriteDac = 1 << 18,

    /// <summary>Required to modify the owner in the security descriptor.</summary>
    WriteOwner = 1 << 19,

    /// <summary>Required to use the object for synchronization.</summary>
    Synchronize = 1 << 20,
}
