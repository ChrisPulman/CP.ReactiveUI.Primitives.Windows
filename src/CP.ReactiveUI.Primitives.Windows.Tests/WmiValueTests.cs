// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;
using Windows.Win32.System.Wmi;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies automation variants become the managed types that CIM documents.</summary>
public sealed class WmiValueTests
{
    /// <summary>A 16 bit value whose sign bit is set.</summary>
    private const short NegativeInt16 = -2;

    /// <summary>A CIM type that is carried as text.</summary>
    private const int DateType = 101;

    /// <summary>The fixture date.</summary>
    private const string DateText = "20260131";

    /// <summary>The fixture real.</summary>
    private const float Real = 1.5F;

    /// <summary>The name of an embedded fixture object.</summary>
    private const string NestedName = "nested";

    /// <summary>The number of embedded fixture objects.</summary>
    private const int EmbeddedCount = 2;

    /// <summary>Verifies missing values are null for every type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_NoValue_IsNullAsync()
    {
        await Assert.That(Read(default, WmiValue.Text)).IsNull();
        await Assert.That(Read(new() { vt = VARENUM.VT_NULL }, WmiValue.UInt32 | WmiValue.ArrayFlag)).IsNull();
        await Assert.That(Read(new() { vt = VARENUM.VT_UNKNOWN }, WmiValue.Embedded)).IsNull();
    }

    /// <summary>Verifies scalar values recover the CIM type that automation cannot carry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_Scalars_RestoresCimTypeAsync()
    {
        await Assert.That(ReadInt16(WmiValue.SInt16)).IsEqualTo(NegativeInt16);
        await Assert.That(ReadInt16(WmiValue.SInt8)).IsEqualTo((sbyte)NegativeInt16);
        await Assert.That(ReadInt16(WmiValue.Char16)).IsEqualTo(unchecked((char)NegativeInt16));
        await Assert.That(ReadInt32(WmiValue.SInt32)).IsEqualTo(-1);
        await Assert.That(ReadInt32(WmiValue.UInt32)).IsEqualTo(uint.MaxValue);
        await Assert.That(ReadInt32(WmiValue.UInt16)).IsEqualTo(ushort.MaxValue);
        await Assert.That(ReadCreated(byte.MaxValue, WmiValue.UInt8)).IsEqualTo(byte.MaxValue);
        await Assert.That(ReadCreated("-9223372036854775808", WmiValue.SInt64)).IsEqualTo(long.MinValue);
        await Assert.That(ReadCreated("18446744073709551615", WmiValue.UInt64)).IsEqualTo(ulong.MaxValue);
        await Assert.That(ReadCreated("a\0b", WmiValue.Text)).IsEqualTo("a\0b");
        await Assert.That(ReadCreated(DateText, DateType)).IsEqualTo(DateText);
    }

    /// <summary>Verifies Boolean and real values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_BooleansAndReals_ReturnsValueAsync()
    {
        await Assert.That(Read(new() { vt = VARENUM.VT_BOOL, boolVal = VARIANT_BOOL.VARIANT_TRUE }, WmiValue.Boolean) is true).IsTrue();
        await Assert.That(Read(new() { vt = VARENUM.VT_BOOL }, WmiValue.Boolean) is false).IsTrue();
        await Assert.That(Read(new() { vt = VARENUM.VT_R4, fltVal = Real }, WmiValue.Real32)).IsEqualTo(Real);
        await Assert.That(Read(new() { vt = VARENUM.VT_R8, dblVal = Real }, WmiValue.Real64)).IsEqualTo((double)Real);
    }

