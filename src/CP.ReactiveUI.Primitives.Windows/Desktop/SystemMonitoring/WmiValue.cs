// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Globalization;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Converts automation variants to the managed types documented for CIM properties.</summary>
internal static class WmiValue
{
    /// <summary>The CIM type for a signed 16 bit integer.</summary>
    internal const int SInt16 = 2;

    /// <summary>The CIM type for a signed 32 bit integer.</summary>
    internal const int SInt32 = 3;

    /// <summary>The CIM type for a 32 bit real.</summary>
    internal const int Real32 = 4;

    /// <summary>The CIM type for a 64 bit real.</summary>
    internal const int Real64 = 5;

    /// <summary>The CIM type for text.</summary>
    internal const int Text = 8;

    /// <summary>The CIM type for a Boolean.</summary>
    internal const int Boolean = 11;

    /// <summary>The CIM type for an embedded object.</summary>
    internal const int Embedded = 13;

    /// <summary>The CIM type for a signed 8 bit integer, carried as a 16 bit integer.</summary>
    internal const int SInt8 = 16;

    /// <summary>The CIM type for an unsigned 8 bit integer.</summary>
    internal const int UInt8 = 17;

    /// <summary>The CIM type for an unsigned 16 bit integer, carried as a 32 bit integer.</summary>
    internal const int UInt16 = 18;

    /// <summary>The CIM type for an unsigned 32 bit integer, carried as a signed integer.</summary>
    internal const int UInt32 = 19;

    /// <summary>The CIM type for a signed 64 bit integer, carried as decimal text.</summary>
    internal const int SInt64 = 20;

    /// <summary>The CIM type for an unsigned 64 bit integer, carried as decimal text.</summary>
    internal const int UInt64 = 21;

    /// <summary>The CIM type for a UTF-16 code unit, carried as a 16 bit integer.</summary>
    internal const int Char16 = 103;

    /// <summary>The CIM flag that marks an array of its element type.</summary>
    internal const int ArrayFlag = 0x2000;

    /// <summary>Creates a variant for a method input parameter. Clear it after use.</summary>
    /// <param name="value">The text, 8 bit, or 32 bit value.</param>
    /// <returns>The owned variant.</returns>
    /// <exception cref="ArgumentException">The value has a type that no supported provider method takes.</exception>
    internal static unsafe VARIANT Create(object value)
    {
        VARIANT result = default;
        switch (value)
        {
            case string text:
            {
                fixed (char* characters = text)
                {
                    result.vt = VARENUM.VT_BSTR;
                    result.bstrVal = PInvoke.SysAllocStringLen(characters, checked((uint)text.Length));
                }

                break;
            }

            case byte number:
            {
                result.vt = VARENUM.VT_UI1;
                result.bVal = number;
                break;
            }

            case uint number:
            {
                result.vt = VARENUM.VT_I4;
                result.lVal = unchecked((int)number);
                break;
            }

            default:
            {
                throw new ArgumentException("The value is not a supported WMI input type.", nameof(value));
            }
        }

        return result;
    }

    /// <summary>Copies a property value.</summary>
    /// <param name="value">The variant, which stays owned by the caller.</param>
    /// <param name="type">The CIM type, including its array flag.</param>
    /// <returns>The managed value, or null when the property has none.</returns>
    /// <exception cref="WindowsManagementException">The variant does not match a CIM type.</exception>
    internal static unsafe object? Read(VARIANT* value, int type)
    {
        const VARENUM elementMask = VARENUM.VT_TYPEMASK;
        return value->vt switch
        {
            VARENUM.VT_NULL or VARENUM.VT_EMPTY => null,
            _ when (value->vt & VARENUM.VT_ARRAY) != 0 => ReadArray(value->parray, value->vt & elementMask, type & ~ArrayFlag),
            _ => ReadScalar(value, type),
        };
    }

    /// <summary>Copies one value.</summary>
    /// <param name="value">The variant.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    /// <exception cref="WindowsManagementException">The variant does not match a CIM type.</exception>
    private static unsafe object? ReadScalar(VARIANT* value, int type) => value->vt switch
    {
        VARENUM.VT_BSTR => ReadText(value->bstrVal.ToString(), type),
        VARENUM.VT_BOOL => value->boolVal.Value != 0,
        VARENUM.VT_UI1 => value->bVal,
        VARENUM.VT_I2 => ReadInt16(value->iVal, type),
        VARENUM.VT_I4 => ReadInt32(value->lVal, type),
        VARENUM.VT_R4 => value->fltVal,
        VARENUM.VT_R8 => value->dblVal,
        VARENUM.VT_UNKNOWN or VARENUM.VT_DISPATCH => ReadEmbedded(value->punkVal),
        _ => throw Mismatch(),
    };

    /// <summary>Restores the CIM type of a value carried as a 16 bit integer.</summary>
    /// <param name="value">The carried value.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    private static object ReadInt16(short value, int type) => type switch
    {
        SInt8 => unchecked((sbyte)value),
        Char16 => unchecked((char)value),
        _ => value,
    };

