// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that end-session reasons combine and convert as the native flags of WM_ENDSESSION.</summary>
public sealed class EndSessionReasonsTests
{
    /// <summary>The native value of a critical logoff.</summary>
    private const uint CriticalLogoff = 0xC0000000U;

    /// <summary>The same bits as a signed value.</summary>
    private const int SignedCriticalLogoff = unchecked((int)CriticalLogoff);

    /// <summary>Verifies the bitwise operators.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Operators_CombineNativeFlagsAsync()
    {
        var reasons = EndSessionReasons.ENDSESSION_CRITICAL | EndSessionReasons.ENDSESSION_LOGOFF;

        await Assert.That(reasons.ToUInt32()).IsEqualTo(CriticalLogoff);
        await Assert.That(reasons & EndSessionReasons.ENDSESSION_LOGOFF).IsEqualTo(EndSessionReasons.ENDSESSION_LOGOFF);
        await Assert.That(reasons & EndSessionReasons.ENDSESSION_CLOSEAPP).IsEqualTo(EndSessionReasons.None);
        await Assert.That(reasons ^ EndSessionReasons.ENDSESSION_CRITICAL).IsEqualTo(EndSessionReasons.ENDSESSION_LOGOFF);
        await Assert.That((~reasons).ToUInt32()).IsEqualTo(~CriticalLogoff);
    }

    /// <summary>Verifies that signed and unsigned values give the same reasons and are read back unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Conversions_KeepEveryBitAsync()
    {
        var reasons = (EndSessionReasons)CriticalLogoff;

        await Assert.That((EndSessionReasons)SignedCriticalLogoff).IsEqualTo(reasons);
        await Assert.That((int)reasons).IsEqualTo(SignedCriticalLogoff);
        await Assert.That((uint)reasons).IsEqualTo(CriticalLogoff);
        await Assert.That(reasons.ToString()).IsEqualTo("0xC0000000");
        await Assert.That(EndSessionReasons.ENDSESSION_CLOSEAPP.ToString()).IsEqualTo("0x00000001");
    }

    /// <summary>Verifies that all requested flags have to be set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HasFlag_RequiresAllFlagsAsync()
    {
        var reasons = EndSessionReasons.ENDSESSION_CRITICAL | EndSessionReasons.ENDSESSION_LOGOFF;

        await Assert.That(reasons.HasFlag(EndSessionReasons.ENDSESSION_CRITICAL)).IsTrue();
        await Assert.That(reasons.HasFlag(EndSessionReasons.ENDSESSION_CRITICAL | EndSessionReasons.ENDSESSION_CLOSEAPP)).IsFalse();
        await Assert.That(reasons.HasFlag(EndSessionReasons.None)).IsTrue();
        await Assert.That(EndSessionReasons.None.HasFlag(EndSessionReasons.ENDSESSION_LOGOFF)).IsFalse();
    }
}
