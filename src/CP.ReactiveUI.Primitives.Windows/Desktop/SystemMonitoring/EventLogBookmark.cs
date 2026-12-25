// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.Eventing.Reader;
using System.Runtime.Serialization;
using System.Xml.Linq;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts event log positions to text and back.</summary>
internal static class EventLogBookmark
{
    /// <summary>The attribute that names the log.</summary>
    private const string LogAttribute = "Channel";

    /// <summary>The attribute with the record number.</summary>
    private const string RecordAttribute = "RecordId";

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
        return Normalize(info.GetString(TextKey));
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
    internal static string GetText(EventBookmark bookmark) => Normalize(bookmark.BookmarkXml);
#endif

    /// <summary>Determines whether an event is at a position or before it.</summary>
    /// <param name="text">The text of the position. It has one element for each log.</param>
    /// <param name="item">The event.</param>
    /// <returns>Whether a reader that continues after the position has nothing to do with the event.</returns>
    internal static bool Covers(string text, EventLogItem item)
    {
        foreach (var position in XElement.Parse(text).Elements())
        {
            if (string.Equals((string?)position.Attribute(LogAttribute), item.LogName, StringComparison.OrdinalIgnoreCase))
            {
                return (long?)position.Attribute(RecordAttribute) >= item.RecordId;
            }
        }

        return false;
    }

    /// <summary>Removes the attributes of the list, which the documented format does not have.</summary>
    /// <param name="text">The text that Windows created.</param>
    /// <returns>A text that is the same for every direction in which the event was read.</returns>
    private static string Normalize(string text)
    {
        var list = XElement.Parse(text);
        list.RemoveAttributes();
        return list.ToString(SaveOptions.DisableFormatting);
    }

#if NETFRAMEWORK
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
#endif
}
