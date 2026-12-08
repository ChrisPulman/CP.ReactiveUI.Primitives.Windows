// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
#endif
/// <summary>These are extensions to work with the clipboard.</summary>
public static class ClipboardFormatExtensions
{
    /// <summary>Provides operations for IClipboardAccessToken values.</summary>
    /// <param name="clipboardAccessToken">The value used by these operations.</param>
    extension(IClipboardAccessToken clipboardAccessToken)
    {
        /// <summary>Enumerates all formats on the clipboard, assuming the clipboard was already locked.</summary>
        /// <returns>The available clipboard format names.</returns>
        public IEnumerable<string> AvailableFormats()
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            foreach (var item in clipboardAccessToken.AvailableFormatIds())
            {
                var format = MapIdToFormat(item);
                if (!string.IsNullOrEmpty(format))
                {
                    yield return format;
                }
            }
        }

        /// <summary>Enumerates all format identifiers on the clipboard, assuming the clipboard was already locked.</summary>
        /// <returns>The available clipboard format identifiers.</returns>
        /// <exception cref="Win32Exception">The clipboard formats cannot be enumerated.</exception>
        public IEnumerable<uint> AvailableFormatIds()
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            var clipboardFormatId = 0U;
            while (true)
            {
                clipboardFormatId = _operations.EnumFormats(clipboardFormatId);
                if (clipboardFormatId == 0)
                {
                    break;
                }

                yield return clipboardFormatId;
            }

            if (_operations.GetLastError() == 0)
            {
                yield break;
            }

