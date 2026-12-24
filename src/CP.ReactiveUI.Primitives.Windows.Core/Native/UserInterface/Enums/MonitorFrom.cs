// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>
///     Selects what MonitorFromRect and MonitorFromWindow return when the rectangle or window does not intersect any display monitor,
///     see <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/dd145063(v=vs.85).aspx">MonitorFromRect function</a>
///     or see <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/dd145064(v=vs.85).aspx">MonitorFromWindow function</a>
/// </summary>
public enum MonitorFrom
{
    /// <summary>Returns NULL (MONITOR_DEFAULTTONULL).</summary>
    DefaultToNull = 0,

    /// <summary>Returns NULL, the same as <see cref="DefaultToNull" />.</summary>
    None = DefaultToNull,

    /// <summary>Returns a handle to the primary display monitor (MONITOR_DEFAULTTOPRIMARY).</summary>
    DefaultToPrimary = 1,

    /// <summary>Returns a handle to the display monitor that is nearest to the rectangle or window (MONITOR_DEFAULTTONEAREST).</summary>
    DefaultToNearest = 2,
}