    /// <summary>Verifies arrays have the element type that CIM declares.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_Arrays_RestoresElementTypeAsync()
    {
        await AssertArrayAsync(WmiValue.SInt8, VARENUM.VT_I2, static value => (short)value, (sbyte)1, (sbyte)NegativeInt16);
        await AssertArrayAsync(WmiValue.UInt8, VARENUM.VT_UI1, static value => value, (byte)1, byte.MaxValue);
        await AssertArrayAsync(WmiValue.SInt16, VARENUM.VT_I2, static value => value, (short)1, NegativeInt16);
        await AssertArrayAsync(WmiValue.UInt16, VARENUM.VT_I4, static value => (int)value, (ushort)1, ushort.MaxValue);
        await AssertArrayAsync(WmiValue.SInt32, VARENUM.VT_I4, static value => value, 1, -1);
        await AssertArrayAsync(WmiValue.UInt32, VARENUM.VT_I4, static value => unchecked((int)value), 1U, uint.MaxValue);
        await AssertArrayAsync(WmiValue.SInt64, VARENUM.VT_BSTR, static value => Allocate(value), 1L, long.MinValue);
        await AssertArrayAsync(WmiValue.UInt64, VARENUM.VT_BSTR, static value => Allocate(value), 1UL, ulong.MaxValue);
        await AssertArrayAsync(WmiValue.Real32, VARENUM.VT_R4, static value => value, Real);
        await AssertArrayAsync(WmiValue.Real64, VARENUM.VT_R8, static value => value, (double)Real);
        await AssertArrayAsync(WmiValue.Boolean, VARENUM.VT_BOOL, static value => new VARIANT_BOOL(value), true, false);
        await AssertArrayAsync(WmiValue.Char16, VARENUM.VT_I2, static value => (short)value, 'a', 'b');
        await AssertArrayAsync(WmiValue.Text, VARENUM.VT_BSTR, Allocate, "a", null, "b");
        await AssertArrayAsync(DateType, VARENUM.VT_BSTR, Allocate, DateText, "20260201");
        await AssertArrayAsync<uint, int>(WmiValue.UInt32, VARENUM.VT_I4, static value => unchecked((int)value));
    }

    /// <summary>Verifies embedded objects become nested rows and lose the references that reading added.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_EmbeddedObjects_ReturnsNestedRowsAsync()
    {
        using var native = new WbemObjectStub(("Name", NestedName, WmiValue.Text));
        var scalar = ReadUnknown(native.Pointer);
        var array = ReadArray(WmiValue.Embedded, VARENUM.VT_UNKNOWN, native.Pointer, IntPtr.Zero);

        await Assert.That(((WmiRow)scalar!).Properties["Name"]).IsEqualTo(NestedName);
        await Assert.That(array).IsTypeOf<object?[]>();
        var rows = (object?[])array!;
        await Assert.That(rows.Length).IsEqualTo(EmbeddedCount);
        await Assert.That(((WmiRow)rows[0]!).Properties["Name"]).IsEqualTo(NestedName);
        await Assert.That(rows[1]).IsNull();
        await Assert.That(native.References).IsEqualTo(1);
    }

    /// <summary>Verifies values that contradict their CIM type are provider failures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Read_Mismatch_ThrowsAsync()
    {
        await AssertMismatchAsync(static () => ReadCreated("text", WmiValue.SInt64));
        await AssertMismatchAsync(static () => ReadCreated("-1", WmiValue.UInt64));
        await AssertMismatchAsync(static () => Read(new() { vt = VARENUM.VT_DATE }, DateType));
        await AssertMismatchAsync(static () => Read(new() { vt = VARENUM.VT_UI4 }, WmiValue.UInt32));
        await AssertMismatchAsync(static () => ReadArray(WmiValue.UInt8, VARENUM.VT_BOOL, VARIANT_BOOL.VARIANT_TRUE));
        await AssertMismatchAsync(static () => ReadArray(WmiValue.SInt32, VARENUM.VT_BSTR, IntPtr.Zero));
        await AssertMismatchAsync(static () => ReadArray(WmiValue.SInt32, VARENUM.VT_VARIANT, default(VARIANT)));
    }

    /// <summary>Verifies an input type that no supported provider method takes is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Create_UnsupportedType_ThrowsAsync() =>
        await Assert.That(static () => WmiValue.Create(Real)).Throws<ArgumentException>();

