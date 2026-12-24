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

/// <summary>Verifies power schemes and settings. The plans of the computer keep their settings.</summary>
public sealed class PowerPlanTests
{
    /// <summary>The error for a buffer that is too small.</summary>
    private const uint MoreData = 234;

    /// <summary>The error for a scheme that does not exist.</summary>
    private const uint FileNotFound = 2;

    /// <summary>A scheme name in the native encoding, with its terminator.</summary>
    private static readonly byte[] NativeName = Encoding.Unicode.GetBytes("Balanced\0");

    /// <summary>Verifies every identifier matches the Windows SDK.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PowerSettings_Identifiers_MatchWindowsSdk()
    {
        await Assert.That(PowerSettings.ProcessorSubgroup).IsEqualTo(Guid.Parse("54533251-82BE-4824-96C1-47B60B740D00"));
        await Assert.That(PowerSettings.DisplaySubgroup).IsEqualTo(Guid.Parse("7516B95F-F776-4464-8C53-06167F40CC99"));
        await Assert.That(PowerSettings.SleepSubgroup).IsEqualTo(Guid.Parse("238C9FA8-0AAD-41ED-83F4-97BE242C8F20"));
        await Assert.That(PowerSettings.ProcessorMinimumState).IsEqualTo(Guid.Parse("893DEE8E-2BEF-41E0-89C6-B55D0929964C"));
        await Assert.That(PowerSettings.ProcessorMaximumState).IsEqualTo(Guid.Parse("BC5038F7-23E0-4960-96DA-33ABAF5935EC"));
        await Assert.That(PowerSettings.ProcessorThrottlePolicy).IsEqualTo(Guid.Parse("57027304-4AF6-4104-9260-E3D95248FC36"));
        await Assert.That(PowerSettings.ProcessorEnergyPreference).IsEqualTo(Guid.Parse("36687F9E-E3A5-4DBF-B1DC-15EB381C6863"));
        await Assert.That(PowerSettings.ProcessorBoostMode).IsEqualTo(Guid.Parse("BE337238-0D82-4146-A960-4F3749D470C7"));
        await Assert.That(PowerSettings.DisplayIdleTimeout).IsEqualTo(Guid.Parse("3C0BC021-C8A8-4E07-A973-6B14CBCB2B7E"));
        await Assert.That(PowerSettings.SleepIdleTimeout).IsEqualTo(Guid.Parse("29F6C1DB-86DA-48C5-9FDB-F2B67B1F44DA"));
    }

    /// <summary>Verifies the active scheme is one of the installed schemes and has a name.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GetPlans_Windows_IncludesActiveScheme()
    {
        var active = PowerPlans.GetActive();
        PowerPlan[] plans = [.. PowerPlans.GetPlans()];
        var identifiers = new HashSet<Guid>(Array.ConvertAll(plans, static plan => plan.Id));

        await Assert.That(identifiers.Contains(active.Id)).IsTrue();
        await Assert.That(identifiers.Count).IsEqualTo(plans.Length);
        await Assert.That(active.FriendlyName.Length).IsGreaterThan(0);
        await Assert.That(active.FriendlyName).DoesNotContain("\0");
    }

