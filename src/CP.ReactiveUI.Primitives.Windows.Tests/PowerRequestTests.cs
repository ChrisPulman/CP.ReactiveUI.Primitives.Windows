// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32.SafeHandles;
using Windows.Win32.System.Power;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies requests that keep the computer awake.</summary>
public sealed class PowerRequestTests
{
    /// <summary>The reason of the test requests.</summary>
    private const string Reason = "Running tests";

    /// <summary>The Windows error of a refused test request.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The Windows error for an operation that the computer does not support.</summary>
    private const int NotSupported = 50;

    /// <summary>The calls of the order that a display request needs.</summary>
    private const string DisplayCalls = "create Running tests, set System, set Display, clear System, clear Display, close";

    /// <summary>The calls of a system request.</summary>
    private const string SystemCalls = "create Running tests, set System, clear System, close";

    /// <summary>Verifies real requests, which end once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeepSystemAwake_RealRequest_StartsAndEndsAsync()
    {
        var request = PowerRequest.KeepSystemAwake(Reason);
        request.Dispose();
        request.Dispose();

        await Assert.That(request).IsNotNull();
    }

    /// <summary>Verifies a real display request. Windows can refuse it on a computer without a display.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeepDisplayOn_RealRequest_StartsOrIsNotSupportedAsync()
    {
        var error = 0;
        try
        {
            using (PowerRequest.KeepDisplayOn(Reason))
            {
                error = 0;
            }
        }
        catch (NativeWin32Exception exception)
        {
            error = exception.NativeErrorCode;
        }

        await Assert.That(error is 0 or NotSupported).IsTrue();
    }

    /// <summary>Verifies the order of the native calls. The second disposal does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_StartAndEnd_InOrderAsync()
    {
        using var power = new FakePower();
        var display = PowerRequest.KeepDisplayOn(Reason);
        display.Dispose();
        display.Dispose();
        await Assert.That(power.TakeCalls()).IsEqualTo(DisplayCalls);

        PowerRequest.KeepSystemAwake(Reason).Dispose();
        await Assert.That(power.TakeCalls()).IsEqualTo(SystemCalls);
    }

