// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Globalization;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Projects detached WMI rows and values to typed results.</summary>
internal static class WmiProjection
{
    /// <summary>The length of a CIM datetime, such as 20260131235959.123456+060.</summary>
    private const int DateLength = 25;

    /// <summary>The length of the local date and time before the offset.</summary>
    private const int LocalLength = 21;

    /// <summary>The offset text for an unspecified time zone.</summary>
    private const string UnknownOffset = "***";

    /// <summary>The values that replace unspecified digits. A date without a year stays invalid.</summary>
    private const string UnspecifiedDigits = "00000101000000.000000";

    /// <summary>Converts a CIM datetime to local time.</summary>
    /// <param name="value">The CIM datetime. An asterisk marks an unspecified digit.</param>
    /// <returns>The time, or null when the value is missing or is not a date.</returns>
    internal static DateTimeOffset? Date(string? value)
    {
        if (value is not { Length: DateLength }
            || !DateTime.TryParseExact(Specify(value), "yyyyMMddHHmmss.ffffff", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return null;
        }

        var offset = value.Substring(LocalLength + 1);
        if (string.Equals(offset, UnknownOffset, StringComparison.Ordinal))
        {
            return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Local));
        }

        if (value[LocalLength] is not ('+' or '-') || !int.TryParse(offset, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes))
        {
            return null;
        }

        try
        {
            return new DateTimeOffset(local, TimeSpan.FromMinutes(value[LocalLength] == '-' ? -minutes : minutes)).ToLocalTime();
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>Creates the relative path of an instance, quoting its key so that the key cannot change the path.</summary>
    /// <param name="className">The provider class.</param>
    /// <param name="keyName">The key property.</param>
    /// <param name="key">The key value.</param>
    /// <returns>The escaped relative object path.</returns>
    internal static string ObjectPath(string className, string keyName, string key) =>
        $"{className}.{keyName}=\"{key.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";

    /// <summary>Projects every row of a query result.</summary>
    /// <typeparam name="T">The projected value type.</typeparam>
    /// <param name="result">The query result.</param>
    /// <param name="project">The row projection.</param>
    /// <returns>The projected rows, in provider order.</returns>
    internal static IReadOnlyList<T> Project<T>(WmiQueryResult result, Func<WmiRow, T> project)
    {
        var items = new List<T>(result.Rows.Count);
        foreach (var row in result.Rows)
        {
            items.Add(project(row));
        }

        return items.AsReadOnly();
    }

    /// <summary>Replaces unspecified digits with the earliest matching time.</summary>
    /// <param name="value">The CIM datetime.</param>
    /// <returns>The local date and time.</returns>
    private static string Specify(string value)
    {
        var digits = value.ToCharArray(0, LocalLength);
        for (var index = 0; index < digits.Length; index++)
        {
            if (digits[index] == '*')
            {
                digits[index] = UnspecifiedDigits[index];
            }
        }

        return new(digits);
    }
}
