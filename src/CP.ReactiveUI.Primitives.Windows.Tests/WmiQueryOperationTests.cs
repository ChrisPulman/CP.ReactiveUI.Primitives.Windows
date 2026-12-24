// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies query budgets, partial results, and failure mapping without a provider.</summary>
public sealed class WmiQueryOperationTests
{
    /// <summary>The fixture namespace.</summary>
    private const string Namespace = @"root\fixture";

    /// <summary>The fixture query.</summary>
    private const string Wql = "SELECT * FROM Fixture";

    /// <summary>The status for an unknown class.</summary>
    private const int InvalidClass = unchecked((int)0x80041010);

    /// <summary>The number of fixture rows.</summary>
    private const int RowCount = 2;

    /// <summary>A budget that no scripted query exhausts.</summary>
    private static readonly TimeSpan Budget = TimeSpan.FromMinutes(1);

    /// <summary>Verifies a completed query returns its rows in order and releases its resources once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_CompletedReader_ReturnsRowsAndReleasesOnceAsync()
    {
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1), FakeWmiConnection.Row(RowCount));
        string? opened = null;
        var result = WindowsManagement.Query(Namespace, Wql, Budget, path =>
        {
            opened = path;
            return connection;
        });

        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Rows.Count).IsEqualTo(RowCount);
        await Assert.That(result.Rows[0].Properties["value"]).IsEqualTo(1);
        await Assert.That(result.Rows[1].Properties["VALUE"]).IsEqualTo(RowCount);
        await Assert.That(opened).IsEqualTo(Namespace);
        await Assert.That(connection.Query).IsEqualTo(Wql);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies a provider timeout keeps the rows that were read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_ReaderTimesOut_KeepsPartialRowsAsync()
    {
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1)) { Final = WmiReadStatus.TimedOut };
        var result = WindowsManagement.Query(Namespace, Wql, Budget, _ => connection);

        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.TimedOut);
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Rows.Count).IsEqualTo(1);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies a provider that always has another row cannot extend the budget.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_EndlessRows_StopsAtBudgetAsync()
    {
        var spent = TimeSpan.FromMilliseconds(1);
        var clock = new Stopwatch();
        var connection = new FakeWmiConnection(
            () =>
            {
                clock.Start();
                SpinWait.SpinUntil(() => clock.Elapsed > spent);
                return FakeWmiConnection.Row(1)();
            },
            static () => throw new InvalidOperationException());
        var result = WindowsManagement.Query(Namespace, Wql, spent, _ => connection);

        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.TimedOut);
        await Assert.That(result.Rows.Count).IsEqualTo(1);
        await Assert.That(connection.ReadCount).IsEqualTo(1);
    }

    /// <summary>Verifies a failure after the first row keeps that row and the provider message.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_FailureDuringRead_KeepsPartialRowsAsync()
    {
        var connection = new FakeWmiConnection(FakeWmiConnection.Row(1), static () => throw new WindowsManagementException("unknown", InvalidClass));
        var result = WindowsManagement.Query(Namespace, Wql, Budget, _ => connection);

        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.Unavailable);
        await Assert.That(result.Error).IsEqualTo("unknown");
        await Assert.That(result.Rows.Count).IsEqualTo(1);
        await Assert.That(connection.ReaderDisposeCount).IsEqualTo(1);
        await Assert.That(connection.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies a denied connection is reported as availability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_DeniedConnection_ReportsAccessDeniedAsync()
    {
        var result = WindowsManagement.Query(Namespace, Wql, Budget, static _ => throw new UnauthorizedAccessException("denied"));

        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.AccessDenied);
        await Assert.That(result.Error).IsEqualTo("denied");
        await Assert.That(result.Rows).IsEmpty();
    }

    /// <summary>Verifies a programming error is not reported as provider availability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_ProgrammingError_PropagatesAsync() =>
        await Assert.That(static () => WindowsManagement.Query(Namespace, Wql, Budget, static _ => throw new InvalidOperationException())).Throws<InvalidOperationException>();

    /// <summary>Verifies the root namespace and the namespaces below it are accepted in any letter case.</summary>
    /// <param name="path">The local namespace.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("root")]
    [Arguments("ROOT")]
    [Arguments(@"root\cimv2")]
    [Arguments("Root/cimv2")]
    public async Task Query_LocalNamespace_ConnectsAsync(string path)
    {
        var opened = string.Empty;
        var result = WindowsManagement.Query(path, Wql, Budget, name =>
        {
            opened = name;
            return new FakeWmiConnection();
        });

        await Assert.That(opened).IsEqualTo(path);
        await Assert.That(result.Status).IsEqualTo(WmiQueryStatus.Available);
    }

    /// <summary>Verifies a namespace on another machine is rejected before a connection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_RemoteNamespace_ThrowsAsync()
    {
        await Assert.That(static () => WindowsManagement.Query(@"\\server\root\cimv2", Wql)).Throws<ArgumentException>();
        await Assert.That(static () => WindowsManagement.Query(@"\\server\root", Wql)).Throws<ArgumentException>();
        await Assert.That(static () => WindowsManagement.Query("rootx", Wql)).Throws<ArgumentException>();
        await Assert.That(static () => WindowsManagement.ObserveChanges(@"\\server\root\cimv2", Wql)).Throws<ArgumentException>();
    }

    /// <summary>Verifies a budget over five minutes is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Query_ExcessiveBudget_ThrowsAsync() =>
        await Assert.That(static () => WindowsManagement.Query(Namespace, Wql, TimeSpan.FromHours(1))).Throws<ArgumentOutOfRangeException>();
}
