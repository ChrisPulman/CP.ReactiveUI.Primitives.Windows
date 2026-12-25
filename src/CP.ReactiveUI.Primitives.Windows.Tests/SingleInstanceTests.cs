// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Pipes;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the single instance of an application with real pipes, in one process.</summary>
#if NETFRAMEWORK
public sealed class SingleInstanceTests
#else
public sealed partial class SingleInstanceTests
#endif
{
    /// <summary>The number of starts that wait for an observer.</summary>
    private const int MaximumWaiting = 100;

    /// <summary>The event id of a later start that failed.</summary>
    private const int RejectedEventId = 2500;

    /// <summary>The longest wait of a client for the pipe, in milliseconds.</summary>
    private const int ConnectMilliseconds = 10_000;

    /// <summary>The longest wait for a notification.</summary>
    private static readonly TimeSpan WaitTime = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the public methods: the second start forwards its arguments to the first one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAcquire_SecondStart_ForwardsArgumentsAsync()
    {
        string[] arguments = ["--open", string.Empty, "say \"hi\"", "line\r\nbreak", "\u00E4\u4F60\U0001F600"];
        var id = CreateId();
        await Assert.That(SingleInstance.TryAcquire(id, [], out var instance)).IsTrue();
        using (instance)
        {
            using var received = new Received();
            using var subscription = instance!.ObserveActivations().Subscribe(received);

            await Assert.That(await Task.Run(() => SingleInstance.TryAcquire(id, arguments, out _))).IsFalse();
            var activation = received.Take();

            await Assert.That(string.Join("|", activation.Arguments)).IsEqualTo(string.Join("|", arguments));
            await Assert.That(activation.WorkingDirectory).IsEqualTo(Environment.CurrentDirectory);
            await Assert.That(activation.ProcessId).IsEqualTo(Kernel32Api.GetCurrentProcessId());
            await Assert.That(instance.Name).Contains(id);
        }
    }

    /// <summary>Verifies a name of a file that is not valid Unicode, which Windows allows, stops neither the first nor a later start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAcquire_InvalidUnicode_IsReplacedAsync()
    {
        string[] arguments = ["a\uD800b.txt"];
        var id = CreateId();
        await Assert.That(SingleInstance.TryAcquire(id, arguments, out var instance)).IsTrue();
        using (instance)
        {
            using var received = new Received();
            using var subscription = instance!.ObserveActivations().Subscribe(received);

            await Assert.That(SingleInstance.TryAcquire(id, arguments, out _)).IsFalse();
            await Assert.That(received.Take().Arguments[0]).IsEqualTo("a\uFFFDb.txt");
        }
    }

    /// <summary>Verifies both scopes have their own instance, and the name is free after the disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAcquire_ScopesAndDisposal_KeepAndReleaseNamesAsync()
    {
        var id = CreateId();
        await Assert.That(SingleInstance.TryAcquire(id, [], SingleInstanceScope.Session, WaitTime, out var session)).IsTrue();
        await Assert.That(SingleInstance.TryAcquire(id, [], SingleInstanceScope.User, WaitTime, out var user)).IsTrue();
        await Assert.That(SingleInstance.TryAcquire(id, [], SingleInstanceScope.User, WaitTime, out var second)).IsFalse();
        await Assert.That(second).IsNull();
        var observer = new CoreInteropCoverageTests.RecordingObserver<InstanceActivation>();
        using var subscription = session!.ObserveActivations().Subscribe(observer);

        session.Dispose();
        session.Dispose();
        user!.Dispose();
        var late = new CoreInteropCoverageTests.RecordingObserver<InstanceActivation>();
        using var lateSubscription = session.ObserveActivations().Subscribe(late);

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(late.Completed).IsTrue();
        await Assert.That(SingleInstance.TryAcquire(id, [], SingleInstanceScope.Session, WaitTime, out var next)).IsTrue();
        next!.Dispose();
    }

    /// <summary>Verifies wrong arguments are refused before anything happens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAcquire_WrongArguments_AreRefusedAsync()
    {
        const int TooLong = 129;
        string?[] ids = [string.Empty, " ", @"a\b", "a/b", "a\nb", new('a', TooLong)];
        foreach (var id in ids)
        {
            await Assert.That(() => SingleInstance.TryAcquire(id!, [], out _)).ThrowsExactly<ArgumentException>();
        }

        const SingleInstanceScope unknownScope = (SingleInstanceScope)Two;
        var tooLong = TimeSpan.FromMilliseconds(int.MaxValue) + TimeSpan.FromSeconds(1);
        await Assert.That(static () => SingleInstance.TryAcquire(null!, [], out _)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => SingleInstance.TryAcquire("a", null!, out _)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => SingleInstance.TryAcquire("a", [null!], out _)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => SingleInstance.TryAcquire("a", [new string('a', InstanceMessage.MaximumLength)], out _)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => SingleInstance.TryAcquire("a", [], unknownScope, WaitTime, out _)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => SingleInstance.TryAcquire("a", [], SingleInstanceScope.User, TimeSpan.FromSeconds(-1), out _)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => SingleInstance.TryAcquire("a", [], SingleInstanceScope.User, tooLong, out _)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the pipe names of both scopes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateName_ContainsUserAndSessionAsync()
    {
        await Assert.That(InstancePipe.CreateName("Contoso.Editor", SingleInstanceScope.Session, "S-1-5-18", Three)).IsEqualTo("CP.SingleInstance.Contoso.Editor.S-1-5-18.3");
        await Assert.That(InstancePipe.CreateName("Contoso.Editor", SingleInstanceScope.User, "S-1-5-18", Three)).IsEqualTo("CP.SingleInstance.Contoso.Editor.S-1-5-18");
    }

    /// <summary>Verifies the user owns the pipe, and only this user has access to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_Security_AllowsOnlyTheUserAsync()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var security = Inspect(InstancePipe.TryCreate(CreateId(), user), static pipe => pipe.GetAccessControl());
        var rules = security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier));

        await Assert.That(security.GetOwner(typeof(SecurityIdentifier))).IsEqualTo(user);
        await Assert.That(rules.Count).IsEqualTo(One);
        var rule = (PipeAccessRule)rules[0]!;
        await Assert.That(rule.IdentityReference).IsEqualTo(user);
        await Assert.That(rule.PipeAccessRights).IsEqualTo(PipeAccessRights.FullControl);
        await Assert.That(rule.AccessControlType).IsEqualTo(AccessControlType.Allow);
    }

    /// <summary>Verifies the pipe is asynchronous, transmits bytes, has its buffers and exists only once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_Settings_ReachWindowsAsync()
    {
        const int InputBufferSize = 4096;
        const int OutputBufferSize = 64;
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var (isAsync, isConnected, mode, input, output) = Inspect(
            InstancePipe.TryCreate(name, user),
            static pipe => (pipe.IsAsync, pipe.IsConnected, pipe.TransmissionMode, pipe.InBufferSize, pipe.OutBufferSize));

        await Assert.That((isAsync, isConnected, mode)).IsEqualTo((true, false, PipeTransmissionMode.Byte));

        // Windows may round a size up.
        await Assert.That(input).IsGreaterThanOrEqualTo(InputBufferSize);
        await Assert.That(output).IsGreaterThanOrEqualTo(OutputBufferSize);
        await Assert.That(Inspect(InstancePipe.TryCreate(name, user), _ => InstancePipe.TryCreate(name, user))).IsNull();
    }

    /// <summary>Verifies the arguments go only to a pipe of the same user.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VerifyOwner_OtherUser_IsRefusedAsync()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        InstancePipe.VerifyOwner(new SecurityIdentifier(user.Value), user);

        await Assert.That(() => InstancePipe.VerifyOwner(new SecurityIdentifier(WellKnownSidType.WorldSid, null), user)).ThrowsExactly<UnauthorizedAccessException>();
        await Assert.That(() => InstancePipe.VerifyOwner(null, user)).ThrowsExactly<UnauthorizedAccessException>();
    }

    /// <summary>Verifies a client reads the owner of the pipe before it sends its arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryForward_PipeOfOtherUser_IsRefusedAsync()
    {
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var other = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        await Assert.That(SingleInstance.TryAcquire(name, [], user, CreateSettings(WaitTime), out var instance)).IsTrue();
        using (instance)
        {
            using var received = new Received();
            using var subscription = instance!.ObserveActivations().Subscribe(received);
            await Assert.That(() => InstanceClient.TryForward(name, InstanceMessage.Create(["secret"], "dir", One), other, static _ => true, CancellationToken.None))
                .ThrowsExactly<UnauthorizedAccessException>();

            await Assert.That(SingleInstance.TryAcquire(name, ["next"], user, CreateSettings(WaitTime), out _)).IsFalse();
            await Assert.That(received.Take().Arguments[0]).IsEqualTo("next");
        }
    }

    /// <summary>Verifies the pipe is for both directions, asynchronous, the first one of its name, and closed for other computers. Its name is the one that a client opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateRequest_Modes_RefuseRemoteClientsAsync()
    {
        const FILE_FLAGS_AND_ATTRIBUTES openMode =
            FILE_FLAGS_AND_ATTRIBUTES.PIPE_ACCESS_DUPLEX | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_OVERLAPPED | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_FIRST_PIPE_INSTANCE;
        using var identity = WindowsIdentity.GetCurrent();
        var request = InstancePipe.CreateRequest("CP.Tests", identity.User!);

        await Assert.That(request.Path).IsEqualTo(@"\\.\pipe\CP.Tests");
        await Assert.That(request.OpenMode).IsEqualTo(openMode);
        await Assert.That(request.PipeMode).IsEqualTo(NAMED_PIPE_MODE.PIPE_REJECT_REMOTE_CLIENTS);
        await Assert.That(InstancePipe.CreateRequest(@"CP\..\CP.Tests", identity.User!).Path).IsEqualTo(request.Path);
    }

    /// <summary>
    /// Verifies Windows knows that the pipe refuses clients of other computers. A test of Microsoft reads the option in the same way:
    /// https://learn.microsoft.com/windows-hardware/test/hlk/testref/e3bcbd3f-3e9c-484a-a587-3c081cb28f7a.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_Pipe_RefusesRemoteClientsAsync()
    {
        const uint RejectRemoteClients = 8;
        using var identity = WindowsIdentity.GetCurrent();
        var (flags, instances) = Inspect(InstancePipe.TryCreate(CreateId(), identity.User!), ReadInformation);

        await Assert.That(instances).IsEqualTo(1U);
        await Assert.That(flags & RejectRemoteClients).IsEqualTo(RejectRemoteClients);
    }

    /// <summary>Verifies Windows gets the modes of the request, and an error that has nothing to do with the name reaches the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_Request_ReachesWindowsAsync()
    {
        const int InvalidName = 123;
        using var identity = WindowsIdentity.GetCurrent();
        var request = InstancePipe.CreateRequest(CreateId(), identity.User!);
        var message = request with { PipeMode = request.PipeMode | NAMED_PIPE_MODE.PIPE_TYPE_MESSAGE };

        await Assert.That(Inspect(InstancePipe.TryCreate(message), static pipe => pipe.TransmissionMode)).IsEqualTo(PipeTransmissionMode.Message);
        var failure = await Assert.That(() => InstancePipe.TryCreate(request with { Path = "CP.Tests" })).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidName);
    }

    /// <summary>Verifies only the errors for an existing pipe lead to a connection.</summary>
    /// <param name="error">The Windows error of the creation.</param>
    /// <param name="isNameInUse">The expected answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(5, true)]
    [Arguments(231, true)]
    [Arguments(87, false)]
    public async Task IsNameInUse_OnlyForExistingPipesAsync(int error, bool isNameInUse) => await Assert.That(InstancePipe.IsNameInUse(error)).IsEqualTo(isNameInUse);

    /// <summary>Verifies which failures of a connection lead to another attempt.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsConnectionFailure_OnlyForLostConnectionsAsync()
    {
        Exception[] failures = [new IOException(), new TimeoutException(), new OperationCanceledException(), new ObjectDisposedException("pipe")];
        foreach (var failure in failures)
        {
            await Assert.That(InstanceClient.IsConnectionFailure(failure)).IsTrue();
        }

        await Assert.That(InstanceClient.IsConnectionFailure(new UnauthorizedAccessException())).IsFalse();
    }

    /// <summary>Verifies starts wait for the first observer in their order, and only the newest 100 are kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activations_WithoutObserver_WaitAsync()
    {
        var stream = new InstanceActivationStream();
        for (var index = 0; index <= MaximumWaiting; index++)
        {
            stream.Add(CreateActivation(index));
        }

        using (var received = new Received())
        {
            using (stream.Activations.Subscribe(received))
            {
                for (var index = 1; index <= MaximumWaiting; index++)
                {
                    await Assert.That(received.Take().ProcessId).IsEqualTo(index);
                }
            }

            stream.Add(CreateActivation(0));
            await Assert.That(received.IsEmpty).IsTrue();
        }

        using var next = new Received();
        using var subscription = stream.Activations.Subscribe(next);
        await Assert.That(next.Take().ProcessId).IsEqualTo(0);
        stream.Close();
        await Assert.That(next.HasCompleted).IsTrue();
    }

    /// <summary>Verifies the release of an old observer does not stop the delivery to a new one that came first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activations_OldObserverLeavesLate_KeepsNewOneAsync()
    {
        var stream = new InstanceActivationStream();
        using var old = new Received();
        using var next = new Received();
        var oldConnection = stream.Connect(old);
        using var connection = stream.Connect(next);

        oldConnection.Dispose();
        stream.Add(CreateActivation(One));

        await Assert.That(next.Take().ProcessId).IsEqualTo(One);
        await Assert.That(old.IsEmpty).IsTrue();
    }

    /// <summary>Verifies the end of a connection without a client does not throw, because it can run on a timer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Connection_WithoutClient_EndsQuietlyAsync()
    {
        var connection = EndWithoutClient();

        await Assert.That(connection.ReceiveAsync).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Verifies an observer that throws loses only its own subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activations_ThrowingObserver_EndsAloneAsync()
    {
        using var log = new RecordedLog();
        var stream = new InstanceActivationStream();
        var failure = new InvalidOperationException("observer");
        var throwing = new ThrowingObserver<InstanceActivation>(failure);
        using var received = new Received();
        using var throwingSubscription = stream.Activations.Subscribe(throwing);
        using var subscription = stream.Activations.Subscribe(received);

        stream.Add(CreateActivation(One));
        stream.Add(CreateActivation(Two));

        await Assert.That(received.Take().ProcessId).IsEqualTo(One);
        await Assert.That(received.Take().ProcessId).IsEqualTo(Two);
        await Assert.That(throwing.ValueCount).IsEqualTo(One);
        await Assert.That(throwing.Errors.Count).IsEqualTo(One);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(One);
    }

    /// <summary>Verifies a running instance that never answers ends the attempt after the timeout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAcquire_InstanceDoesNotAnswer_TimesOutAsync()
    {
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var settings = CreateSettings(TimeSpan.FromMilliseconds(FourHundred));

        await Assert.That(() =>
        {
            using var server = InstancePipe.TryCreate(name, user);
            return SingleInstance.TryAcquire(name, [], user, settings, out _);
        }).ThrowsExactly<TimeoutException>();
    }

    /// <summary>Verifies a start that meets another program or an ending instance tries again, and becomes the first instance then.</summary>
    /// <param name="answer">The bytes that the other end sends before it leaves.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(new byte[0])]
    [Arguments(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 })]
    [Arguments(new byte[] { 0x43, 0x53, 0x49, 0x31, 0, 0, 0, 0, 7 })]
    public async Task TryAcquire_InstanceLeaves_BecomesFirstAsync(byte[] answer)
    {
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var server = InstancePipe.TryCreate(name, user)!;
        var leave = Task.Run(() => AnswerAndLeave(server, answer));

        await Assert.That(SingleInstance.TryAcquire(name, [], user, CreateSettings(WaitTime), out var instance)).IsTrue();
        instance!.Dispose();
        await TaskTimeout.WithinAsync(leave, WaitTime);
    }

    /// <summary>Verifies wrong data of a client is logged, causes no activation, and does not stop the next start.</summary>
    /// <param name="data">The data after the greeting.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(new byte[0])]
    [Arguments(new byte[] { 1, 0 })]
    [Arguments(new byte[] { 0, 0, 0, 0 })]
    [Arguments(new byte[] { 1, 0, 0x10, 0 })]
    [Arguments(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF })]
    [Arguments(new byte[] { 9, 0, 0, 0, 1, 0, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF })]
    [Arguments(new byte[] { 9, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0 })]
    [Arguments(new byte[] { 10, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0 })]
    public async Task Accept_WrongData_IsRejectedAsync(byte[] data)
    {
        using var log = new RecordedLog();
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var settings = CreateSettings(WaitTime);
        await Assert.That(SingleInstance.TryAcquire(name, [], user, settings, out var instance)).IsTrue();
        using (instance)
        {
            using var received = new Received();
            using var subscription = instance!.ObserveActivations().Subscribe(received);
            using (var client = new Client(name))
            {
                client.Write(data);
            }

            await Assert.That(SingleInstance.TryAcquire(name, ["next"], user, settings, out _)).IsFalse();
            await Assert.That(received.Take().Arguments[0]).IsEqualTo("next");
            await Assert.That(received.IsEmpty).IsTrue();
        }

        await Assert.That(log.Entries.FindAll(static entry => entry is { EventId: RejectedEventId, Level: LogLevel.Warning }).Count).IsEqualTo(One);
    }

    /// <summary>Verifies a client that hangs is disconnected after the time limit, so the next start gets its answer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accept_ClientHangs_IsDisconnectedAsync()
    {
        using var log = new RecordedLog();
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var clock = new ManualTimeProvider();
        var settings = CreateSettings(WaitTime) with { Time = clock };
        await Assert.That(SingleInstance.TryAcquire(name, [], user, settings, out var instance)).IsTrue();
        using (instance)
        using (var client = new Client(name))
        {
            clock.Advance(settings.ConnectionTimeout);

            await Assert.That(await TaskTimeout.WithinAsync(Task.Run(client.Read), WaitTime)).IsEqualTo(-1);
            await Assert.That(SingleInstance.TryAcquire(name, ["next"], user, settings, out _)).IsFalse();
        }

        await Assert.That(log.Entries.FindAll(static entry => entry.EventId == RejectedEventId).Count).IsEqualTo(One);
    }

    /// <summary>Verifies a start is kept when its process hangs after the answer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accept_ClientHangsAfterAnswer_KeepsStartAsync()
    {
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var clock = new ManualTimeProvider();
        var settings = CreateSettings(WaitTime) with { Time = clock };
        await Assert.That(SingleInstance.TryAcquire(name, [], user, settings, out var instance)).IsTrue();
        using (instance)
        using (var client = new Client(name))
        {
            using var received = new Received();
            using var subscription = instance!.ObserveActivations().Subscribe(received);
            client.Write(InstanceMessage.Create(["first"], "dir", One));
            await Assert.That(received.Take().Arguments[0]).IsEqualTo("first");
            await Assert.That(await TaskTimeout.WithinAsync(Task.Run(client.Read), WaitTime)).IsEqualTo(InstanceMessage.Acknowledgement);
            clock.Advance(settings.ConnectionTimeout);

            await Assert.That(SingleInstance.TryAcquire(name, ["next"], user, settings, out _)).IsFalse();
            await Assert.That(received.Take().Arguments[0]).IsEqualTo("next");
        }
    }

    /// <summary>Verifies a client that connects and leaves before the first wait does not stop the pipe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accept_ClientLeftBeforeFirstWait_AcceptsNextStartAsync()
    {
        var name = CreateId();
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User!;
        var settings = CreateSettings(WaitTime);
        var pipe = InstancePipe.TryCreate(name, user)!;
        ConnectAndLeave(name);
        using var instance = new SingleInstance(name, pipe, settings);

        await Assert.That(SingleInstance.TryAcquire(name, ["next"], user, settings, out _)).IsFalse();
    }

    /// <summary>Verifies no operation starts after the end of a connection, and the end is safe when the pipe is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Connection_AfterEnd_StartsNothingAsync()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var connection = new InstanceConnection(CreateDisposedPipe(identity.User!));
        connection.Dispose();
        connection.Dispose();

        await Assert.That(connection.ReceiveAsync).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(connection.WaitForClientExitAsync).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Creates a new name.</summary>
    /// <returns>The name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string CreateId() => $"Tests.{Guid.NewGuid():N}";

    /// <summary>Creates a start.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The start.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static InstanceActivation CreateActivation(int processId) => new([], string.Empty, processId);

    /// <summary>Creates settings without a native call.</summary>
    /// <param name="timeout">How long a later start waits.</param>
    /// <returns>The settings.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SingleInstanceSettings CreateSettings(TimeSpan timeout) => new(timeout, WaitTime, TimeProvider.System, static _ => true);

    /// <summary>Reads something from a new pipe and closes it.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="pipe">The new pipe.</param>
    /// <param name="read">Reads from the pipe.</param>
    /// <returns>The result.</returns>
    private static T Inspect<T>(NamedPipeServerStream? pipe, Func<NamedPipeServerStream, T> read)
    {
        using (pipe)
        {
            return read(pipe!);
        }
    }

    /// <summary>Reads what Windows knows about a pipe.</summary>
    /// <param name="pipe">The pipe.</param>
    /// <returns>The flags and the largest number of instances.</returns>
    /// <exception cref="Win32Exception">Windows cannot read the pipe.</exception>
    private static (uint Flags, uint Instances) ReadInformation(NamedPipeServerStream pipe) =>
        NativeMethods.GetNamedPipeInfo(pipe.SafePipeHandle, out var flags, IntPtr.Zero, IntPtr.Zero, out var instances) ? (flags, instances) : throw new Win32Exception();

    /// <summary>Creates a pipe that does not exist any more.</summary>
    /// <param name="user">The user of this process.</param>
    /// <returns>The pipe.</returns>
    private static NamedPipeServerStream CreateDisposedPipe(SecurityIdentifier user)
    {
        var pipe = InstancePipe.TryCreate(CreateId(), user)!;
        pipe.Dispose();
        return pipe;
    }

    /// <summary>Ends a connection that never had a client.</summary>
    /// <returns>The connection.</returns>
    private static InstanceConnection EndWithoutClient()
    {
        using var pipe = new NamedPipeServerStream(CreateId());
        var connection = new InstanceConnection(pipe);
        connection.Dispose();
        return connection;
    }

    /// <summary>Connects to a pipe and leaves at once.</summary>
    /// <param name="name">The name of the pipe.</param>
    private static void ConnectAndLeave(string name)
    {
        using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        client.Connect(ConnectMilliseconds);
    }

    /// <summary>Acts as another program that has the name: it sends an answer, waits until the client reacts, and leaves.</summary>
    /// <param name="server">The pipe.</param>
    /// <param name="answer">The answer.</param>
    private static void AnswerAndLeave(NamedPipeServerStream server, byte[] answer)
    {
        using (server)
        {
            server.WaitForConnection();
            server.Write(answer, 0, answer.Length);
            if (answer.Length != 0)
            {
                _ = server.ReadByte();
            }
        }
    }

    /// <summary>The native functions of the tests.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Reads the properties of a pipe.</summary>
        /// <param name="pipe">The pipe.</param>
        /// <param name="flags">Receives the PIPE values.</param>
        /// <param name="outputBufferSize">Receives the size of the output buffer unless it is zero.</param>
        /// <param name="inputBufferSize">Receives the size of the input buffer unless it is zero.</param>
        /// <param name="maximumInstances">Receives the largest number of instances.</param>
        /// <returns><see langword="true" /> on success.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetNamedPipeInfo(SafePipeHandle pipe, out uint flags, IntPtr outputBufferSize, IntPtr inputBufferSize, out uint maximumInstances);
