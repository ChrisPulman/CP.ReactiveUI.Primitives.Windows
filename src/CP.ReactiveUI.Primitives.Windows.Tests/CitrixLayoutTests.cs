// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Reflection.Metadata;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Structs;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the size and every field offset of the structures that Citrix functions return.</summary>
public sealed class CitrixLayoutTests
{
    /// <summary>The number of bytes of a pointer in a 32-bit process.</summary>
    private const int Pointer32 = 4;

    /// <summary>The number of bytes of a pointer in a 64-bit process.</summary>
    private const int Pointer64 = 8;

    /// <summary>Verifies the layouts against the offsets that follow from Wfapi.h, for both process architectures.</summary>
    /// <param name="type">The structure.</param>
    /// <param name="layout32">The field offsets and the size in a 32-bit process.</param>
    /// <param name="layout64">The field offsets and the size in a 64-bit process.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(typeof(AppInfo), "0 4 8 = 12", "0 8 16 = 24")]
    [Arguments(typeof(UserInfo), "0 4 8 = 12", "0 8 16 = 24")]
    [Arguments(typeof(ClientInfo), "0 4 8 12 16 20 = 44", "0 8 16 20 24 28 = 56")]
    [Arguments(typeof(SessionTime), "0 8 16 24 32 = 40", "0 8 16 24 32 = 40")]
    [Arguments(typeof(ClientDisplay), "0 4 8 = 12", "0 4 8 = 12")]
    [Arguments(typeof(ClientLatency), "0 4 8 = 12", "0 4 8 = 12")]
    [Arguments(typeof(OsVersionInfo), "0 4 8 12 16 20 = 276", "0 4 8 12 16 20 = 276")]
    [Arguments(
        typeof(ClientAddress),
        "0 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 = 24",
        "0 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 = 24")]
    public async Task WinFrameStructureHasTheNativeLayoutAsync(Type type, string layout32, string layout64)
    {
        using var metadata = new NativeStructureMetadata(type.Assembly);
        List<int> offsets = [];
        foreach (var fieldName in metadata.GetFieldNames(type.Name))
        {
            offsets.Add(Marshal.OffsetOf(type, fieldName).ToInt32());
        }

        await Assert.That(metadata.Describe(type.Name, Pointer32)).IsEqualTo(layout32);
        await Assert.That(metadata.Describe(type.Name, Pointer64)).IsEqualTo(layout64);
        await Assert.That($"{string.Join(' ', offsets)} = {Marshal.SizeOf(type)}").IsEqualTo(IntPtr.Size == Pointer64 ? layout64 : layout32);
    }

    /// <summary>Verifies the layout of CCM_ICASession against the offsets that follow from CCMSDK.h, for both process architectures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CcmSessionHasTheNativeLayoutAsync()
    {
        const string StructureName = "CcmIcaSession";
        using var metadata = new NativeStructureMetadata(typeof(AppInfo).Assembly);

        await Assert.That(metadata.Describe(StructureName, Pointer32)).IsEqualTo(
            "0 4 8 12 16 20 24 28 32 36 40 44 48 52 56 60 64 68 72 76 80 84 88 92 96 100 104 108 112 116 120 = 124");
        await Assert.That(metadata.Describe(StructureName, Pointer64)).IsEqualTo(
            "0 4 8 16 24 28 32 40 48 56 64 72 76 80 84 88 92 96 100 104 108 112 116 120 124 128 132 136 140 144 148 = 152");
    }

    /// <summary>Verifies that the CCM functions use the calling convention of CCMSDK.h, which only a 32-bit process can observe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CcmFunctionsUseTheStandardCallingConventionAsync()
    {
        using var metadata = new NativeStructureMetadata(typeof(AppInfo).Assembly);

        var functions = metadata.GetFunctionPointers("CcmLibrary");

        await Assert.That(functions.Count).IsEqualTo(Five);
        foreach (var function in functions)
        {
            await Assert.That(function.Value).IsEqualTo(SignatureCallingConvention.StdCall);
        }
    }
}
#endif
