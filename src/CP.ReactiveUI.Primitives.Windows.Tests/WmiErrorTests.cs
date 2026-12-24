// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.InteropServices;
using Windows.Win32.System.Wmi;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies native WMI statuses become descriptive exceptions and availability.</summary>
public sealed class WmiErrorTests
{
    /// <summary>The status for an unknown class.</summary>
    private const int InvalidClass = unchecked((int)0x80041010);

    /// <summary>The Win32 access failure.</summary>
    private const int Win32AccessDenied = unchecked((int)0x80070005);

    /// <summary>A failure outside the WMI facility.</summary>
    private const int ServerUnavailable = unchecked((int)0x800706BA);

    /// <summary>Verifies documented statuses map to availability.</summary>
    /// <param name="status">The native status.</param>
    /// <param name="expected">The expected availability.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Win32AccessDenied, WmiQueryStatus.AccessDenied)]
    [Arguments((int)WBEMSTATUS.WBEM_E_ACCESS_DENIED, WmiQueryStatus.AccessDenied)]
    [Arguments(InvalidClass, WmiQueryStatus.Unavailable)]
    [Arguments((int)WBEMSTATUS.WBEM_E_INVALID_NAMESPACE, WmiQueryStatus.Unavailable)]
    [Arguments((int)WBEMSTATUS.WBEM_E_NOT_FOUND, WmiQueryStatus.Unavailable)]
    [Arguments((int)WBEMSTATUS.WBEM_E_PROVIDER_NOT_FOUND, WmiQueryStatus.Unavailable)]
    [Arguments((int)WBEMSTATUS.WBEM_E_TIMED_OUT, WmiQueryStatus.TimedOut)]
    [Arguments((int)WBEMSTATUS.WBEM_E_PROVIDER_TIMED_OUT, WmiQueryStatus.TimedOut)]
    [Arguments(ServerUnavailable, WmiQueryStatus.Failed)]
    public async Task MapStatus_NativeStatus_ReturnsAvailabilityAsync(int status, WmiQueryStatus expected)
    {
        await Assert.That(WmiError.MapStatus(status)).IsEqualTo(expected);
        await Assert.That(new WindowsManagementException(null, status).Status).IsEqualTo(expected);
    }

    /// <summary>Verifies informational success statuses are returned to the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Check_SuccessStatus_ReturnsStatusAsync() =>
        await Assert.That(WmiError.Check(new((int)WBEMSTATUS.WBEM_S_TIMEDOUT)).Value).IsEqualTo((int)WBEMSTATUS.WBEM_S_TIMEDOUT);

    /// <summary>Verifies a WMI failure carries its documented name and native status.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Check_WmiFailure_NamesStatusAsync()
    {
        var exception = Capture(InvalidClass);
        await Assert.That(exception).IsTypeOf<WindowsManagementException>();
        await Assert.That(exception.HResult).IsEqualTo(InvalidClass);
        await Assert.That(exception.Message).IsEqualTo("WBEM_E_INVALID_CLASS (0x80041010)");
        await Assert.That(WmiError.IsProviderFailure(exception)).IsTrue();
    }

    /// <summary>Verifies a system failure carries the system message and native status.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Check_SystemFailure_DescribesStatusAsync()
    {
        var exception = Capture(ServerUnavailable);
        await Assert.That(exception).IsTypeOf<WindowsManagementException>();
        await Assert.That(exception.HResult).IsEqualTo(ServerUnavailable);
        await Assert.That(exception.Message).EndsWith(" (0x800706BA)");
    }

    /// <summary>Verifies access failures use the standard exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Check_AccessFailure_ThrowsStandardExceptionAsync()
    {
        await Assert.That(Capture(Win32AccessDenied)).IsTypeOf<UnauthorizedAccessException>();
        await Assert.That(Capture((int)WBEMSTATUS.WBEM_E_ACCESS_DENIED)).IsTypeOf<UnauthorizedAccessException>();
        await Assert.That(WmiError.IsProviderFailure(new UnauthorizedAccessException())).IsTrue();
        await Assert.That(WmiError.IsProviderFailure(new InvalidOperationException())).IsFalse();
    }

    /// <summary>Verifies the standard exception constructors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsManagementException_StandardConstructors_KeepDetailsAsync()
    {
        const string message = "fixture";
        var cause = new InvalidOperationException();
        await Assert.That(new WindowsManagementException()).IsAssignableTo<ExternalException>();
        await Assert.That(new WindowsManagementException(message).Message).IsEqualTo(message);
        await Assert.That(new WindowsManagementException(message, cause).InnerException).IsSameReferenceAs(cause);
        await Assert.That(new WindowsManagementException(message, InvalidClass).ErrorCode).IsEqualTo(InvalidClass);
    }

    /// <summary>Captures the exception for a failure status.</summary>
    /// <param name="status">The failure status.</param>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The status did not throw.</exception>
    private static Exception Capture(int status)
    {
        try
        {
            _ = WmiError.Check(new(status));
        }
        catch (Exception exception) when (WmiError.IsProviderFailure(exception))
        {
            return exception;
        }

        throw new InvalidOperationException("The status did not throw.");
    }
}