            throw new Win32Exception();
        }
    }

    /// <summary>Provides operations for StandardClipboardFormats values.</summary>
    /// <param name="format">The value used by these operations.</param>
    extension(StandardClipboardFormats format)
    {
        /// <summary>Gets the format string for the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.StandardClipboardFormats" /> value.</summary>
        /// <returns>The clipboard format string.</returns>
        public string AsString()
        {
            var member = typeof(StandardClipboardFormats).GetMember(format.ToString());
            return member.Length != 0 ? member[0].GetCustomAttribute<DisplayAttribute>()?.Name : null;
        }
    }

    /// <summary>Provides operations for string values.</summary>
    /// <param name="format">The value used by these operations.</param>
    extension(string format)
    {

        /// <summary>Maps a clipboard format name to an identifier.</summary>
        /// <returns>The clipboard format identifier.</returns>
        public uint MapFormatToId() =>
            Format2Id.TryGetValue(format, out var formatId) ? formatId : RegisterFormat(format);

        /// <summary>Registers the clipboard format so it can be used.</summary>
        /// <returns>The registered clipboard format identifier.</returns>
        public uint RegisterFormat()
        {
            lock (Lock)
            {
                if (Format2Id.TryGetValue(format, out var clipboardFormatId))
                {
                    return clipboardFormatId;
                }

                clipboardFormatId = _operations.RegisterFormat(format);
                Id2Format[clipboardFormatId] = format;
                Format2Id[format] = clipboardFormatId;
                return clipboardFormatId;
            }
        }

        /// <summary>Registers a deterministic format mapping for tests that replace native clipboard storage.</summary>
        /// <param name="formatId">The deterministic format identifier.</param>
        internal void RegisterCachedFormatForTesting(uint formatId)
        {
            lock (Lock)
            {
                Format2Id[format] = formatId;
                Id2Format[formatId] = format;
            }
        }
    }

    /// <summary>Provides operations for uint values.</summary>
    /// <param name="formatId">The value used by these operations.</param>
    extension(uint formatId)
    {

        /// <summary>Maps a clipboard format identifier to a format name.</summary>
        /// <returns>The clipboard format name.</returns>
        public string MapIdToFormat()
        {
            if (Id2Format.TryGetValue(formatId, out var format))
            {
                return format;
            }

            format = _operations.GetFormatName(formatId);
            if (string.IsNullOrEmpty(format))
            {
                return null;
            }

            Id2Format[formatId] = format;
            Format2Id[format] = formatId;
            return format;
        }

        /// <summary>Gets a native clipboard format name for deterministic coverage tests.</summary>
        /// <returns>The native clipboard format name, or <see langword="null" />.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal string GetNativeFormatNameForTesting() => GetNativeFormatName(formatId);
    }

    /// <summary>The clipboard format name buffer capacity.</summary>
    private const int FormatNameCapacity = 256;

    /// <summary>Used for internal cache locking.</summary>
    private static readonly object Lock;

    /// <summary>Cache for all known clipboard format names keyed by format identifier.</summary>
    private static readonly Dictionary<uint, string> Id2Format;

    /// <summary>Cache for all known clipboard format identifiers keyed by format name.</summary>
    private static readonly Dictionary<string, uint> Format2Id;

    /// <summary>Native clipboard format operations used by this type.</summary>
    private static ClipboardFormatOperations _operations;

    /// <summary>Native clipboard format-name operation used by this type.</summary>
    private static NativeFormatNameOperation _nativeFormatNameOperation = GetClipboardFormatNameNative;

    /// <summary>Native clipboard format-name operation used after pinning a managed destination buffer.</summary>
    private static unsafe NativeClipboardFormatNamePointerOperation _nativeClipboardFormatNameOperation = NativeMethods.GetClipboardFormatName;

    /// <summary>Initializes static data of the class.</summary>
    static ClipboardFormatExtensions()
    {
        Lock = new();
        Id2Format = [];
        Format2Id = [];
        _operations = new(NativeMethods.EnumClipboardFormats, NativeMethods.RegisterClipboardFormat, GetNativeFormatName, Marshal.GetLastWin32Error);
        var array = EnumValues.Get<StandardClipboardFormats>();
        foreach (var enumValue in array)
        {
            var formatName = enumValue.AsString();
            if (string.IsNullOrEmpty(formatName))
            {
                continue;
            }

            var id = (uint)enumValue;
            Format2Id[formatName] = id;
            Id2Format[id] = formatName;
        }
    }

    /// <summary>Overrides native clipboard format operations for deterministic tests.</summary>
    /// <param name="enumFormats">The replacement format enumeration operation.</param>
    /// <param name="registerFormat">The replacement format registration operation.</param>
    /// <param name="getFormatName">The replacement format-name query operation.</param>
    /// <param name="getLastError">The replacement last-error query operation.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(Func<uint, uint> enumFormats, Func<string, uint> registerFormat, Func<uint, string> getFormatName, Func<int> getLastError)
    {
        Throw.IfNull(enumFormats);
        Throw.IfNull(registerFormat);
        Throw.IfNull(getFormatName);
        Throw.IfNull(getLastError);
        var operations = _operations;
        _operations = new(enumFormats, registerFormat, getFormatName, getLastError);
        return Scope.Create(operations, static previous => _operations = previous);
    }

    /// <summary>Overrides native clipboard format-name lookup for deterministic tests.</summary>
    /// <param name="getFormatName">The replacement native format-name operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    internal static IDisposable OverrideNativeFormatNameForTesting(NativeFormatNameOperation getFormatName)
    {
        Throw.IfNull(getFormatName);
        var previous = _nativeFormatNameOperation;
        _nativeFormatNameOperation = getFormatName;
        return Scope.Create(previous, static previousOperation => _nativeFormatNameOperation = previousOperation);
    }

    /// <summary>Overrides the pinned-buffer native format-name operation for deterministic tests.</summary>
    /// <param name="getFormatName">The replacement pinned-buffer format-name operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    internal static IDisposable OverrideNativeClipboardFormatNameForTesting(NativeClipboardFormatNamePointerOperation getFormatName)
    {
        Throw.IfNull(getFormatName);
        var previous = _nativeClipboardFormatNameOperation;
        _nativeClipboardFormatNameOperation = getFormatName;
        return Scope.Create(previous, static previousOperation => _nativeClipboardFormatNameOperation = previousOperation);
    }

    /// <summary>Gets a clipboard format name through the native API.</summary>
    /// <param name="formatId">The clipboard format identifier.</param>
    /// <returns>The format name, or <see langword="null" /> when the format has no registered name.</returns>
    private static string GetNativeFormatName(uint formatId)
    {
        Span<char> clipboardFormatName = stackalloc char[FormatNameCapacity];
        var characterCount = _nativeFormatNameOperation(formatId, clipboardFormatName);
        return characterCount > 0
            ? SpanText.Create(
                clipboardFormatName.Slice(0, characterCount))
            : null;
    }

    /// <summary>Gets a clipboard format name through the native API.</summary>
    /// <param name="formatId">The clipboard format identifier.</param>
    /// <param name="clipboardFormatName">The destination buffer.</param>
    /// <returns>The copied character count, or zero when no registered name is available.</returns>
    private static unsafe int GetClipboardFormatNameNative(uint formatId, Span<char> clipboardFormatName)
    {
        fixed (char* formatName = clipboardFormatName)
        {
            return _nativeClipboardFormatNameOperation(formatId, formatName, FormatNameCapacity);
        }
    }

    /// <summary>Composes clipboard format operations without invoking them during construction.</summary>
    /// <param name="enumFormats">The format enumeration operation.</param>
    /// <param name="registerFormat">The format registration operation.</param>
    /// <param name="getFormatName">The format-name query operation.</param>
    /// <param name="getLastError">The last-error query operation.</param>
    private sealed class ClipboardFormatOperations(
        Func<uint, uint> enumFormats,
        Func<string, uint> registerFormat,
        Func<uint, string> getFormatName,
        Func<int> getLastError)
    {
        /// <summary>Enumerates clipboard format identifiers.</summary>
        /// <param name="formatId">The previous format identifier.</param>
        /// <returns>The next format identifier, or zero.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint EnumFormats(uint formatId) => enumFormats(formatId);

        /// <summary>Gets a registered format name.</summary>
        /// <param name="formatId">The clipboard format identifier.</param>
        /// <returns>The format name.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string GetFormatName(uint formatId) => getFormatName(formatId);

        /// <summary>Gets the last native error code.</summary>
        /// <returns>The last error code.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetLastError() => getLastError();

        /// <summary>Registers a clipboard format name.</summary>
        /// <param name="format">The format name.</param>
        /// <returns>The registered format identifier.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint RegisterFormat(string format) => registerFormat(format);
    }
}
