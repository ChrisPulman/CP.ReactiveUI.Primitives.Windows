// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Win32;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies error messages, error codes, message times and the Windows version.</summary>
public sealed class Win32MessageAndVersionTests
{
    /// <summary>Defines the length of a message which does not fit in the first buffer.</summary>
    private const int LongMessageLength = 300;

    /// <summary>Defines the largest message buffer in characters.</summary>
    private const int LargestCapacity = 32_767;

    /// <summary>Defines the message age in milliseconds.</summary>
    private const int MessageAge = 1000;

    /// <summary>Verifies that success is translated to S_OK and an error to a Win32 failure code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetHResult_TranslatesSuccessAndErrorsAsync()
    {
        const int AccessDeniedResult = unchecked((int)0x80070005);

        await Assert.That((int)Win32.GetHResult(Win32Error.Success)).IsEqualTo(Zero);
        await Assert.That(unchecked((int)Win32.GetHResult(Win32Error.AccessDenied))).IsEqualTo(AccessDeniedResult);
    }

    /// <summary>Verifies that a message which does not fit in the first buffer is read with a larger one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetMessage_WithALongMessage_ReturnsTheWholeMessageAsync()
    {
        var expected = new string('m', LongMessageLength);
        var capacities = new List<int>();

        var message = Win32.GetMessage(
            Win32Error.AccessDenied,
            Three,
            (messageId, languageId, buffer, capacity) =>
            {
                capacities.Add(capacity);
                return messageId == (uint)Win32Error.AccessDenied && languageId == Three ? WriteMessage($"{expected}\r\n", buffer, capacity) : Zero;
            });

        await Assert.That(message).IsEqualTo(expected);
        await Assert.That(capacities.Count).IsEqualTo(Two);
        await Assert.That(capacities[One]).IsEqualTo(LargestCapacity);
    }

    /// <summary>Verifies that only the characters at the end and the line breaks are removed from a message.</summary>
    /// <param name="native">The message which Windows returns.</param>
    /// <param name="expected">The expected message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Access is denied.\r\n", "Access is denied.")]
    [Arguments("first \r\nsecond \r\n", "first second")]
    [Arguments("Cafe\u0301 \u0938\u094d\u0924\u0947 100%.\r\n", "Cafe\u0301 \u0938\u094d\u0924\u0947 100%.")]
    [Arguments("text\0\t \r\n", "text")]
    [Arguments("a\0b", "a\0b")]
    [Arguments("", "Unknown error (0x5)")]
    [Arguments("\r\n", "Unknown error (0x5)")]
    public async Task GetMessage_KeepsTheTextOfTheMessageAsync(string native, string expected) =>
        await Assert.That(Win32.GetMessage(Win32Error.AccessDenied, 0U, (_, _, buffer, capacity) => WriteMessage(native, buffer, capacity))).IsEqualTo(expected);

    /// <summary>Verifies the messages of the running system.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetMessage_FromTheSystem_EqualsTheMessageOfTheExceptionAsync()
    {
        const int UnusedErrorCode = 0x2FFF_FFFF;
        const char SentenceEnd = '.';

        // .NET Framework removes the period at the end of the message of an exception.
        await Assert.That(Win32.GetMessage(Win32Error.AccessDenied).TrimEnd(SentenceEnd))
            .IsEqualTo(new Win32Exception((int)Win32Error.AccessDenied).Message.TrimEnd(SentenceEnd));
        await Assert.That(Win32.GetMessage((Win32Error)UnusedErrorCode)).IsEqualTo("Unknown error (0x2fffffff)");
    }

    /// <summary>Verifies that the age of a message is right when the 32-bit tick count passes its middle or starts again.</summary>
    /// <param name="currentTickCount">The current tick count.</param>
    /// <param name="messageTime">The tick count of the message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(5000UL, 4000U)]
    [Arguments(0x8000_03E8UL, 0x8000_0000U)]
    [Arguments(0x8000_01F4UL, 0x7FFF_FE0CU)]
    [Arguments(0x1_0000_01F4UL, 0xFFFF_FE0CU)]
    [Arguments(0x5_FFFF_FFFFUL, 0xFFFF_FC17U)]
    public async Task Msg_GetAge_HandlesEveryTickCountAsync(ulong currentTickCount, uint messageTime) =>
        await Assert.That(Msg.GetAge(currentTickCount, messageTime)).IsEqualTo(TimeSpan.FromMilliseconds(MessageAge));

