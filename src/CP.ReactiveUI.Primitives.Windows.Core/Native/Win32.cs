// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Helper class for Win32 errors.</summary>
public static class Win32
{
    /// <summary>The HRESULT facility prefix used for Win32 errors.</summary>
    private const uint HResultFacilityWin32 = 2_147_942_400U;

    /// <summary>The HRESULT severity bit used to identify failures.</summary>
    private const uint HResultSeverityFailure = 2_147_483_648U;

    /// <summary>The mask used to keep the Win32 error code portion.</summary>
    private const uint HResultCodeMask = 65_535U;

    /// <summary>The FormatMessage flags used to retrieve system messages.</summary>
    private const uint FormatMessageFlags = 12_800U;

    /// <summary>The stack buffer length for formatted messages.</summary>
    private const int MessageBufferCapacity = 256;

    /// <summary>The largest number of characters which FormatMessage writes to a buffer.</summary>
    private const int MaximumMessageBufferCapacity = 32_767;

    /// <summary>Get the error code from the Win32Error.</summary>
    /// <param name="errorCode">The Win32 error code.</param>
    /// <returns>The HRESULT representation of the Win32 error, which is zero for <see cref="Win32Error.Success" />.</returns>
    public static long GetHResult(Win32Error errorCode)
    {
        if (errorCode == Win32Error.Success)
        {
            return 0L;
        }

        var error = unchecked((uint)errorCode);
        return (error & HResultSeverityFailure) != HResultSeverityFailure
            ? HResultFacilityWin32 | (error & HResultCodeMask)
            : unchecked((int)error);
    }

    /// <summary>Get the last Win32 error as an exception.</summary>
    /// <returns>The last Win32 error code recorded for the current thread.</returns>
    public static Win32Error GetLastErrorCode() =>
        (Win32Error)Marshal.GetLastWin32Error();

    /// <summary>Get the message for a Win32 error.</summary>
    /// <param name="errorCode">Win32Error</param>
    /// <returns>string with the message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetMessage(Win32Error errorCode) => GetMessage(errorCode, 0U);

    /// <summary>Get the message for a Win32 error.</summary>
    /// <param name="errorCode">Win32Error</param>
    /// <param name="languageId">
    ///     uint with language ID, see
    ///     <a href="https://msdn.microsoft.com/en-us/library/dd318693.aspx">here</a>
    /// </param>
    /// <returns>string with the message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string GetMessage(Win32Error errorCode, uint languageId) =>
        GetMessage(errorCode, languageId, FormatSystemMessage);

    /// <summary>Gets the message for a Win32 error from an operation, and calls it again with the largest buffer when the first buffer is too small.</summary>
    /// <param name="errorCode">The Win32 error code.</param>
    /// <param name="languageId">The requested language identifier.</param>
    /// <param name="formatMessage">
    /// Writes the message with an identifier and a language to a buffer with a capacity, and returns the number of written characters or zero.
    /// </param>
    /// <returns>The message, or a text with the error code when there is no message.</returns>
    internal static string GetMessage(
        Win32Error errorCode,
        uint languageId,
        Func<uint, uint, IntPtr, int, int> formatMessage)
    {
        var messageId = unchecked((uint)errorCode);
        var message = ReadMessage(messageId, languageId, stackalloc char[MessageBufferCapacity], formatMessage);
        if (message.Length == 0)
        {
            var largeBuffer = ArrayPool<char>.Shared.Rent(MaximumMessageBufferCapacity);
            message = ReadMessage(
                messageId,
                languageId,
                largeBuffer.AsSpan(0, MaximumMessageBufferCapacity),
                formatMessage);
            ArrayPool<char>.Shared.Return(largeBuffer);
        }

        return message.Length == 0
            ? $"Unknown error (0x{(int)errorCode:x})"
            : message.Replace("\r\n", string.Empty);
    }

    /// <summary>Reads a message without the control and white-space characters at its end.</summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="languageId">The requested language identifier.</param>
    /// <param name="buffer">The buffer for the message.</param>
    /// <param name="formatMessage">Writes the message to the buffer and returns the number of written characters or zero.</param>
    /// <returns>The message, or an empty string when nothing was written.</returns>
    private static unsafe string ReadMessage(
        uint messageId,
        uint languageId,
        Span<char> buffer,
        Func<uint, uint, IntPtr, int, int> formatMessage)
    {
        fixed (char* bufferPointer = &MemoryMarshal.GetReference(buffer))
        {
            var length = formatMessage(messageId, languageId, (IntPtr)bufferPointer, buffer.Length);
            while (length > 0 && IsTrailingCharacter(buffer[checked(length - 1)]))
            {
                length = checked(length - 1);
            }

            return length == 0 ? string.Empty : new(bufferPointer, 0, length);
        }
    }

    /// <summary>Determines whether a character is removed from the end of a message.</summary>
    /// <param name="character">The character to inspect.</param>
    /// <returns>true for control and white-space characters.</returns>
    private static bool IsTrailingCharacter(char character) =>
        char.IsControl(character) || char.IsWhiteSpace(character);

    /// <summary>Writes a system message to a buffer.</summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="languageId">The requested language identifier.</param>
    /// <param name="buffer">The UTF-16 buffer.</param>
    /// <param name="capacity">The buffer capacity in characters.</param>
    /// <returns>The number of written characters, or zero when there is no message or the buffer is too small.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe int FormatSystemMessage(uint messageId, uint languageId, IntPtr buffer, int capacity) =>
        NativeMethods.FormatMessage(
            FormatMessageFlags,
            IntPtr.Zero,
            messageId,
            languageId,
            (char*)buffer,
            capacity,
            IntPtr.Zero);

    /// <summary>Contains native Windows API bindings.</summary>
    private static class NativeMethods
    {
        /// <summary>The loaded kernel32 module handle.</summary>
        private static readonly IntPtr Kernel32Module = NativeLibrary.Load(
            Path.Combine(Environment.SystemDirectory, "kernel32.dll"));

        /// <summary>The exported FormatMessageW function pointer.</summary>
        private static readonly IntPtr FormatMessagePointer = NativeLibrary.GetExport(
            Kernel32Module,
            "FormatMessageW");

        /// <summary>Formats a system message string for the specified message identifier.</summary>
        /// <param name="flags">The formatting options.</param>
        /// <param name="source">The message source.</param>
        /// <param name="messageId">The requested message identifier.</param>
        /// <param name="languageId">The requested language identifier.</param>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="size">The destination buffer size.</param>
        /// <param name="arguments">Optional format arguments.</param>
        /// <returns>The number of characters written to the buffer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static unsafe int FormatMessage(
            uint flags,
            IntPtr source,
            uint messageId,
            uint languageId,
            char* buffer,
            int size,
            IntPtr arguments) =>
            (
                (delegate* unmanaged[Stdcall]<uint, IntPtr, uint, uint, char*, int, IntPtr, int>)
                    (void*)FormatMessagePointer)(flags, source, messageId, languageId, buffer, size, arguments);
    }
}