    /// <summary>Restores the CIM type of a value carried as a 32 bit integer.</summary>
    /// <param name="value">The carried value.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    private static object ReadInt32(int value, int type) => type switch
    {
        UInt16 => unchecked((ushort)value),
        UInt32 => unchecked((uint)value),
        _ => value,
    };

    /// <summary>Restores the CIM type of a value carried as text.</summary>
    /// <param name="value">The carried text, or null for an empty array element.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    /// <exception cref="WindowsManagementException">A 64 bit integer is not decimal text.</exception>
    private static object? ReadText(string? value, int type) => type switch
    {
        UInt64 => ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : throw Mismatch(),
        SInt64 => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : throw Mismatch(),
        _ => value,
    };

    /// <summary>Copies an embedded CIM object.</summary>
    /// <param name="value">The borrowed object reference, or null.</param>
    /// <returns>The nested row, or null.</returns>
    private static unsafe WmiRow? ReadEmbedded(IUnknown* value)
    {
        if (value is null)
        {
            return null;
        }

        _ = WmiError.Check(value->QueryInterface<IWbemClassObject>(out var item));
        return WmiObject.DetachAndRelease(item);
    }

    /// <summary>Copies an array to its managed CIM element type.</summary>
    /// <param name="array">The one dimensional native array.</param>
    /// <param name="variantType">The variant type of the elements.</param>
    /// <param name="type">The CIM type of the elements.</param>
    /// <returns>The managed array. Embedded objects become an object array of nested rows.</returns>
    /// <exception cref="WindowsManagementException">The elements do not have a CIM type.</exception>
    private static unsafe Array ReadArray(SAFEARRAY* array, VARENUM variantType, int type) => type switch
    {
        SInt8 => Copy<sbyte>(array, variantType, type),
        UInt8 => Copy<byte>(array, variantType, type),
        SInt16 => Copy<short>(array, variantType, type),
        UInt16 => Copy<ushort>(array, variantType, type),
        SInt32 => Copy<int>(array, variantType, type),
        UInt32 => Copy<uint>(array, variantType, type),
        SInt64 => Copy<long>(array, variantType, type),
        UInt64 => Copy<ulong>(array, variantType, type),
        Real32 => Copy<float>(array, variantType, type),
        Real64 => Copy<double>(array, variantType, type),
        Boolean => Copy<bool>(array, variantType, type),
        Char16 => Copy<char>(array, variantType, type),
        Embedded => Copy<object?>(array, variantType, type),
        _ => Copy<string?>(array, variantType, type),
    };

    /// <summary>Copies array elements.</summary>
    /// <typeparam name="T">The managed element type.</typeparam>
    /// <param name="array">The native array.</param>
    /// <param name="variantType">The variant type of the elements.</param>
    /// <param name="type">The CIM type of the elements.</param>
    /// <returns>The managed array.</returns>
    /// <exception cref="WindowsManagementException">An element does not have the expected CIM type.</exception>
    private static unsafe T[] Copy<T>(SAFEARRAY* array, VARENUM variantType, int type)
    {
        var lower = 0;
        var upper = 0;
        _ = WmiError.Check(PInvoke.SafeArrayGetLBound(array, 1, &lower));
        _ = WmiError.Check(PInvoke.SafeArrayGetUBound(array, 1, &upper));
        var result = new T[checked(upper - lower + 1)];

        // SafeArrayGetElement would return a null string as an empty one, so the elements are read in place.
        void* elements;
        _ = WmiError.Check(PInvoke.SafeArrayAccessData(array, &elements));
        try
        {
            for (var index = 0; index < result.Length; index++)
            {
                result[index] = ReadElement((byte*)elements + (index * (nint)array->cbElements), array->cbElements, variantType, type) switch
                {
                    T element => element,
                    null when default(T) is null => default!,
                    _ => throw Mismatch(),
                };
            }
        }
        finally
        {
            _ = PInvoke.SafeArrayUnaccessData(array);
        }

        return result;
    }

    /// <summary>Copies one array element.</summary>
    /// <param name="data">The native element, which the array keeps.</param>
    /// <param name="size">The native element size, in bytes.</param>
    /// <param name="variantType">The variant type of the element.</param>
    /// <param name="type">The CIM type of the element.</param>
    /// <returns>The managed element.</returns>
    /// <exception cref="WindowsManagementException">The element does not have a CIM type.</exception>
    private static unsafe object? ReadElement(byte* data, uint size, VARENUM variantType, int type)
    {
        if (size > sizeof(long))
        {
            throw Mismatch();
        }

        // The variant borrows the string or object of the element, so it is not cleared.
        VARIANT element = default;
        element.vt = variantType;
        Unsafe.CopyBlockUnaligned(&element.Anonymous.Anonymous.Anonymous, data, size);
        return ReadScalar(&element, type);
    }

    /// <summary>Creates the failure for a value that contradicts its CIM type.</summary>
    /// <returns>The exception.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Exception Mismatch() => WmiError.ToException(WBEMSTATUS.WBEM_E_TYPE_MISMATCH);
}
