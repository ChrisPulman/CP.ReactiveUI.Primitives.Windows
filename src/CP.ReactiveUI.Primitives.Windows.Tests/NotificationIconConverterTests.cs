// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native structures of notification icons against the documented layout.</summary>
public sealed class NotificationIconConverterTests
{
    /// <summary>The size of a pointer in a 64-bit process.</summary>
    private const int WidePointer = 8;

    /// <summary>The flags of a call that has nothing optional: NIF_MESSAGE, NIF_ICON and NIF_TIP.</summary>
    private const uint RequiredFlags = 0x07;

    /// <summary>NOTIFYICON_VERSION_4 from shellapi.h.</summary>
    private const uint Version4 = 4;

    /// <summary>A handle value.</summary>
    private const int WindowHandle = 0x1234;

    /// <summary>Another handle value, which does not fit in 16 bits.</summary>
    private const int IconHandle = 0x12345678;

    /// <summary>The handle of a balloon icon.</summary>
    private const int BalloonIconHandle = 0x4321;

    /// <summary>The number of an icon.</summary>
    private const uint Id = 0xFFFE;

    /// <summary>The number of a message.</summary>
    private const uint CallbackMessage = 0xC123;

    /// <summary>The documented size of NOTIFYICONDATAW.</summary>
    private static readonly int DataSize = IsWide ? 976 : 956;

    /// <summary>The documented size of NOTIFYICONIDENTIFIER.</summary>
    private static readonly int IdentifierSize = IsWide ? 40 : 28;

    /// <summary>The offset of hWnd in both structures.</summary>
    private static readonly int WindowHandleOffset = IsWide ? 8 : 4;

    /// <summary>The offset of uID in both structures.</summary>
    private static readonly int IdOffset = IsWide ? 16 : 8;

    /// <summary>The offset of guidItem in NOTIFYICONIDENTIFIER.</summary>
    private static readonly int IdentifierIdentityOffset = IsWide ? 20 : 12;

    /// <summary>The offset of uFlags.</summary>
    private static readonly int FlagsOffset = IsWide ? 20 : 12;

    /// <summary>The offset of uCallbackMessage.</summary>
    private static readonly int CallbackMessageOffset = IsWide ? 24 : 16;

    /// <summary>The offset of hIcon.</summary>
    private static readonly int IconHandleOffset = IsWide ? 32 : 20;

    /// <summary>The offset of szTip.</summary>
    private static readonly int ToolTipOffset = IsWide ? 40 : 24;

    /// <summary>The offset of dwState.</summary>
    private static readonly int StateOffset = IsWide ? 296 : 280;

    /// <summary>The offset of dwStateMask.</summary>
    private static readonly int StateMaskOffset = IsWide ? 300 : 284;

    /// <summary>The offset of szInfo.</summary>
    private static readonly int InfoOffset = IsWide ? 304 : 288;

    /// <summary>The offset of uVersion.</summary>
    private static readonly int VersionOffset = IsWide ? 816 : 800;

    /// <summary>The offset of szInfoTitle.</summary>
    private static readonly int InfoTitleOffset = IsWide ? 820 : 804;

    /// <summary>The offset of dwInfoFlags.</summary>
    private static readonly int InfoFlagsOffset = IsWide ? 948 : 932;

    /// <summary>The offset of guidItem in NOTIFYICONDATAW.</summary>
    private static readonly int IdentityOffset = IsWide ? 952 : 936;

    /// <summary>The offset of hBalloonIcon.</summary>
    private static readonly int BalloonIconHandleOffset = IsWide ? 968 : 952;

    /// <summary>The GUID of an icon.</summary>
    private static readonly Guid Identity = new("5B1D5A4C-0C7F-4C2B-9B7E-6D5C1A0F2E31");

    /// <summary>Gets a value indicating whether the process has 64 bits.</summary>
    private static bool IsWide => IntPtr.Size == WidePointer;

    /// <summary>Verifies the size and the place of every field of NOTIFYICONDATAW.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToData_Balloon_HasDocumentedLayoutAsync()
    {
        var data = NotificationIconConverter.ToData(new()
        {
            WindowHandle = (IntPtr)WindowHandle,
            Id = Id,
            Identity = Identity,
            CallbackMessage = CallbackMessage,
            IconHandle = (IntPtr)IconHandle,
            ToolTip = "tip",
            ChangesBalloon = true,
            Balloon = new("title", "text") { Icon = NotificationBalloonIcon.Error },
            BalloonIconHandle = (IntPtr)BalloonIconHandle,
        });

        await Assert.That(data.Length).IsEqualTo(DataSize);
        await Assert.That(ReadNumber(data, 0)).IsEqualTo((uint)data.Length);
        await Assert.That(ReadPointer(data, WindowHandleOffset)).IsEqualTo(WindowHandle);
        await Assert.That(ReadNumber(data, IdOffset)).IsEqualTo(Id);
        await Assert.That(ReadNumber(data, FlagsOffset)).IsEqualTo(0xB7U);
        await Assert.That(ReadNumber(data, CallbackMessageOffset)).IsEqualTo(CallbackMessage);
        await Assert.That(ReadPointer(data, IconHandleOffset)).IsEqualTo(IconHandle);
        await Assert.That(ReadText(data, ToolTipOffset, OneHundredTwentyEight)).IsEqualTo("tip");
        await Assert.That(ReadNumber(data, StateOffset)).IsEqualTo(0U);
        await Assert.That(ReadNumber(data, StateMaskOffset)).IsEqualTo(0U);
        await Assert.That(ReadText(data, InfoOffset, TwoHundredFiftySix)).IsEqualTo("text");
        await Assert.That(ReadNumber(data, VersionOffset)).IsEqualTo(Version4);
        await Assert.That(ReadText(data, InfoTitleOffset, SixtyThree + One)).IsEqualTo("title");
        await Assert.That(ReadNumber(data, InfoFlagsOffset)).IsEqualTo(0x83U);
        await Assert.That(new Guid(data.AsSpan(IdentityOffset, Sixteen).ToArray())).IsEqualTo(Identity);
        await Assert.That(ReadPointer(data, BalloonIconHandleOffset)).IsEqualTo(BalloonIconHandle);
    }