    /// <summary>Verifies an array and its element type.</summary>
    /// <typeparam name="T">The expected element type.</typeparam>
    /// <typeparam name="TNative">The element type that automation carries.</typeparam>
    /// <param name="type">The CIM element type.</param>
    /// <param name="nativeType">The carried variant type.</param>
    /// <param name="carry">Creates the native element for an expected element.</param>
    /// <param name="expected">The expected elements.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertArrayAsync<T, TNative>(int type, VARENUM nativeType, Func<T, TNative> carry, params T[] expected)
        where TNative : unmanaged
    {
        var actual = ReadArray(type, nativeType, Array.ConvertAll(expected, value => carry(value)));
        await Assert.That(actual).IsTypeOf<T[]>();
        await Assert.That(((T[])actual!).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies a value is rejected with the documented status.</summary>
    /// <param name="read">Reads the value.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertMismatchAsync(Func<object?> read)
    {
        var exception = await Assert.That(read).Throws<WindowsManagementException>();
        await Assert.That(exception!.HResult).IsEqualTo((int)WBEMSTATUS.WBEM_E_TYPE_MISMATCH);
    }

    /// <summary>Reads a variant and clears it.</summary>
    /// <param name="value">The owned variant.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    private static unsafe object? Read(VARIANT value, int type)
    {
        try
        {
            return WmiValue.Read(&value, type);
        }
        finally
        {
            _ = PInvoke.VariantClear(&value);
        }
    }

    /// <summary>Reads the 16 bit fixture.</summary>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ReadInt16(int type) => Read(new() { vt = VARENUM.VT_I2, iVal = NegativeInt16 }, type);

    /// <summary>Reads a 32 bit value with all bits set.</summary>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ReadInt32(int type) => ReadCreated(uint.MaxValue, type);

    /// <summary>Reads a variant created for a method input.</summary>
    /// <param name="value">The input value.</param>
    /// <param name="type">The CIM type.</param>
    /// <returns>The managed value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? ReadCreated(object value, int type) => Read(WmiValue.Create(value), type);

    /// <summary>Allocates native text.</summary>
    /// <param name="value">The value, or null for none.</param>
    /// <returns>The native text, which <see cref="ReadArray"/> frees.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr Allocate(IConvertible? value) => Marshal.StringToBSTR(value?.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reads an embedded object that the caller keeps.</summary>
    /// <param name="item">The object.</param>
    /// <returns>The managed value.</returns>
    private static unsafe object? ReadUnknown(IntPtr item)
    {
        VARIANT value = default;
        value.vt = VARENUM.VT_UNKNOWN;
        value.punkVal = (IUnknown*)item;
        return WmiValue.Read(&value, WmiValue.Embedded);
    }

    /// <summary>Reads a native array, and frees its text.</summary>
    /// <typeparam name="T">The native element type.</typeparam>
    /// <param name="type">The CIM element type.</param>
    /// <param name="nativeType">The variant type of the elements.</param>
    /// <param name="elements">The native elements.</param>
    /// <returns>The managed value.</returns>
    private static unsafe object? ReadArray<T>(int type, VARENUM nativeType, params T[] elements)
        where T : unmanaged
    {
        fixed (T* data = elements)
        {
            SAFEARRAY array = default;
            array.cDims = 1;
            array.fFeatures = ADVANCED_FEATURE_FLAGS.FADF_STATIC | ADVANCED_FEATURE_FLAGS.FADF_FIXEDSIZE | nativeType switch
            {
                VARENUM.VT_BSTR => ADVANCED_FEATURE_FLAGS.FADF_BSTR,
                VARENUM.VT_UNKNOWN => ADVANCED_FEATURE_FLAGS.FADF_UNKNOWN,
                _ => default,
            };
            array.cbElements = checked((uint)sizeof(T));
            array.pvData = data;
            array.rgsabound.e0.cElements = checked((uint)elements.Length);
            VARIANT value = default;
            value.vt = VARENUM.VT_ARRAY | nativeType;
            value.parray = &array;
            try
            {
                return WmiValue.Read(&value, type | WmiValue.ArrayFlag);
            }
            finally
            {
                for (var index = 0; nativeType == VARENUM.VT_BSTR && index < elements.Length; index++)
                {
                    Marshal.FreeBSTR(((IntPtr*)data)[index]);
                }
            }
        }
    }
}