    /// <summary>Verifies Windows stores the value for each power source of the selected plan only.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task WithValues_CopiedPlan_StoresEachPowerSource()
    {
        const uint pluggedIn = 90;
        const uint battery = 80;
        var active = PowerPlans.GetActive();
        var activePluggedIn = active.ReadAcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState);
        var activeBattery = active.ReadDcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState);
        using var copy = new TemporaryPlan(active.Id);
        var plan = PowerPlan.ForId(copy.Id)
            .WithAcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState, pluggedIn)
            .WithDcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState, battery);

        await Assert.That(plan.ReadAcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState)).IsEqualTo(pluggedIn);
        await Assert.That(plan.ReadDcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState)).IsEqualTo(battery);
        await Assert.That(active.ReadAcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState)).IsEqualTo(activePluggedIn);
        await Assert.That(active.ReadDcValue(PowerSettings.ProcessorSubgroup, PowerSettings.ProcessorMaximumState)).IsEqualTo(activeBattery);
    }

    /// <summary>Verifies Windows accepts the activation of the plan that is already active.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SetActive_ActivePlan_StaysActive()
    {
        var id = PowerPlans.GetActive().Id;
        PowerPlans.SetActive(id);
        await Assert.That(PowerPlans.GetActive().Id).IsEqualTo(id);
    }

    /// <summary>Verifies an unknown scheme has no name.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FriendlyName_UnknownScheme_Throws()
    {
        var plan = PowerPlan.ForId(Guid.NewGuid());
        await Assert.That(() => plan.FriendlyName).Throws<NativeWin32Exception>();
    }

    /// <summary>Verifies both documented answers to a size request lead to the complete name without its terminator.</summary>
    /// <param name="sizeResult">The result of the size request.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(MoreData)]
    public async Task FriendlyName_SizeRequest_ReadsName(uint sizeResult)
    {
        var id = Guid.NewGuid();
        var requested = new List<Guid>();
        var plan = new PowerPlan(id, new PowerPlanOperations
        {
            ReadName = (scheme, buffer) =>
            {
                requested.Add(scheme);
                if (buffer is null)
                {
                    return (sizeResult, (uint)NativeName.Length);
                }

                NativeName.CopyTo(buffer, 0);
                return (0, (uint)buffer.Length);
            },
        });

        await Assert.That(plan.FriendlyName).IsEqualTo("Balanced");
        await Assert.That(requested.Count).IsEqualTo(1 + 1);
        await Assert.That(requested.TrueForAll(scheme => scheme == id)).IsTrue();
    }

    /// <summary>Verifies the Windows error of a failed size request or name read is reported.</summary>
    /// <param name="sizeResult">The result of the size request.</param>
    /// <param name="nameResult">The result of the name read.</param>
    /// <param name="expected">The reported error.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(FileNotFound, 0U, 2)]
    [Arguments(MoreData, FileNotFound, 2)]
    [Arguments(0U, MoreData, 234)]
    public async Task FriendlyName_NativeFailure_Throws(uint sizeResult, uint nameResult, int expected)
    {
        var plan = new PowerPlan(Guid.NewGuid(), new PowerPlanOperations { ReadName = (_, buffer) => (buffer is null ? sizeResult : nameResult, (uint)NativeName.Length) });
        var error = await Assert.That(() => plan.FriendlyName).Throws<NativeWin32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(expected);
    }

    /// <summary>An empty identifier cannot identify an installed plan.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ForId_EmptyIdentifier_Throws() =>
        await Assert.That(static () => PowerPlan.ForId(Guid.Empty)).Throws<ArgumentException>();

    /// <summary>Creating a plan target retains identity without native calls.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ForId_PreservesIdentifier()
    {
        var id = Guid.NewGuid();
        await Assert.That(PowerPlan.ForId(id).Id).IsEqualTo(id);
    }

    /// <summary>Mocked native success codes are accepted.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Check_Success_DoesNotThrow() =>
        await Assert.That(static () => PowerNativeMethods.Check(0)).ThrowsNothing();

    /// <summary>Mocked native access denied codes become native exceptions.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Check_AccessDenied_Throws()
    {
        const uint accessDenied = 5;
        await Assert.That(static () => PowerNativeMethods.Check(accessDenied)).Throws<NativeWin32Exception>();
    }

    /// <summary>Fluent writes preserve AC and DC selection and activation order.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FluentControls_ForwardExplicitRequests()
    {
        const uint pluggedInValue = 25;
        const uint batteryValue = 50;
        var id = Guid.NewGuid();
        var subgroup = Guid.NewGuid();
        var setting = Guid.NewGuid();
        var calls = new List<string>();
        var observedPlans = new List<Guid>();
        var observedSubgroups = new List<Guid>();
        var observedSettings = new List<Guid>();
        var observedValues = new List<uint>();
        var target = new PowerPlan(id, new PowerPlanOperations
        {
            Write = (plan, group, key, dc, value) =>
            {
                calls.Add(dc ? "dc" : "ac");
                observedPlans.Add(plan);
                observedSubgroups.Add(group);
                observedSettings.Add(key);
                observedValues.Add(value);
                return 0;
            },
            Activate = plan =>
            {
                calls.Add("activate");
                observedPlans.Add(plan);
                return 0;
            },
        });
        var result = target.WithAcValue(subgroup, setting, pluggedInValue).WithDcValue(subgroup, setting, batteryValue).Activate();
        await Assert.That(ReferenceEquals(result, target)).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo("ac,dc,activate");
        await Assert.That(observedPlans.TrueForAll(plan => plan == id)).IsTrue();
        await Assert.That(observedSubgroups.TrueForAll(group => group == subgroup)).IsTrue();
        await Assert.That(observedSettings.TrueForAll(key => key == setting)).IsTrue();
        await Assert.That(observedValues[0]).IsEqualTo(pluggedInValue);
        await Assert.That(observedValues[1]).IsEqualTo(batteryValue);
    }

    /// <summary>Native write failure stops the fluent operation and retains its error code.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task WithAcValue_NativeFailure_Throws()
    {
        const uint accessDenied = 5;
        var target = new PowerPlan(Guid.NewGuid(), new PowerPlanOperations { Write = static (_, _, _, _, _) => accessDenied });
        await Assert.That(() => target.WithAcValue(Guid.Empty, Guid.Empty, 0)).Throws<NativeWin32Exception>();
    }

    /// <summary>AC and DC reads preserve the requested source and native values.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadValues_ForwardAcDcSelection()
    {
        const uint pluggedInValue = 25;
        const uint batteryValue = 50;
        var target = new PowerPlan(Guid.NewGuid(), new PowerPlanOperations { Read = static (_, _, _, dc) => new(0, dc ? batteryValue : pluggedInValue) });
        await Assert.That(target.ReadAcValue(Guid.Empty, Guid.Empty)).IsEqualTo(pluggedInValue);
        await Assert.That(target.ReadDcValue(Guid.Empty, Guid.Empty)).IsEqualTo(batteryValue);
    }

    /// <summary>Owns an inactive copy of a power plan.</summary>
    private sealed class TemporaryPlan : IDisposable
    {
        /// <summary>The longest wait for the Windows power tool, in milliseconds.</summary>
        private const int ExitTimeoutMilliseconds = 30_000;

        /// <summary>Initializes a new instance of the <see cref="TemporaryPlan"/> class.</summary>
        /// <param name="source">The plan to copy.</param>
        internal TemporaryPlan(Guid source) => Configure($"/duplicatescheme {source} {Id}");

        /// <summary>Gets the identifier of the copy.</summary>
        internal Guid Id { get; } = Guid.NewGuid();

        /// <summary>Deletes the copy.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Configure($"/delete {Id}");

        /// <summary>Runs the Windows power tool.</summary>
        /// <param name="arguments">The command line arguments.</param>
        /// <exception cref="TimeoutException">The tool did not finish in time.</exception>
        /// <exception cref="InvalidOperationException">The tool rejected the command.</exception>
        private static void Configure(string arguments)
        {
            var program = Path.Combine(Environment.SystemDirectory, "powercfg.exe");
            using var tool = new Process { StartInfo = new(program, arguments) { CreateNoWindow = true, RedirectStandardOutput = true, UseShellExecute = false } };
            _ = tool.Start();
            if (WaitForExitCode(tool) is not { } exitCode)
            {
                tool.Kill();
                throw new TimeoutException();
            }

            if (exitCode != 0)
            {
                throw new InvalidOperationException($"powercfg {arguments} returned {exitCode}.");
            }
        }

        /// <summary>Waits until a program finishes.</summary>
        /// <param name="tool">The running program.</param>
        /// <returns>The exit code, or <see langword="null"/> when the program did not finish in time.</returns>
        private static int? WaitForExitCode(Process tool) =>
#if NET11_0_OR_GREATER
            tool.TryWaitForExitStatus(TimeSpan.FromMilliseconds(ExitTimeoutMilliseconds), out var status) ? status.ExitCode : null;
#else
            tool.WaitForExit(ExitTimeoutMilliseconds) ? tool.ExitCode : null;
#endif
    }
}
