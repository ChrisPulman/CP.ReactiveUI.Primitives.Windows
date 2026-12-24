// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Kernel;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Structs;

/// <summary>
/// This structure represents the message information of Windows
/// See <a href="https://docs.microsoft.com/en-us/windows/desktop/api/winuser/ns-winuser-tagmsg">tagMSG structure</a>
/// </summary>
[System.Diagnostics.DebuggerDisplay("Msg: {Handle}")]
[StructLayout(LayoutKind.Sequential, Pack = 8)]
public readonly struct Msg : IEquatable<Msg>
{
    /// <summary>The time source used to translate native message ticks.</summary>
    private static readonly TimeProvider Clock = TimeProvider.System;

    /// <summary>The window handle.</summary>
    private readonly IntPtr _windowHandle;

    /// <summary>The message identifier.</summary>
    private readonly WindowsMessages _message;

    /// <summary>The word parameter.</summary>
    private readonly UIntPtr _wordParam;

    /// <summary>The long parameter.</summary>
    private readonly UIntPtr _longParam;

    /// <summary>The message time.</summary>
    private readonly uint _time;

    /// <summary>The cursor position.</summary>
    private readonly NativePoint _cursorPosition;

    /// <summary>Gets the window handle value whose window procedure receives the message.</summary>
    public long Handle => _windowHandle.ToInt64();

    /// <summary>Gets the message identifier.</summary>
    public WindowsMessages Message => _message;

    /// <summary>Gets additional information about the message. The exact meaning depends on the value of the message member.</summary>
    public ulong WParam => _wordParam.ToUInt64();

    /// <summary>Gets additional information about the message. The exact meaning depends on the value of the message member.</summary>
    public ulong LParam => _longParam.ToUInt64();

    /// <summary>Gets the time of the message.</summary>
    public DateTimeOffset Time => GetTime(Clock.GetLocalNow(), Kernel32Api.GetTickCount64());

    /// <summary>Gets the cursor position, in screen coordinates, when the message was posted.</summary>
    public NativePoint CursorPosition => _cursorPosition;

    /// <summary>Gets the window whose window procedure receives the message.</summary>
    internal IntPtr WindowHandle => _windowHandle;

    /// <summary>Compares two message values for equality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> when the values are equal; otherwise <c>false</c>.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Msg left, Msg right) => left.Equals(right);

    /// <summary>Compares two message values for inequality.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns><c>true</c> when the values are not equal; otherwise <c>false</c>.</returns>
    public static bool operator !=(Msg left, Msg right) => !left.Equals(right);

    /// <inheritdoc />
    public bool Equals(Msg other) =>
        _windowHandle.Equals(other._windowHandle)
        && _message == other._message
        && _wordParam.Equals(other._wordParam)
        && _longParam.Equals(other._longParam)
        && _time == other._time
        && _cursorPosition.Equals(other._cursorPosition);

    /// <inheritdoc />
    public override bool Equals([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] object obj) =>
        obj is Msg other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(_windowHandle, _message, _wordParam, _longParam, _time, _cursorPosition);

    /// <summary>Gets the time between a message and the current tick count. The message time starts at zero again after 49.7 days.</summary>
    /// <param name="currentTickCount">The milliseconds since the system started, including the time that it was asleep.</param>
    /// <param name="messageTime">The tick count of the message in milliseconds.</param>
    /// <returns>The age of the message.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static TimeSpan GetAge(ulong currentTickCount, uint messageTime) =>
        TimeSpan.FromMilliseconds(unchecked((uint)currentTickCount - messageTime));

    /// <summary>Gets the time of the message from a moment and its tick count.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="currentTickCount">The milliseconds since the system started, including the time that it was asleep.</param>
    /// <returns>The time of the message.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal DateTimeOffset GetTime(DateTimeOffset now, ulong currentTickCount) => now.Subtract(GetAge(currentTickCount, _time));
}
