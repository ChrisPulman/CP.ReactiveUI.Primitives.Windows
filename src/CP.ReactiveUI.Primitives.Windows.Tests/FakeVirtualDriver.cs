// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Plays a Citrix virtual driver that records its calls.</summary>
internal sealed class FakeVirtualDriver : ICitrixVirtualDriverAdapter
{
    /// <inheritdoc />
    public IObservable<CitrixVirtualChannelData> IncomingData { get; init; } = new SilentStream<CitrixVirtualChannelData>();

    /// <inheritdoc />
    public IObservable<CitrixVirtualChannelEvent> Events { get; init; } = new SilentStream<CitrixVirtualChannelEvent>();

    /// <summary>Gets the calls in order, with their arguments.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the cancellation token of the last call.</summary>
    internal CancellationToken LastToken { get; private set; }

    /// <summary>Gets the channel that an open request returns.</summary>
    internal CitrixVirtualChannelHandle OpenChannel { get; init; } = new(Seven);

    /// <summary>Gets the action that runs during a write request.</summary>
    internal Action Writing { get; init; } = static () => { };

    /// <inheritdoc />
    public CitrixVirtualChannelOpenResult DriverOpen(CitrixVirtualChannelOpenRequest request, CancellationToken cancellationToken)
    {
        Record($"open {request.ChannelName}", cancellationToken);
        return new(OpenChannel, CitrixVirtualChannelStatus.Success);
    }

    /// <inheritdoc />
    public CitrixVirtualChannelCloseResult DriverClose(CitrixVirtualChannelHandle channel, CancellationToken cancellationToken)
    {
        Record($"close {channel}", cancellationToken);
        return new(channel, CitrixVirtualChannelStatus.Success);
    }

    /// <inheritdoc />
    public CitrixVirtualChannelWriteResult DriverWrite(CitrixVirtualChannelWriteRequest request, CancellationToken cancellationToken)
    {
        Record($"write {request.Channel}", cancellationToken);
        Writing();
        return new(request.Channel, CitrixVirtualChannelStatus.Success, request.PayloadLength);
    }

    /// <inheritdoc />
    public CitrixVirtualChannelFeatureRegistration VdRegisterFeature(CitrixVirtualChannelFeature feature, CancellationToken cancellationToken)
    {
        Record($"register {feature.Name}", cancellationToken);
        return new(feature.Name, CitrixVirtualChannelStatus.Success);
    }

    /// <summary>Records a call.</summary>
    /// <param name="call">The call and its arguments.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private void Record(string call, CancellationToken cancellationToken)
    {
        Calls.Add(call);
        LastToken = cancellationToken;
    }

    /// <summary>Never sends a notification.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    private sealed class SilentStream<T> : IObservable<T>
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IDisposable Subscribe(IObserver<T> observer) => Scope.Empty;
    }
}
