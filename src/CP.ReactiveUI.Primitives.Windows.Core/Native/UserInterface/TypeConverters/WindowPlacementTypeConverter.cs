// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.TypeConverters;

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.TypeConverters;

/// <summary>Converts a WindowPlacement to and from the text "command|minimum|maximum|normal", followed by "|flags" when flags are set.</summary>
[System.Diagnostics.DebuggerDisplay("WindowPlacementTypeConverter: {_nativePointTypeConverter}")]
public class WindowPlacementTypeConverter : TypeConverter
{
    /// <summary>The number of segments every placement text has.</summary>
    private const int RequiredSegmentCount = 4;

    /// <summary>The number of segments of a placement text which has flags.</summary>
    private const int SegmentCountWithFlags = 5;

    /// <summary>Stores the native point type converter value.</summary>
    private readonly NativePointTypeConverter _nativePointTypeConverter = new();

    /// <summary>Stores the native rect type converter value.</summary>
    private readonly NativeRectTypeConverter _nativeRectTypeConverter = new();

    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object ConvertFrom(
        ITypeDescriptorContext context,
        CultureInfo culture,
        object value)
    {
        if (value is string windowPlacementString)
        {
            var cmdMinMaxNormal = windowPlacementString.Split('|');
            if (
                cmdMinMaxNormal.Length is RequiredSegmentCount or SegmentCountWithFlags
                && Enum.TryParse<ShowWindowCommands>(
                    cmdMinMaxNormal[0],
                    ignoreCase: true,
                    out var showCommand)
                && TryParseFlags(cmdMinMaxNormal, out var flags))
            {
                var windowPlacement = WindowPlacement.Create();
                windowPlacement.Flags = flags;
                windowPlacement.ShowCmd = showCommand;
                windowPlacement.MinPosition =
                    (NativePoint)_nativePointTypeConverter.ConvertFromInvariantString(cmdMinMaxNormal[1]);
                windowPlacement.MaxPosition =
                    (NativePoint)_nativePointTypeConverter.ConvertFromInvariantString(cmdMinMaxNormal[2]);
                windowPlacement.NormalPosition =
                    (NativeRect)_nativeRectTypeConverter.ConvertFromInvariantString(cmdMinMaxNormal[3]);
                return windowPlacement;
            }
        }

        return base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc />
    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo culture,
        object value,
        Type destinationType)
    {
        if (destinationType == typeof(string) && value is WindowPlacement windowPlacement)
        {
            var minimum = _nativePointTypeConverter.ConvertToInvariantString(
                windowPlacement.MinPosition);
            var maximum = _nativePointTypeConverter.ConvertToInvariantString(
                windowPlacement.MaxPosition);
            var normal = _nativeRectTypeConverter.ConvertToInvariantString(
                windowPlacement.NormalPosition);
            var text = $"{windowPlacement.ShowCmd}|{minimum}|{maximum}|{normal}";
            return windowPlacement.Flags == WindowPlacementFlags.None ? text : $"{text}|{windowPlacement.Flags}";
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Reads the optional flags segment of a placement text.</summary>
    /// <param name="segments">The segments of the placement text.</param>
    /// <param name="flags">The flags, or None when the text has no flags segment.</param>
    /// <returns>true when the flags are missing or valid.</returns>
    private static bool TryParseFlags(string[] segments, out WindowPlacementFlags flags)
    {
        if (segments.Length == RequiredSegmentCount)
        {
            flags = WindowPlacementFlags.None;
            return true;
        }

        return Enum.TryParse(segments[RequiredSegmentCount], ignoreCase: true, out flags);
    }
}
