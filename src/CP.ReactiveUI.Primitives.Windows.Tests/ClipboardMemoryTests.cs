// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how clipboard data is written, read and owned.</summary>
public sealed class ClipboardMemoryTests
{
    /// <summary>The clipboard format used for raw data.</summary>
    private const uint FormatId = 0xCF01;

    /// <summary>The CF_UNICODETEXT format identifier.</summary>
    private const uint UnicodeText = (uint)StandardClipboardFormats.UnicodeText;

    /// <summary>The ERROR_CLIPBOARD_NOT_OPEN code.</summary>
    private const int ClipboardNotOpenError = 1418;

    /// <summary>The text exchanged by the tests.</summary>
    private const string Text = "text";

    /// <summary>The bytes exchanged by the tests.</summary>
    private static readonly byte[] Payload = [1, 2, 3, 4, 5];

    /// <summary>Verifies that accepted data stays allocated, because the clipboard owns it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AcceptedBytesBelongToTheClipboardAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetAsBytes(Payload, FormatId);

        await Assert.That(clipboard.UnlockCount).IsEqualTo(1);
        await Assert.That(token.GetAsBytes(FormatId).SequenceEqual(Payload)).IsTrue();
        await Assert.That(clipboard.UnlockCount).IsEqualTo(Two);
        await Assert.That(clipboard.FreeCount).IsEqualTo(0);
        await Assert.That(clipboard.LiveAllocations).IsEqualTo(1);
    }

    /// <summary>Verifies that every kind of rejected data is freed exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectedDataIsFreedOnceAsync()
    {
        using var clipboard = new HeapClipboard { RejectionError = ClipboardNotOpenError };
        using var token = new ClipboardAccessToken();
        Action[] writes =
        [
            () => token.SetAsBytes(Payload, FormatId),
            () => token.SetAsUnicodeString(Text),
            () => token.SetFileNames([Text]),
            () => token.SetAsStream(FormatId, new MemoryStream(Payload)),
            () => token.SetCanUploadToCloudClipboard(),
        ];

        for (var index = 0; index < writes.Length; index++)
        {
            var error = CaptureError(writes[index]);

            await Assert.That(error.NativeErrorCode).IsEqualTo(ClipboardNotOpenError);
            await Assert.That(clipboard.FreeCount).IsEqualTo(index + 1);
            await Assert.That(clipboard.LiveAllocations).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that missing content is reported before anything is allocated.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingContentIsRejectedAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        await Assert.That(() => token.SetAsBytes(null, FormatId)).Throws<ArgumentNullException>();
        await Assert.That(() => token.SetFileNames(null)).Throws<ArgumentNullException>();
        await Assert.That(() => token.SetAsStream(FormatId, null)).Throws<ArgumentNullException>();
        await Assert.That(() => token.SetAsStream(FormatId, null, 1)).Throws<ArgumentNullException>();
        await Assert.That(clipboard.SetCount).IsEqualTo(0);
    }

    /// <summary>Verifies that text ends at its first null character, whatever follows it in the clipboard memory.</summary>
    /// <param name="content">The characters in the clipboard memory.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("text\0junk", Text)]
    [Arguments("text\0", Text)]
    [Arguments(Text, Text)]
    [Arguments("\0junk", "")]
    [Arguments("", "")]
    public async Task TextEndsAtItsFirstNullCharacterAsync(string content, string expected)
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        clipboard.Put(UnicodeText, Encoding.Unicode.GetBytes(content));

        await Assert.That(token.GetAsUnicodeString()).IsEqualTo(expected);
    }

    /// <summary>Verifies that an odd trailing byte is not read as text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextIgnoresAnIncompleteCharacterAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        clipboard.Put(UnicodeText, [.. Encoding.Unicode.GetBytes(Text), 1]);

        await Assert.That(token.GetAsUnicodeString()).IsEqualTo(Text);
    }

    /// <summary>Verifies that text survives a round trip through memory that is larger than the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextRoundTripsThroughLargerMemoryAsync()
    {
        using var clipboard = new HeapClipboard { Padding = Sixteen };
        using var token = new ClipboardAccessToken();

        token.SetAsUnicodeString(Text);

        await Assert.That(token.GetAsUnicodeString()).IsEqualTo(Text);
    }

    /// <summary>Verifies that file names of any length survive a round trip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongFileNamesRoundTripAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();
        string[] files = [$@"C:\{new string('a', FourHundred)}.txt", @"C:\b.txt"];

        token.SetFileNames(files);

        await Assert.That(token.GetFileNames().SequenceEqual(files)).IsTrue();
        await Assert.That(clipboard.FreeCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a drop list without files gives no file names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyDropListHasNoFileNamesAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetFileNames([]);

        await Assert.That(new List<string>(token.GetFileNames()).Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a dropped file without a name is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnnamedDroppedFilesAreLeftOutAsync()
    {
        using var clipboard = new HeapClipboard();
        using var query = NativeMethods.OverrideDragQueryFileForTesting(static (_, index) => index == uint.MaxValue ? Two : 0);
        using var token = new ClipboardAccessToken();

        clipboard.Put((uint)StandardClipboardFormats.Drop, Payload);

        await Assert.That(new List<string>(token.GetFileNames()).Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a stream that fails leaves the clipboard unchanged and frees its memory once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailingStreamDoesNotReachTheClipboardAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();
        var stream = new ForwardOnlyStream(Payload, failAtEnd: true);

        await Assert.That(() => token.SetAsStream(FormatId, stream, Hundred)).Throws<IOException>();
        await Assert.That(clipboard.SetCount).IsEqualTo(0);
        await Assert.That(clipboard.FreeCount).IsEqualTo(1);
        await Assert.That(clipboard.UnlockCount).IsEqualTo(1);
    }

    /// <summary>Verifies that no more than the given size is copied from a stream that is longer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StreamIsCopiedUpToTheGivenSizeAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetAsStream(FormatId, new ForwardOnlyStream(Payload, failAtEnd: false), Three);

        await Assert.That(token.GetAsBytes(FormatId).AsSpan().SequenceEqual(Payload.AsSpan(0, Three))).IsTrue();
    }

    /// <summary>Verifies that streams of an unknown and of a known length are copied completely.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StreamRoundTripsAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetAsStream(FormatId, new ForwardOnlyStream(Payload, failAtEnd: false));
        var copied = token.TryGetAsStream(FormatId, out var first);
        token.SetAsStream(FormatId, new MemoryStream(Payload));
        var second = token.GetAsStream(FormatId);

        await Assert.That(copied).IsTrue();
        await Assert.That(((MemoryStream)first).ToArray().SequenceEqual(Payload)).IsTrue();
        await Assert.That(((MemoryStream)second).ToArray().SequenceEqual(Payload)).IsTrue();
    }

    /// <summary>Verifies that memory which cannot be locked is freed only when the library allocated it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnlockableMemoryIsFreedOnlyByItsOwnerAsync()
    {
        var freed = 0;
        using var operations = ClipboardInfoExtensions.OverrideOperationsForTesting(
            static _ => new(One),
            static _ => true,
            static (_, _) => new(Two),
            static _ => IntPtr.Zero,
            handle =>
            {
                freed += (int)handle;
                return IntPtr.Zero;
            });
        using var token = new ClipboardAccessToken();

        await Assert.That(() => token.ReadInfo(FormatId)).Throws<Win32Exception>();
        await Assert.That(freed).IsEqualTo(0);
        await Assert.That(() => token.WriteInfo(FormatId, 1)).Throws<Win32Exception>();
        await Assert.That(freed).IsEqualTo(Two);
    }

    /// <summary>Verifies that a missing format and a failure to read a present format are told apart.</summary>
    /// <param name="isAvailable">A value indicating whether the format is on the clipboard.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task OnlyAMissingFormatIsReportedAsNotAvailableAsync(bool isAvailable)
    {
        using var operations = ClipboardInfoExtensions.OverrideOperationsForTesting(
            static _ =>
            {
                SetLastError(ClipboardNotOpenError);
                return IntPtr.Zero;
            },
            _ =>
            {
                SetLastError(0);
                return isAvailable;
            },
            static (_, _) => IntPtr.Zero,
            static _ => IntPtr.Zero);
        using var token = new ClipboardAccessToken();

        var error = CaptureError(() => token.ReadInfo(FormatId));

        await Assert.That(error.Message.Contains("not available", StringComparison.Ordinal)).IsEqualTo(!isAvailable);
#if !NETFRAMEWORK
        await Assert.That(error.NativeErrorCode).IsEqualTo(ClipboardNotOpenError);
#endif
    }

    /// <summary>Verifies that a format rendered on demand reports a native failure, and accepts the zero handle of a success.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelayedRenderingReportsItsNativeErrorAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetDelayedRenderedContent(FormatId);
        await Assert.That(clipboard.SetCount).IsEqualTo(1);

        clipboard.RejectionError = ClipboardNotOpenError;
        var error = CaptureError(() => token.SetDelayedRenderedContent(StandardClipboardFormats.UnicodeText));
        await Assert.That(error.NativeErrorCode).IsEqualTo(ClipboardNotOpenError);
        await Assert.That(clipboard.FreeCount).IsEqualTo(0);
    }

    /// <summary>Verifies that clearing the clipboard removes its formats and reports a failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClearContentsReportsAFailureAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();
        token.SetAsBytes(Payload, FormatId);

        token.ClearContents();
        await Assert.That(new List<uint>(token.AvailableFormatIds()).Count).IsEqualTo(0);

        clipboard.RejectionError = ClipboardNotOpenError;
        await Assert.That(() => token.ClearContents()).Throws<Win32Exception>();
    }

    /// <summary>Verifies that the clipboard history and the cloud options are always written, and the exclusion only on request.</summary>
    /// <param name="isExcluded">A value indicating whether the content is excluded from monitoring.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ExclusionFormatIsWrittenOnlyOnRequestAsync(bool isExcluded)
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();
        if (isExcluded)
        {
            token.SetCloudClipboardOptions(canIncludeInHistory: false, canUploadToCloud: false, excludeFromMonitoring: true);
        }
        else
        {
            token.SetCloudClipboardOptions();
        }

        var expected = isExcluded ? 0 : 1;
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanIncludeInClipboardHistoryFormat)).IsEqualTo(expected);
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanUploadToCloudClipboardFormat)).IsEqualTo(expected);
        await Assert.That(clipboard.Contains(ClipboardCloudExtensions.ExcludeClipboardContentFromMonitorProcessingFormat)).IsEqualTo(isExcluded);
    }

    /// <summary>Verifies the methods that write a single cloud clipboard option.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SingleCloudOptionsAreWrittenAsync()
    {
        using var clipboard = new HeapClipboard();
        using var token = new ClipboardAccessToken();

        token.SetExcludeClipboardContentFromMonitorProcessing(exclude: false);
        await Assert.That(clipboard.SetCount).IsEqualTo(0);

        token.SetExcludeClipboardContentFromMonitorProcessing();
        token.SetCanIncludeInClipboardHistory();
        token.SetCanUploadToCloudClipboard(canUpload: false);
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.ExcludeClipboardContentFromMonitorProcessingFormat)).IsEqualTo(1);
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanIncludeInClipboardHistoryFormat)).IsEqualTo(1);
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanUploadToCloudClipboardFormat)).IsEqualTo(0);

        token.SetCanIncludeInClipboardHistory(canInclude: false);
        token.SetCanUploadToCloudClipboard();
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanIncludeInClipboardHistoryFormat)).IsEqualTo(0);
        await Assert.That(ReadNumber(token, ClipboardCloudExtensions.CanUploadToCloudClipboardFormat)).IsEqualTo(1);
    }

