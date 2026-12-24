// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

/// <summary>This structure is returned when WFQuerySessionInformation is called with WFInfoClasses.SessionTime.</summary>
/// <remarks>The native fields hold the number of 100-nanosecond intervals since January 1, 1601 in UTC, like a FILETIME.</remarks>
[StructLayout(LayoutKind.Sequential)]
[System.Diagnostics.DebuggerDisplay("Logon: {LogonTime}, last input: {LastInputTime}")]
public readonly struct SessionTime : IEquatable<SessionTime>
{
    /// <summary>The time that a native value of zero stands for.</summary>
    private static readonly DateTimeOffset FileTimeOrigin = new(1601, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The connect time.</summary>
    private readonly long _connectTime;

    /// <summary>The disconnect time.</summary>
    private readonly long _disconnectTime;

    /// <summary>The last input time.</summary>
    private readonly long _lastInputTime;

    /// <summary>The logon time.</summary>
    private readonly long _logonTime;

    /// <summary>The current time.</summary>
    private readonly long _currentTime;

    /// <summary>Initializes a new instance of the <see cref="SessionTime"/> struct.</summary>
    /// <param name="connectTime">The connect time.</param>
    /// <param name="disconnectTime">The disconnect time.</param>
    /// <param name="lastInputTime">The last input time.</param>
    /// <param name="logonTime">The logon time.</param>
    /// <param name="currentTime">The current time.</param>
    internal SessionTime(long connectTime, long disconnectTime, long lastInputTime, long logonTime, long currentTime)
    {
        _connectTime = connectTime;
        _disconnectTime = disconnectTime;
        _lastInputTime = lastInputTime;
        _logonTime = logonTime;
        _currentTime = currentTime;
    }

    /// <summary>Gets the connect time in UTC, or <see langword="null" /> when WFAPI gives no valid time.</summary>
    public DateTimeOffset? ConnectTime => ToTime(_connectTime);

    /// <summary>Gets the last disconnect time in UTC, or <see langword="null" /> when WFAPI gives no valid time.</summary>
    public DateTimeOffset? DisconnectTime => ToTime(_disconnectTime);

    /// <summary>Gets the last input time in UTC, or <see langword="null" /> when WFAPI gives no valid time.</summary>
    public DateTimeOffset? LastInputTime => ToTime(_lastInputTime);

    /// <summary>Gets the logon time in UTC, or <see langword="null" /> when WFAPI gives no valid time.</summary>
    public DateTimeOffset? LogonTime => ToTime(_logonTime);

    /// <summary>Gets the time of the query in UTC, or <see langword="null" /> when WFAPI gives no valid time.</summary>
    public DateTimeOffset? CurrentTime => ToTime(_currentTime);

    /// <summary>Determines whether two values are equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are equal; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(SessionTime left, SessionTime right) => left.Equals(right);

    /// <summary>Determines whether two values are not equal.</summary>
    /// <param name="left">The first value to compare.</param>
    /// <param name="right">The second value to compare.</param>
    /// <returns><see langword="true"/> if the values are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(SessionTime left, SessionTime right) => !left.Equals(right);

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is SessionTime other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(SessionTime other) =>
        _connectTime == other._connectTime
        && _disconnectTime == other._disconnectTime
        && _lastInputTime == other._lastInputTime
        && _logonTime == other._logonTime
        && _currentTime == other._currentTime;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(
        _connectTime,
        _disconnectTime,
        _lastInputTime,
        _logonTime,
        _currentTime);

    /// <inheritdoc/>
    public override string ToString() => $"{ConnectTime:O}|{DisconnectTime:O}|{LastInputTime:O}|{LogonTime:O}|{CurrentTime:O}";

    /// <summary>Converts a native time.</summary>
    /// <param name="fileTime">The number of 100-nanosecond intervals since January 1, 1601.</param>
    /// <returns>The time in UTC, or <see langword="null" /> when the number is not a time after 1601 and before the year 10000.</returns>
    private static DateTimeOffset? ToTime(long fileTime) =>
        fileTime > 0 && fileTime <= DateTime.MaxValue.Ticks - FileTimeOrigin.Ticks ? FileTimeOrigin.AddTicks(fileTime) : null;
}