    /// <summary>Verifies that the time of a message is its age before the current time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Msg_GetTime_SubtractsTheAgeFromTheCurrentTimeAsync()
    {
        const uint MessageTime = 4000U;
        var now = new DateTimeOffset(2026, One, Two, Three, Four, Five, TimeSpan.Zero);

        await Assert.That(CreateMessage(MessageTime).GetTime(now, MessageTime + MessageAge)).IsEqualTo(now.AddMilliseconds(-MessageAge));
    }

    /// <summary>Verifies that a message with the tick count of Windows, which includes the time asleep, has the current time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Msg_Time_IsTheTimeOfTheTickAsync()
    {
        var message = CreateMessage(unchecked((uint)Kernel32Api.GetTickCount64()));

        var difference = TimeProvider.System.GetLocalNow() - message.Time;

        await Assert.That(difference.Duration()).IsLessThan(TimeSpan.FromMinutes(One));
    }

    /// <summary>Verifies that an attribute lookup rejects a missing value or attribute type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAttributeOfType_WithoutAnArgument_ThrowsAsync()
    {
        const Enum MissingValue = null;

        await Assert.That(static () => MissingValue.GetAttributeOfType(typeof(DescriptionAttribute))).Throws<ArgumentNullException>();
        await Assert.That(static () => MissingValue.GetEnumDescription()).Throws<ArgumentNullException>();
        await Assert.That(static () => Win32Error.Success.GetAttributeOfType(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the reported version is the one of the running system on every framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WinVersion_HasTheBuildOfTheRunningSystemAsync()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var build = (string)key.GetValue("CurrentBuildNumber");

        await Assert.That(WindowsVersion.WinVersion.Build.ToString(CultureInfo.InvariantCulture)).IsEqualTo(build);
        await Assert.That(WindowsVersion.WinVersion).IsEqualTo(WindowsVersion.SystemVersion);
    }

    /// <summary>Verifies that a test override changes the reported version but not the system version.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemVersion_IsNotChangedByAnOverrideAsync()
    {
        var expected = WindowsVersion.WinVersion;
        using var overrides = WindowsVersion.OverrideVersionProviderForTesting(static () => new(One, Two, Three));

        await Assert.That(WindowsVersion.WinVersion).IsEqualTo(new(One, Two, Three));
        await Assert.That(WindowsVersion.SystemVersion).IsEqualTo(expected);
    }

    /// <summary>Creates a window message with a time.</summary>
    /// <param name="time">The tick count of the message in milliseconds.</param>
    /// <returns>The window message.</returns>
    private static Msg CreateMessage(uint time)
    {
        const int TimeOffsetFor64Bit = 32;
        const int TimeOffsetFor32Bit = 16;
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<Msg>());
        try
        {
            Marshal.StructureToPtr(default(Msg), buffer, fDeleteOld: false);
            Marshal.WriteInt32(buffer, IntPtr.Size == Eight ? TimeOffsetFor64Bit : TimeOffsetFor32Bit, unchecked((int)time));
            return Marshal.PtrToStructure<Msg>(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Writes a message the way FormatMessage does: nothing when the message and its null character do not fit.</summary>
    /// <param name="message">The message to write.</param>
    /// <param name="buffer">The native buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of written characters without the terminating null character.</returns>
    private static int WriteMessage(string message, IntPtr buffer, int capacity)
    {
        if (message.Length >= capacity)
        {
            return Zero;
        }

        Marshal.Copy(message.ToCharArray(), Zero, buffer, message.Length);
        Marshal.WriteInt16(buffer, message.Length * sizeof(char), Zero);
        return message.Length;
    }
}
