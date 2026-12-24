// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Telemetry;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the requests, addresses and default options of Citrix Monitor Service telemetry.</summary>
public sealed class CitrixMonitorTelemetryTests
{
    /// <summary>The Monitor Service address with its last slash.</summary>
    private const string BaseAddress = "https://server/Citrix/Monitor/OData/v4/Data/";

    /// <summary>The longest time that a test waits for a snapshot.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies that telemetry without options polls the default entities at once, and that a missing response is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultOptionsPollTheDefaultEntitiesAtOnceAsync()
    {
        var telemetry = new CitrixMonitorTelemetry(new DelegateCitrixMonitorTelemetryTransport(
            static (request, _) => Task.FromResult(request.Name == CitrixMonitorTelemetry.SessionsName ? null : request.Entity)));

        var sessions = await ReceiveFirstAsync(telemetry.Sessions);
        var utilizations = await ReceiveFirstAsync(telemetry.MachineResourceUtilizations);
        var connectionFailures = await ReceiveFirstAsync(telemetry.ConnectionFailureLogs);
        var applicationFailures = await ReceiveFirstAsync(telemetry.ApplicationFailureLogs);

        await Assert.That(sessions.Entity).IsEqualTo("Sessions");
        await Assert.That(sessions.Query).IsEqualTo(string.Empty);
        await Assert.That(sessions.Json).IsEqualTo(string.Empty);
        await Assert.That(utilizations.Name).IsEqualTo("MachineResourceUtilizations");
        await Assert.That(utilizations.Json).IsEqualTo("ResourceUtilizationSummary");
        await Assert.That(connectionFailures.Json).IsEqualTo("ConnectionFailureLogs");
        await Assert.That(applicationFailures.Name).IsEqualTo("ApplicationFailureLogs");
        await Assert.That(applicationFailures.Json).IsEqualTo("ApplicationErrors");
    }

    /// <summary>Verifies that entities that are not defined are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UndefinedEntitiesAreRejectedAsync()
    {
        const CitrixMachineResourceUtilizationTelemetryEntity utilization = (CitrixMachineResourceUtilizationTelemetryEntity)NinetyNine;
        const CitrixApplicationFailureTelemetryEntity failure = (CitrixApplicationFailureTelemetryEntity)NinetyNine;

        await Assert.That(static () => CitrixMonitorTelemetry.GetMachineResourceUtilizationEntity(utilization)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => CitrixMonitorTelemetry.GetApplicationFailureEntity(failure)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => CreateTelemetry(new() { MachineResourceUtilizationEntity = utilization })).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => CreateTelemetry(new() { ApplicationFailureEntity = failure })).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that the polling interval must be positive.</summary>
    /// <param name="ticks">The polling interval.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    public async Task PollingIntervalMustBePositiveAsync(long ticks) =>
        await Assert.That(() => CreateTelemetry(new() { PollingInterval = TimeSpan.FromTicks(ticks) })).Throws<ArgumentOutOfRangeException>();

    /// <summary>Verifies that an address is the entity below the base address with an optional query.</summary>
    /// <param name="baseAddress">The base address.</param>
    /// <param name="query">The query of the request.</param>
    /// <param name="expectedQuery">The query of the address.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BaseAddress, null, "")]
    [Arguments(BaseAddress, "  ", "")]
    [Arguments(BaseAddress, "$top=1", "?$top=1")]
    [Arguments("https://server/Citrix/Monitor/OData/v4/Data", " ?$top=1", "?$top=1")]
    public async Task AddressCombinesBaseEntityAndQueryAsync(string baseAddress, string query, string expectedQuery)
    {
        var request = new CitrixMonitorTelemetryRequest("name", "Machines", query);

        var address = new CitrixMonitorTelemetryUriBuilder(new(baseAddress)).CreateRequestUri(request);

        await Assert.That(request.Query).IsEqualTo(query ?? string.Empty);
        await Assert.That(address.AbsoluteUri).IsEqualTo($"{BaseAddress}Machines{expectedQuery}");
    }

    /// <summary>Creates telemetry that has no responses.</summary>
    /// <param name="options">The options.</param>
    /// <returns>The telemetry.</returns>
    private static CitrixMonitorTelemetry CreateTelemetry(CitrixMonitorTelemetryOptions options) =>
        new(new DelegateCitrixMonitorTelemetryTransport(static (_, _) => Task.FromResult(string.Empty)), options);

    /// <summary>Gets the first snapshot of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The snapshot.</returns>
    private static async Task<CitrixMonitorTelemetrySnapshot> ReceiveFirstAsync(IObservable<CitrixMonitorTelemetrySnapshot> stream)
    {
        var first = new TaskCompletionSource<CitrixMonitorTelemetrySnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = stream.Subscribe(value => first.TrySetResult(value), error => first.TrySetException(error));
        return await TaskTimeout.WithinAsync(first.Task, Timeout);
    }
}
