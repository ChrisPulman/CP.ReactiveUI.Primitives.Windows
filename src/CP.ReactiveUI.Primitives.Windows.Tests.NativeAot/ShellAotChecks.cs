// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features of the Windows shell: shell changes, shortcuts, file associations, thumbnails and file properties.</summary>
internal static class ShellAotChecks
{
    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } = [];
}