#if !NETFRAMEWORK
    /// <summary>Verifies that the import that empties the clipboard names the function that Windows exports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyClipboardImportNamesTheWindowsFunctionAsync()
    {
        var entryPoints = NativeImportMetadata.ReadEntryPoints(typeof(ClipboardNative).Assembly);

        await Assert.That(entryPoints).Contains("EmptyClipboard");
        await Assert.That(entryPoints).DoesNotContain("EmptyClipboardNative");
    }

#endif
    /// <summary>Verifies that Windows rejects changes while the clipboard is closed, and that the error code is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedClipboardReportsItsNativeErrorAsync()
    {
        using var token = new ClipboardAccessToken();

        await Assert.That(CaptureError(() => token.ClearContents()).NativeErrorCode).IsEqualTo(ClipboardNotOpenError);
        await Assert.That(CaptureError(() => token.SetDelayedRenderedContent(UnicodeText)).NativeErrorCode).IsEqualTo(ClipboardNotOpenError);
    }

    /// <summary>Reads the number stored under a format.</summary>
    /// <param name="token">The clipboard access token.</param>
    /// <param name="format">The clipboard format name.</param>
    /// <returns>The number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ReadNumber(ClipboardAccessToken token, string format) => BitConverter.ToInt32(token.GetAsBytes(format), 0);

    /// <summary>Captures the native error raised by an operation.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The native error, or <see langword="null" />.</returns>
    private static Win32Exception CaptureError(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Win32Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Sets the error code that the library reads after a native call, where the platform allows it.</summary>
    /// <param name="error">The error code.</param>
    private static void SetLastError(int error)
    {
#if NETFRAMEWORK
        Trace.Assert(error >= 0);
#else
        Marshal.SetLastPInvokeError(error);
#endif
    }

    /// <summary>Provides a stream without a length that can fail when its content is used up.</summary>
    /// <param name="content">The content.</param>
    /// <param name="failAtEnd">A value indicating whether reading past the content fails.</param>
    private sealed class ForwardOnlyStream(byte[] content, bool failAtEnd) : MemoryStream(content)
    {
        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        /// <exception cref="IOException">The content is used up and the stream was created to fail.</exception>
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = base.Read(buffer, offset, count);
            return read == 0 && failAtEnd ? throw new IOException("The source failed.") : read;
        }
    }
}
