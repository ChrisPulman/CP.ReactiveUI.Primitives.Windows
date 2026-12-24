// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
#endif
/// <summary>Extensions for Windows Cloud Clipboard and Clipboard History support.</summary>
public static class ClipboardCloudExtensions
{
    /// <summary>The byte count of a Windows DWORD value.</summary>
    private const long DWordByteCount = sizeof(uint);

    /// <summary>Provides extension members for the target instance.</summary>
    /// <param name="clipboardAccessToken">The extended instance.</param>
    extension(IClipboardAccessToken clipboardAccessToken)
    {
        /// <summary>
        /// Allows the clipboard content in the clipboard history and in the cloud clipboard.
        /// This is a simplified method that sets all cloud clipboard options at once.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetCloudClipboardOptions() => clipboardAccessToken.SetCloudClipboardOptions(canIncludeInHistory: true, canUploadToCloud: true, excludeFromMonitoring: false);

        /// <summary>
        /// Sets cloud clipboard options on the clipboard to control clipboard history and cloud sync behavior.
        /// This is a simplified method that sets all cloud clipboard options at once.
        /// </summary>
        /// <param name="canIncludeInHistory">
        /// When true (default), allows the clipboard content to be included in clipboard history.
        /// When false, prevents the content from appearing in clipboard history.
        /// </param>
        /// <param name="canUploadToCloud">
        /// When true (default), allows the clipboard content to be uploaded to the cloud clipboard.
        /// When false, prevents the content from being synced to cloud.
        /// </param>
        /// <param name="excludeFromMonitoring">
        /// When true, excludes the clipboard content from clipboard monitoring applications, the clipboard history and the cloud clipboard.
        /// When false (default), nothing is written. Only emptying the clipboard removes an exclusion that is already set.
        /// </param>
        public void SetCloudClipboardOptions(bool canIncludeInHistory, bool canUploadToCloud, bool excludeFromMonitoring)
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            SetDWordFormat(clipboardAccessToken, CanIncludeInClipboardHistoryFormat, canIncludeInHistory ? 1U : 0U);
            SetDWordFormat(clipboardAccessToken, CanUploadToCloudClipboardFormat, canUploadToCloud ? 1U : 0U);
            clipboardAccessToken.SetExcludeClipboardContentFromMonitorProcessing(excludeFromMonitoring);
        }

        /// <summary>Sets whether clipboard content can be included in clipboard history.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetCanIncludeInClipboardHistory() => clipboardAccessToken.SetCanIncludeInClipboardHistory(canInclude: true);

        /// <summary>Sets whether clipboard content can be included in clipboard history.</summary>
        /// <param name="canInclude">True to allow inclusion in history, false to prevent it.</param>
        public void SetCanIncludeInClipboardHistory(bool canInclude)
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            SetDWordFormat(clipboardAccessToken, CanIncludeInClipboardHistoryFormat, canInclude ? 1U : 0U);
        }

        /// <summary>Sets whether clipboard content can be uploaded to cloud clipboard.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetCanUploadToCloudClipboard() => clipboardAccessToken.SetCanUploadToCloudClipboard(canUpload: true);

        /// <summary>Sets whether clipboard content can be uploaded to cloud clipboard.</summary>
        /// <param name="canUpload">True to allow cloud upload, false to prevent it.</param>
        public void SetCanUploadToCloudClipboard(bool canUpload)
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            SetDWordFormat(clipboardAccessToken, CanUploadToCloudClipboardFormat, canUpload ? 1U : 0U);
        }

        /// <summary>Excludes clipboard content from clipboard monitor processing, the clipboard history and the cloud clipboard.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetExcludeClipboardContentFromMonitorProcessing() => clipboardAccessToken.SetExcludeClipboardContentFromMonitorProcessing(exclude: true);

        /// <summary>
        /// Excludes clipboard content from clipboard monitor processing, the clipboard history and the cloud clipboard.
        /// Windows excludes the content when the format is present, whatever its value is, so only emptying the clipboard removes an exclusion.
        /// </summary>
        /// <param name="exclude">True to exclude the content, false to write nothing.</param>
        public void SetExcludeClipboardContentFromMonitorProcessing(bool exclude)
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            if (exclude)
            {
                SetDWordFormat(clipboardAccessToken, ExcludeClipboardContentFromMonitorProcessingFormat, 1U);
            }
        }
    }

    /// <summary>Gets the format name controlling whether clipboard content can be included in clipboard history.</summary>
    public static string CanIncludeInClipboardHistoryFormat { get; } = "CanIncludeInClipboardHistory";

    /// <summary>Gets the format name for excluding clipboard content from monitor processing.</summary>
    public static string ExcludeClipboardContentFromMonitorProcessingFormat { get; } = "ExcludeClipboardContentFromMonitorProcessing";

    /// <summary>Gets the format name controlling whether clipboard content can be uploaded to cloud clipboard.</summary>
    public static string CanUploadToCloudClipboardFormat { get; } = "CanUploadToCloudClipboard";

    /// <summary>Helper method to set a DWORD (uint32) value on the clipboard for a specific format.</summary>
    /// <param name="clipboardAccessToken">The clipboard access token.</param>
    /// <param name="format">The clipboard format name.</param>
    /// <param name="value">The DWORD value to set.</param>
    private static void SetDWordFormat(IClipboardAccessToken clipboardAccessToken, string format, uint value)
    {
        clipboardAccessToken.ThrowWhenNoAccess();
        var formatId = ClipboardFormatExtensions.MapFormatToId(format);
        using var writeInfo = clipboardAccessToken.WriteInfo(formatId, DWordByteCount);
        Marshal.WriteInt32(writeInfo.MemoryPtr, checked((int)value));
        writeInfo.Commit();
    }
}
