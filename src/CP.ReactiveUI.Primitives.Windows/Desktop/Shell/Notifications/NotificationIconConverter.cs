// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>Converts the values of a notification icon to the native structures, as bytes in the layout of this process.</summary>
internal static class NotificationIconConverter
{
    /// <summary>NOTIFYICON_VERSION_4, the behavior since Windows Vista. The calls that do not set the version ignore it.</summary>
    private const uint Version4 = 4;

    /// <summary>NIF_MESSAGE, NIF_ICON and NIF_TIP, which every call has.</summary>
    private const uint RequiredFlags = 0x07;

    /// <summary>NIF_INFO, which shows or removes the balloon.</summary>
    private const uint InfoFlag = 0x10;

    /// <summary>NIF_GUID, which every call for an icon with a GUID needs.</summary>
    private const uint IdentityFlag = 0x20;

    /// <summary>NIF_REALTIME, which drops a balloon that cannot be shown immediately.</summary>
    private const uint RealTimeFlag = 0x40;

    /// <summary>NIF_SHOWTIP, without which Windows leaves the tooltip to the application.</summary>
    private const uint ShowToolTipFlag = 0x80;

    /// <summary>NIIF_NOSOUND, which shows the balloon without a sound.</summary>
    private const uint NoSoundFlag = 0x10;

    /// <summary>NIIF_LARGE_ICON, which shows the large size of the icon.</summary>
    private const uint LargeIconFlag = 0x20;

    /// <summary>NIIF_RESPECT_QUIET_TIME, which drops the balloon during quiet time.</summary>
    private const uint RespectQuietTimeFlag = 0x80;

    /// <summary>Creates a NOTIFYICONDATAW structure: 976 bytes in a 64-bit process and 956 bytes in a 32-bit process.</summary>
    /// <param name="request">The values.</param>
    /// <returns>The bytes of the structure.</returns>
    internal static byte[] ToData(NotificationIconRequest request)
    {
        List<byte> data = [];
        var balloon = request.Balloon;
        AddNumber(data, 0); // cbSize, which Complete sets.
        AddPointer(data, request.WindowHandle);
        AddNumber(data, request.Id);
        AddNumber(data, GetFlags(request));
        AddNumber(data, request.CallbackMessage);
        AddPointer(data, request.IconHandle);
        AddText(data, request.ToolTip, NotificationIcon.MaximumToolTipLength);
        AddNumber(data, 0); // dwState
        AddNumber(data, 0); // dwStateMask
        AddText(data, balloon?.Text, NotificationBalloon.MaximumTextLength);
        AddNumber(data, Version4);
        AddText(data, balloon?.Title, NotificationBalloon.MaximumTitleLength);
        AddNumber(data, balloon is null ? 0 : GetInfoFlags(balloon));
        data.AddRange(request.Identity.ToByteArray());
        AddPointer(data, request.BalloonIconHandle);
        return Complete(data);
    }

    /// <summary>Creates a NOTIFYICONIDENTIFIER structure: 40 bytes in a 64-bit process and 28 bytes in a 32-bit process.</summary>
    /// <param name="request">The values.</param>
    /// <returns>The bytes of the structure.</returns>
    internal static byte[] ToIdentifier(NotificationIconRequest request)
    {
        List<byte> data = [];
        AddNumber(data, 0); // cbSize, which Complete sets.
        AddPointer(data, request.WindowHandle);
        AddNumber(data, request.Id);
        data.AddRange(request.Identity.ToByteArray());
        return Complete(data);
    }

    /// <summary>Gets the NIF flags.</summary>
    /// <param name="request">The values.</param>
    /// <returns>The flags.</returns>
    private static uint GetFlags(NotificationIconRequest request) =>
        RequiredFlags
        | (request.ToolTip.Length == 0 ? 0 : ShowToolTipFlag)
        | (request.Identity == Guid.Empty ? 0 : IdentityFlag)
        | (request.ChangesBalloon ? InfoFlag : 0)
        | (request.Balloon is { IsRealTime: true } ? RealTimeFlag : 0);

    /// <summary>Gets the NIIF flags. The members of <see cref="NotificationBalloonIcon"/> have the values of NIIF_NONE to NIIF_USER.</summary>
    /// <param name="balloon">The balloon.</param>
    /// <returns>The flags.</returns>
    private static uint GetInfoFlags(NotificationBalloon balloon) =>
        (uint)balloon.Icon
        | (balloon.IsSilent ? NoSoundFlag : 0)
        | (balloon.IsLargeIcon ? LargeIconFlag : 0)
        | (balloon.RespectsQuietTime ? RespectQuietTimeFlag : 0);

    /// <summary>Adds a DWORD field.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddNumber(List<byte> data, uint value) => data.AddRange(BitConverter.GetBytes(value));

    /// <summary>Adds a handle field, which starts at a multiple of its size.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="value">The value.</param>
    private static void AddPointer(List<byte> data, IntPtr value)
    {
        Align(data);
        data.AddRange(new ArraySegment<byte>(BitConverter.GetBytes(value.ToInt64()), 0, IntPtr.Size));
    }

    /// <summary>Adds a text field. A text that is too long is cut, but never inside a surrogate pair.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="text">The text, or null for an empty one.</param>
    /// <param name="maximumLength">The number of characters of the field without the null character.</param>
    private static void AddText(List<byte> data, string? text, int maximumLength)
    {
        var characters = new char[maximumLength + 1];
        var source = text.AsSpan();
        var length = Math.Min(source.Length, maximumLength);
        if (length < source.Length && char.IsHighSurrogate(source[length - 1]))
        {
            length--;
        }

        source.Slice(0, length).CopyTo(characters);
        data.AddRange(Encoding.Unicode.GetBytes(characters));
    }

    /// <summary>Adds zeros up to the next multiple of the size of a pointer.</summary>
    /// <param name="data">The structure.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Align(List<byte> data) => data.AddRange(new byte[(IntPtr.Size - (data.Count % IntPtr.Size)) % IntPtr.Size]);

    /// <summary>Adds the zeros at the end and sets the size, which is the first field.</summary>
    /// <param name="data">The structure.</param>
    /// <returns>The bytes of the structure.</returns>
    private static byte[] Complete(List<byte> data)
    {
        Align(data);
        var bytes = data.ToArray();
        BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 0);
        return bytes;
    }
}
