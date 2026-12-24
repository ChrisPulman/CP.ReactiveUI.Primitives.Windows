// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.Eventing.Reader;
using System.Runtime.Serialization;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts event log positions to text and back.</summary>
internal static class EventLogBookmark
{
#if NETFRAMEWORK
    /// <summary>The key under which .NET Framework serializes the text of a position.</summary>
    private const string TextKey = "BookmarkText";

    /// <summary>Creates a position from its text.</summary>
    /// <param name="text">The text, or null.</param>
    /// <returns>The position, or null.</returns>
    internal static EventBookmark? Create(string? text) => text is null ? null : new StoredBookmark(text);

    /// <summary>Gets the text of a position.</summary>
    /// <param name="bookmark">The position.</param>
    /// <returns>The text.</returns>
    internal static string GetText(EventBookmark bookmark)
    {
        SerializationInfo info = new(typeof(EventBookmark), new FormatterConverter());
        ((ISerializable)bookmark).GetObjectData(info, default);
        return info.GetString(TextKey);
    }

    /// <summary>A position that was stored as text. .NET Framework has no public constructor for this.</summary>
    [Serializable]
    private sealed class StoredBookmark : EventBookmark
    {
        /// <summary>Initializes a new instance of the <see cref="StoredBookmark"/> class.</summary>
        /// <param name="text">The text of the position.</param>
        internal StoredBookmark(string text)
            : base(CreateInfo(text), default)
        {
        }

        /// <summary>Creates the serialized form that the base class reads.</summary>
        /// <param name="text">The text of the position.</param>
        /// <returns>The serialized form.</returns>
        private static SerializationInfo CreateInfo(string text)
        {
            SerializationInfo info = new(typeof(EventBookmark), new FormatterConverter());
            info.AddValue(TextKey, text);
            return info;
        }
    }
#else
    /// <summary>Creates a position from its text.</summary>
    /// <param name="text">The text, or null.</param>
    /// <returns>The position, or null.</returns>
    internal static EventBookmark? Create(string? text) => text is null ? null : new(text);

    /// <summary>Gets the text of a position.</summary>
    /// <param name="bookmark">The position.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string GetText(EventBookmark bookmark) => bookmark.BookmarkXml;
#endif
}
