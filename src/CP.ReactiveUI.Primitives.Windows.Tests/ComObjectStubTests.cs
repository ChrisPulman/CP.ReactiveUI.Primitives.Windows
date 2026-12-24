// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the COM test double that returns other test doubles.</summary>
public sealed class ComObjectStubTests
{
    /// <summary>Verifies a request for an exposed interface returns and references the other stub.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expose_RequestedInterface_ReturnsOtherStubAsync()
    {
        var ownId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        using var other = new ComObjectStub(otherId, Three);
        using var stub = new ComObjectStub(ownId, Three);
        stub.Expose(otherId, other);

        await Assert.That(Request(stub, ownId)).IsEqualTo(stub.Pointer);
        await Assert.That(Request(stub, otherId)).IsEqualTo(other.Pointer);
        await Assert.That(stub.References).IsEqualTo(Two);
        await Assert.That(other.References).IsEqualTo(Two);
        await Assert.That(() => Request(other, ownId)).Throws<InvalidCastException>();
    }

    /// <summary>Requests an interface.</summary>
    /// <param name="stub">The stub.</param>
    /// <param name="interfaceId">The interface.</param>
    /// <returns>The interface pointer.</returns>
    private static IntPtr Request(ComObjectStub stub, Guid interfaceId)
    {
#if NETFRAMEWORK
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(stub.Pointer, ref interfaceId, out var pointer));
#else
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(stub.Pointer, in interfaceId, out var pointer));
#endif
        return pointer;
    }
}
