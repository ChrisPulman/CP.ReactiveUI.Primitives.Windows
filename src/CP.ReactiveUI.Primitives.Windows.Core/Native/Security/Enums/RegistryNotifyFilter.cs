// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.Security.Enums;

/// <summary>A value that indicates the changes that should be reported.</summary>
[Flags]
public enum RegistryNotifyFilter
{
    /// <summary>Notify the caller if a subkey is added or deleted.</summary>
    None = 0,

    /// <summary>Notify the caller if a subkey is added or deleted.</summary>
    ChangeName = 1 << 0,

    /// <summary>Notify the caller of changes to the attributes of the key.</summary>
    ChangeAttributes = 1 << 1,

    /// <summary>Notify the caller of changes to a value of the key.</summary>
    ChangeLastSet = 1 << 2,

    /// <summary>Notify the caller of changes to the security descriptor of the key.</summary>
    ChangeSecurity = 1 << 3,

    /// <summary>Indicates that the registration lifetime must not be tied to the issuing thread lifetime.</summary>
    ThreadAgnostic = 1 << 28,
}
