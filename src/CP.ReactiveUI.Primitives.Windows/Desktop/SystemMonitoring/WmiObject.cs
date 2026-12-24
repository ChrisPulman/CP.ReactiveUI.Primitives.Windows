// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Variant;
using Windows.Win32.System.Wmi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Copies property values between CIM objects and managed rows.</summary>
internal static class WmiObject
{
    /// <summary>Copies every provider property to a row that has no native lifetime.</summary>
    /// <param name="item">The CIM object.</param>
    /// <returns>The detached row.</returns>
    internal static unsafe WmiRow Detach(IWbemClassObject* item)
    {
        Dictionary<string, object?> properties = [with(StringComparer.OrdinalIgnoreCase)];
        _ = WmiError.Check(item->BeginEnumeration((int)WBEM_CONDITION_FLAG_TYPE.WBEM_FLAG_NONSYSTEM_ONLY));
        bool found;
        do
        {
            found = ReadNext(item, properties);
        }
        while (found);

        _ = WmiError.Check(item->EndEnumeration());
        return new(properties);
    }

    /// <summary>Copies an owned CIM object and releases it.</summary>
    /// <param name="item">The owned CIM object, or null for a method without output.</param>
    /// <returns>The detached row, which is empty for null.</returns>
    internal static unsafe WmiRow DetachAndRelease(IWbemClassObject* item)
    {
        if (item is null)
        {
            return new([]);
        }

        try
        {
            return Detach(item);
        }
        finally
        {
            _ = item->Release();
        }
    }

    /// <summary>Writes input parameters.</summary>
    /// <param name="item">The input parameter object.</param>
    /// <param name="values">The parameter values.</param>
    internal static unsafe void Fill(IWbemClassObject* item, IReadOnlyDictionary<string, object> values)
    {
        foreach (var pair in values)
        {
            var value = WmiValue.Create(pair.Value);
            try
            {
                fixed (char* name = pair.Key)
                {
                    _ = WmiError.Check(item->Put(name, 0, &value, 0));
                }
            }
            finally
            {
                _ = PInvoke.VariantClear(&value);
            }
        }
    }

    /// <summary>Copies the next property of an enumeration.</summary>
    /// <param name="item">The CIM object being enumerated.</param>
    /// <param name="properties">The destination.</param>
    /// <returns><see langword="false"/> when the enumeration is complete.</returns>
    private static unsafe bool ReadNext(IWbemClassObject* item, Dictionary<string, object?> properties)
    {
        BSTR name = default;
        VARIANT value = default;
        var type = 0;
        var status = WmiError.Check(item->Next(0, &name, &value, &type, null));
        if (status.Value == (int)WBEMSTATUS.WBEM_S_NO_MORE_DATA)
        {
            return false;
        }

        try
        {
            properties[name.ToString()] = WmiValue.Read(&value, type);
            return true;
        }
        finally
        {
            PInvoke.SysFreeString(name);
            _ = PInvoke.VariantClear(&value);
        }
    }
}