    /// <summary>Verifies a refused request releases everything and reports the first error.</summary>
    /// <param name="successes">The number of native calls that work.</param>
    /// <param name="calls">The expected calls.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, "create Running tests, close")]
    [Arguments(1, "create Running tests, set System, close")]
    [Arguments(2, "create Running tests, set System, set Display, clear System, close")]
    public async Task KeepDisplayOn_Refused_ReleasesRequestAsync(int successes, string calls)
    {
        using var power = new FakePower { Successes = successes };
        var failure = await Assert.That(static () => PowerRequest.KeepDisplayOn(Reason)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(power.TakeCalls()).IsEqualTo(calls);
    }

    /// <summary>Verifies a request needs a reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_WithoutReason_AreRefusedAsync()
    {
        using var source = new Signal<int>();
        await Assert.That(static () => PowerRequest.KeepSystemAwake(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => PowerRequest.KeepDisplayOn(" ")).ThrowsExactly<ArgumentException>();
        await Assert.That(() => source.KeepSystemAwake(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => source.KeepDisplayOn(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ((IObservable<int>)null!).KeepSystemAwake(Reason)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies each subscription has its own request, which ends with the subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extension_TwoSubscriptions_HaveOwnRequestsAsync()
    {
        using var power = new FakePower();
        using var source = new Signal<int>();
        var values = new List<int>();
        var stream = source.KeepSystemAwake(Reason);
        await Assert.That(power.Active).IsEqualTo(0);

        var first = stream.Subscribe(values.Add);
        var second = source.KeepDisplayOn(Reason).Subscribe(values.Add);
        source.OnNext(One);
        await Assert.That(power.Active).IsEqualTo(Two);
        await Assert.That(values.Count).IsEqualTo(Two);

        first.Dispose();
        await Assert.That(power.Active).IsEqualTo(1);
        second.Dispose();
        await Assert.That(power.Active).IsEqualTo(0);
        await Assert.That(source.HasObservers).IsFalse();
    }

    /// <summary>Verifies the request ends before the observer gets the end of the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extension_StreamEnds_ReleasesRequestFirstAsync()
    {
        using var power = new FakePower();
        using var source = new Signal<int>();
        List<int> active = [];
        using var completed = source.KeepSystemAwake(Reason).Subscribe(static _ => { }, static _ => { }, () => active.Add(power.Active));
        source.OnCompleted();

        using var failing = new Signal<int>();
        using var failed = failing.KeepSystemAwake(Reason).Subscribe(static _ => { }, _ => active.Add(power.Active));
        failing.OnError(new InvalidOperationException());

        await Assert.That(active).IsEquivalentTo([0, 0]);
        await Assert.That(power.TakeCalls()).IsEqualTo($"{SystemCalls}, {SystemCalls}");
    }

    /// <summary>Verifies a refused request ends the subscription, and the source does not start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extension_RequestRefused_ReportsErrorAsync()
    {
        using var power = new FakePower { Successes = 0 };
        using var source = new Signal<int>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        using var subscription = source.KeepSystemAwake(Reason).Subscribe(observer);

        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(source.HasObservers).IsFalse();
    }

    /// <summary>Verifies a source or an observer that throws does not leave a request behind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Extension_Throws_ReleasesRequestAsync()
    {
        using var power = new FakePower();
        var broken = new UncheckedObservable<int>(new InvalidOperationException("source"));
        await Assert.That(() => broken.KeepSystemAwake(Reason).Subscribe(static _ => { })).ThrowsExactly<InvalidOperationException>();
        await Assert.That(power.Active).IsEqualTo(0);

        using var source = new Signal<int>();
        using var subscription = source.KeepSystemAwake(Reason).Subscribe(static _ => throw new InvalidOperationException("observer"));
        await Assert.That(() => source.OnNext(One)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(power.Active).IsEqualTo(0);
        await Assert.That(source.HasObservers).IsFalse();
    }

    /// <summary>Records the native calls, and refuses them after a number of successes.</summary>
    private sealed class FakePower : IDisposable
    {
        /// <summary>The calls.</summary>
        private readonly List<string> _calls = [];

        /// <summary>The replaced operations.</summary>
        private readonly IDisposable _operations;

        /// <summary>Initializes a new instance of the <see cref="FakePower"/> class.</summary>
        internal FakePower() => _operations = PowerRequest.OverrideOperationsForTesting(Create, Set, Clear);

        /// <summary>Gets or sets the number of calls that still work.</summary>
        internal int Successes { get; set; } = int.MaxValue;

        /// <summary>Gets the number of open requests.</summary>
        internal int Active { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _operations.Dispose();

        /// <summary>Returns the calls and forgets them.</summary>
        /// <returns>The calls.</returns>
        internal string TakeCalls()
        {
            var calls = string.Join(", ", _calls);
            _calls.Clear();
            return calls;
        }

        /// <summary>Gets the short name of a type.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The name.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string GetName(POWER_REQUEST_TYPE type) => type == POWER_REQUEST_TYPE.PowerRequestDisplayRequired ? "Display" : "System";

        /// <summary>Creates a request.</summary>
        /// <param name="reason">The reason.</param>
        /// <returns>The request.</returns>
        private SafeHandle Create(string reason)
        {
            _calls.Add($"create {reason}");
            Active++;
            return new FakeRequest(Succeed(), () =>
            {
                Active--;
                _calls.Add("close");
            });
        }

        /// <summary>Starts a type.</summary>
        /// <param name="request">The request.</param>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true" /> on success.</returns>
        private bool Set(SafeHandle request, POWER_REQUEST_TYPE type)
        {
            _calls.Add($"set {GetName(type)}");
            return Succeed();
        }

        /// <summary>Ends a type.</summary>
        /// <param name="request">The request.</param>
        /// <param name="type">The type.</param>
        /// <returns><see langword="false" />, which nothing depends on.</returns>
        private bool Clear(SafeHandle request, POWER_REQUEST_TYPE type)
        {
            _calls.Add($"clear {GetName(type)}");
            return false;
        }

        /// <summary>Counts a call.</summary>
        /// <returns><see langword="true" /> when the call works.</returns>
        private bool Succeed()
        {
            Successes--;
            if (Successes >= 0)
            {
                return true;
            }

            // The process does not exist, so this call sets the Windows error.
            _ = Kernel32Api.OpenProcess(ProcessAccessRights.QueryInformation, inheritHandle: false, 0);
            return false;
        }
    }

    /// <summary>A request without a native handle.</summary>
    private sealed class FakeRequest : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Records the release.</summary>
        private readonly Action _release;

        /// <summary>Whether the handle was released.</summary>
        private bool _isReleased;

        /// <summary>Initializes a new instance of the <see cref="FakeRequest"/> class.</summary>
        /// <param name="isValid">Whether the creation worked.</param>
        /// <param name="release">Records the release.</param>
        internal FakeRequest(bool isValid, Action release)
            : base(ownsHandle: true)
        {
            _release = release;
            SetHandle(new(isValid ? One : -1));
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            // The base class does not release an invalid handle.
            if (!_isReleased)
            {
                _isReleased = true;
                _release();
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc />
        protected override bool ReleaseHandle() => true;
    }
}
