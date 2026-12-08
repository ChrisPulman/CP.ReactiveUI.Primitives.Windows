// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Flags for the CURSOR_INFO "flags" field, see: https://msdn.microsoft.com/en-us/library/windows/desktop/ms648381.aspx.</summary>
[Flags]
public enum CursorInfoFlags
{
    /// <summary>The cursor is hidden.</summary>
    None = 0,

    /// <summary>Cursor is showing.</summary>
    Showing = 1 << 0,

    /// <summary>Cursor is suppressed.</summary>
    Suppressed = 1 << 1,
}