    /// <summary>Verifies the size and the place of every field of NOTIFYICONIDENTIFIER.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToIdentifier_Identity_HasDocumentedLayoutAsync()
    {
        var data = NotificationIconConverter.ToIdentifier(new() { WindowHandle = (IntPtr)WindowHandle, Id = Id, Identity = Identity });

        await Assert.That(data.Length).IsEqualTo(IdentifierSize);
        await Assert.That(ReadNumber(data, 0)).IsEqualTo((uint)data.Length);
        await Assert.That(ReadPointer(data, WindowHandleOffset)).IsEqualTo(WindowHandle);
        await Assert.That(ReadNumber(data, IdOffset)).IsEqualTo(Id);
        await Assert.That(new Guid(data.AsSpan(IdentifierIdentityOffset, Sixteen).ToArray())).IsEqualTo(Identity);
    }

    /// <summary>Verifies each optional value has its own NIF flag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToData_OptionalValues_SetTheirFlagAsync()
    {
        await Assert.That(ReadFlags(new())).IsEqualTo(RequiredFlags);
        await Assert.That(ReadFlags(new() { ToolTip = "tip" })).IsEqualTo(RequiredFlags | 0x80);
        await Assert.That(ReadFlags(new() { Identity = Identity })).IsEqualTo(RequiredFlags | 0x20);
        await Assert.That(ReadFlags(new() { ChangesBalloon = true })).IsEqualTo(RequiredFlags | 0x10);
        await Assert.That(ReadFlags(new() { ChangesBalloon = true, Balloon = new(string.Empty, "text") { IsRealTime = true } }))
            .IsEqualTo(RequiredFlags | 0x50);
    }

    /// <summary>Verifies each property of a balloon has its NIIF value.</summary>
    /// <param name="icon">The icon.</param>
    /// <param name="isSilent">Whether the balloon has no sound.</param>
    /// <param name="isLargeIcon">Whether the icon is large.</param>
    /// <param name="respectsQuietTime">Whether the balloon is hidden during quiet time.</param>
    /// <param name="expected">The flags in shellapi.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(NotificationBalloonIcon.None, false, false, false, 0x00U)]
    [Arguments(NotificationBalloonIcon.Information, false, false, false, 0x01U)]
    [Arguments(NotificationBalloonIcon.Warning, false, false, false, 0x02U)]
    [Arguments(NotificationBalloonIcon.Error, true, false, false, 0x13U)]
    [Arguments(NotificationBalloonIcon.Custom, false, true, false, 0x24U)]
    [Arguments(NotificationBalloonIcon.None, false, false, true, 0x80U)]
    public async Task ToData_BalloonProperty_SetsItsFlagAsync(NotificationBalloonIcon icon, bool isSilent, bool isLargeIcon, bool respectsQuietTime, uint expected)
    {
        var data = NotificationIconConverter.ToData(new()
        {
            Balloon = new(string.Empty, "text") { Icon = icon, IsSilent = isSilent, IsLargeIcon = isLargeIcon, RespectsQuietTime = respectsQuietTime },
        });

        await Assert.That(ReadNumber(data, InfoFlagsOffset)).IsEqualTo(expected);
    }

    /// <summary>Verifies long texts are cut to the documented lengths, and never between the two halves of one character.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToData_LongTexts_AreCutAsync()
    {
        const string Emoji = "\U0001F4E7";
        var data = NotificationIconConverter.ToData(new()
        {
            ToolTip = Emoji.PadLeft(NotificationIcon.MaximumToolTipLength + One, 'x'),
            Balloon = new($"{Emoji}x".PadLeft(NotificationBalloon.MaximumTitleLength + One, 'x'), new('x', ThreeHundred)),
        });

        await Assert.That(ReadText(data, ToolTipOffset, OneHundredTwentyEight)).IsEqualTo(new('x', OneHundredTwentySeven - One));
        await Assert.That(ReadText(data, InfoOffset, TwoHundredFiftySix)).IsEqualTo(new('x', TwoHundredFiftyFive));
        await Assert.That(ReadText(data, InfoTitleOffset, SixtyThree + One)).IsEqualTo(Emoji.PadLeft(SixtyThree, 'x'));
    }

    /// <summary>Reads the NIF flags of a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The flags.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ReadFlags(NotificationIconRequest request) => ReadNumber(NotificationIconConverter.ToData(request), FlagsOffset);

    /// <summary>Reads a DWORD.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="offset">The documented place.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ReadNumber(byte[] data, int offset) => BitConverter.ToUInt32(data, offset);

    /// <summary>Reads a handle.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="offset">The documented place.</param>
    /// <returns>The value.</returns>
    private static long ReadPointer(byte[] data, int offset) => IsWide ? BitConverter.ToInt64(data, offset) : BitConverter.ToInt32(data, offset);

    /// <summary>Reads a text field up to its null character.</summary>
    /// <param name="data">The structure.</param>
    /// <param name="offset">The documented place.</param>
    /// <param name="capacity">The documented number of characters, with the null character.</param>
    /// <returns>The text.</returns>
    private static string ReadText(byte[] data, int offset, int capacity)
    {
        var text = Encoding.Unicode.GetString(data, offset, capacity * sizeof(char));
        return text.Substring(Zero, text.IndexOf('\0'));
    }
}
