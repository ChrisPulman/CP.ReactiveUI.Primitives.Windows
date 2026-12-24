// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.TypeConverters;

/// <summary>This implements a TypeConverter for the NativeSize structur.</summary>
public class NativeSizeTypeConverter : TypeConverter
{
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
        if (value is string sizeStringValue)
        {
            var widthAndHeight = sizeStringValue.Split(',');
            if (
                widthAndHeight.Length == 2
                && int.TryParse(
                    widthAndHeight[0],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var width)
                && int.TryParse(
                    widthAndHeight[1],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var height))
            {
                return new NativeSize(width, height);
            }
        }

        return base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc />
    public override object ConvertTo(
        ITypeDescriptorContext context,
        CultureInfo culture,
        object value,
        Type destinationType) =>
        destinationType != typeof(string) || value is not NativeSize nativeSize
            ? base.ConvertTo(context, culture, value, destinationType)
            : string.Join(
                ",",
                nativeSize.Width.ToString(CultureInfo.InvariantCulture),
                nativeSize.Height.ToString(CultureInfo.InvariantCulture));
}
