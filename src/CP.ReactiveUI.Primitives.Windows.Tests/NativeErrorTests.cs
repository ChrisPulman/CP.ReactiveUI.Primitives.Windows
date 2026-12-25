// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the exceptions for native failures.</summary>
public sealed class NativeErrorTests
{
    /// <summary>The native result for a missing file, which carries a Windows error code.</summary>
    private const int FileNotFound = unchecked((int)0x80070002);

    /// <summary>The native result for a failure without a Windows error code.</summary>
    private const int Unspecified = unchecked((int)0x80004005);

    /// <summary>Verifies only results of the Windows facility change to an error code.</summary>
    /// <param name="result">The native result.</param>
    /// <param name="expected">The expected error code.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(Five, Five)]
    [Arguments(FileNotFound, Two)]
    [Arguments(Unspecified, Unspecified)]
    public async Task Create_EachResult_KeepsWindowsErrorAsync(int result, int expected)
    {
        await Assert.That(NativeError.ToErrorCode(result)).IsEqualTo(expected);
        await Assert.That(NativeError.Create(result).NativeErrorCode).IsEqualTo(expected);
    }

    /// <summary>Verifies the Windows error of each exception with which .NET reports a failure of the registry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToErrorCode_EachException_ReturnsWindowsErrorAsync()
    {
        const int InvalidParameter = 87;
        (Exception Failure, int Expected)[] failures =
        [
            (new System.Security.SecurityException(), Five),
            (new UnauthorizedAccessException(), Five),
            (new ArgumentException(string.Empty), InvalidParameter),
            (new IOException(string.Empty, Two), Two),
        ];
        foreach (var (failure, expected) in failures)
        {
            await Assert.That(NativeError.ToErrorCode(failure)).IsEqualTo(expected);
        }
    }

    /// <summary>Verifies only a failure throws. The second success code means that nothing changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowIfFailed_OnlyFailures_ThrowsAsync()
    {
        NativeError.ThrowIfFailed(new(0));
        NativeError.ThrowIfFailed(new(1));
        var failure = await Assert.That(static () => NativeError.ThrowIfFailed(new(FileNotFound))).Throws<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(Two);
        await Assert.That(failure.Message).IsEqualTo(new NativeWin32Exception(Two).Message);
    }
}
