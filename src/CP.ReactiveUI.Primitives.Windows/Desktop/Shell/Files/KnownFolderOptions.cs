// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Changes how a known folder is looked up. The values are the native <c>KF_FLAG</c> values.</summary>
[Flags]
public enum KnownFolderOptions
{
    /// <summary>Return the path when the folder exists.</summary>
    None = 0,

    /// <summary>Return the default path, not the one the user selected.</summary>
    DefaultPath = 1 << 10,

    /// <summary>Return the path without a check that the folder exists.</summary>
    DoNotVerify = 1 << 14,

    /// <summary>Create the folder when it does not exist.</summary>
    Create = 1 << 15,
}