#else
        [LibraryImport("kernel32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetNamedPipeInfo(SafePipeHandle pipe, out uint flags, IntPtr outputBufferSize, IntPtr inputBufferSize, out uint maximumInstances);
#endif
    }

    /// <summary>A client that follows the messages only as far as a test wants.</summary>
    private sealed class Client : IDisposable
    {
        /// <summary>The pipe.</summary>
        private readonly NamedPipeClientStream _pipe;

        /// <summary>Initializes a new instance of the <see cref="Client"/> class, which connects and reads the greeting.</summary>
        /// <param name="name">The name of the pipe.</param>
        /// <exception cref="InvalidDataException">The greeting is wrong.</exception>
        internal Client(string name)
        {
            _pipe = new(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            _pipe.Connect(ConnectMilliseconds);
            using var reader = new BinaryReader(_pipe, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadInt32() != InstanceMessage.Signature || reader.ReadInt32() != Kernel32Api.GetCurrentProcessId())
            {
                throw new InvalidDataException();
            }
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _pipe.Dispose();

        /// <summary>Sends data.</summary>
        /// <param name="data">The data.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Write(byte[] data) => _pipe.Write(data, 0, data.Length);

        /// <summary>Reads one byte.</summary>
        /// <returns>The byte, or -1 when the connection has ended.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int Read() => _pipe.ReadByte();
    }

    /// <summary>Hands the starts from the notification thread to the test.</summary>
    private sealed class Received : IObserver<InstanceActivation>, IDisposable
    {
        /// <summary>The starts.</summary>
        private readonly BlockingCollection<InstanceActivation> _activations = new();

        /// <summary>Gets a value indicating whether no start waits.</summary>
        internal bool IsEmpty => _activations.Count == 0;

        /// <summary>Gets a value indicating whether the stream completed.</summary>
        internal bool HasCompleted { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnNext(InstanceActivation value) => _activations.Add(value);

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void OnError(Exception error) => _activations.CompleteAdding();

        /// <inheritdoc />
        public void OnCompleted() => HasCompleted = true;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _activations.Dispose();

        /// <summary>Waits for the next start.</summary>
        /// <returns>The start.</returns>
        /// <exception cref="TimeoutException">No start arrived.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal InstanceActivation Take() => _activations.TryTake(out var activation, WaitTime) ? activation : throw new TimeoutException();
    }
}
