// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Security.Principal;
using Windows.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Keeps one instance of an application running and gives it the arguments of later starts.</summary>
/// <remarks>
/// Call <c>TryAcquire</c> at the start of <c>Main</c>, before the first window. It works in every process and needs no message loop.
/// The running instance gets data from every process of the same user on this computer, also from one with fewer rights. So treat an
/// <see cref="InstanceActivation" /> as untrusted input. An application that restarts itself, for example as an administrator, must
/// dispose this object first. Otherwise the new process only forwards its arguments and ends.
/// </remarks>
[DebuggerDisplay("SingleInstance: {Name}")]
public sealed class SingleInstance : IDisposable
{
    /// <summary>The longest name of an application, in characters.</summary>
    private const int MaximumIdLength = 128;

    /// <summary>The time between two attempts, in milliseconds.</summary>
    private const int RetryMilliseconds = 50;

    /// <summary>The logger for later starts that failed.</summary>
    private static readonly HostLogger Log = new(typeof(SingleInstance));

    /// <summary>How long the short overload waits for the answer of the running instance.</summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How long the running instance waits for one later start, so that a process that hangs does not block the others.</summary>
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The pipe, which holds the name until it is disposed.</summary>
    private readonly NamedPipeServerStream _pipe;

    /// <summary>The times.</summary>
    private readonly SingleInstanceSettings _settings;

    /// <summary>The later starts.</summary>
    private readonly InstanceActivationStream _activations = new();

    /// <summary>Whether this object is disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="SingleInstance" /> class and accepts later starts.</summary>
    /// <param name="name">The name of the pipe.</param>
    /// <param name="pipe">The new pipe, which this object owns.</param>
    /// <param name="settings">The times.</param>
    internal SingleInstance(string name, NamedPipeServerStream pipe, SingleInstanceSettings settings)
    {
        Name = name;
        _pipe = pipe;
        _settings = settings;
        _ = InstancePipe.DisconnectEarlyClient(pipe);
        _ = AcceptAsync();
    }

    /// <summary>Gets the name of the pipe.</summary>
    internal string Name { get; }

    /// <summary>Becomes the first instance in the current session, or forwards the arguments to the instance that runs already.</summary>
    /// <param name="applicationId">
    /// A stable name of the application, for example "Contoso.Editor". It has at most 128 characters and no slash or backslash. Upper and
    /// lower case are the same.
    /// </param>
    /// <param name="arguments">The arguments of this start.</param>
    /// <param name="instance">The first instance, which keeps the name until it is disposed; <see langword="null" /> when the arguments were forwarded.</param>
    /// <returns><see langword="true" /> when this process is the first instance; <see langword="false" /> when another instance took the arguments and this process can end.</returns>
    /// <exception cref="ArgumentNullException">The name or the list of arguments is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The name is not allowed, an argument is <see langword="null" />, or the arguments are longer than one MiB.</exception>
    /// <exception cref="TimeoutException">The running instance did not answer in time.</exception>
    /// <exception cref="UnauthorizedAccessException">Another user holds the name.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot create the pipe.</exception>
    /// <remarks>It waits up to ten seconds for the answer of the running instance.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryAcquire(string applicationId, IReadOnlyList<string> arguments, [NotNullWhen(true)] out SingleInstance? instance) =>
        TryAcquire(applicationId, arguments, SingleInstanceScope.Session, DefaultTimeout, out instance);

    /// <summary>Becomes the first instance in the scope, or forwards the arguments to the instance that runs already.</summary>
    /// <param name="applicationId">
    /// A stable name of the application, for example "Contoso.Editor". It has at most 128 characters and no slash or backslash. Upper and
    /// lower case are the same.
    /// </param>
    /// <param name="arguments">The arguments of this start.</param>
    /// <param name="scope">Which starts share one instance.</param>
    /// <param name="timeout">How long to wait for the answer of the running instance. The short overload uses ten seconds.</param>
    /// <param name="instance">The first instance, which keeps the name until it is disposed; <see langword="null" /> when the arguments were forwarded.</param>
    /// <returns><see langword="true" /> when this process is the first instance; <see langword="false" /> when another instance took the arguments and this process can end.</returns>
    /// <exception cref="ArgumentNullException">The name or the list of arguments is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The name is not allowed, an argument is <see langword="null" />, or the arguments are longer than one MiB.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The scope is unknown, or the timeout is negative or longer than 24 days.</exception>
    /// <exception cref="TimeoutException">The running instance did not answer in time.</exception>
    /// <exception cref="UnauthorizedAccessException">Another user holds the name.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot create the pipe.</exception>
    public static bool TryAcquire(
        string applicationId,
        IReadOnlyList<string> arguments,
        SingleInstanceScope scope,
        TimeSpan timeout,
        [NotNullWhen(true)] out SingleInstance? instance)
    {
        ValidateId(applicationId);
        Throw.IfNull(arguments, nameof(arguments));
        if (timeout < TimeSpan.Zero || timeout.TotalMilliseconds > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "The timeout is negative or too long.");
        }

        using var identity = WindowsIdentity.GetCurrent();
        using var process = Process.GetCurrentProcess();
        var user = identity.User!;
        var name = InstancePipe.CreateName(applicationId, scope, user.Value, process.SessionId);
        SingleInstanceSettings settings = new(timeout, ConnectionTimeout, TimeProvider.System, AllowForeground);
        return TryAcquire(name, arguments, user, settings, out instance);
    }

    /// <summary>Observes the later starts of the application, in the order in which they arrive.</summary>
    /// <returns>
    /// A shared stream without a first value. Up to 100 starts wait until somebody observes them. The values arrive one after another on
    /// a thread pool thread. The stream completes when this object is disposed.
    /// </returns>
    /// <remarks>
    /// The later start allows this process to come to the front when the user just started it. So an observer can show the main window
    /// and activate it.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<InstanceActivation> ObserveActivations() => _activations.Activations;

    /// <summary>Releases the name and completes <see cref="ObserveActivations" />. Starts that nobody received are dropped.</summary>
    public void Dispose()
    {
        Volatile.Write(ref _isDisposed, true);
        _pipe.Dispose();
        _activations.Close();
    }

    /// <summary>Becomes the first instance, or forwards the arguments.</summary>
    /// <param name="name">The name of the pipe.</param>
    /// <param name="arguments">The arguments of this start.</param>
    /// <param name="user">The user of this process.</param>
    /// <param name="settings">The times and the native call.</param>
    /// <param name="instance">The first instance, or <see langword="null" />.</param>
    /// <returns><see langword="true" /> when this process is the first instance.</returns>
    /// <exception cref="TimeoutException">The running instance did not answer in time.</exception>
    internal static bool TryAcquire(
        string name,
        IReadOnlyList<string> arguments,
        SecurityIdentifier user,
        SingleInstanceSettings settings,
        [NotNullWhen(true)] out SingleInstance? instance)
    {
        var message = InstanceMessage.Create(arguments, Environment.CurrentDirectory, Kernel32Api.GetCurrentProcessId());
        using var limit = new CancellationTokenSource(settings.Timeout);
        do
        {
            if (InstancePipe.TryCreate(name, user) is { } pipe)
            {
                instance = new(name, pipe, settings);
                return true;
            }

            if (InstanceClient.TryForward(name, message, user, settings.AllowForeground, limit.Token))
            {
                instance = null;
                return false;
            }
        }
        while (!limit.Token.WaitHandle.WaitOne(RetryMilliseconds));

        throw new TimeoutException("The running instance of the application did not answer in time.");
    }

    /// <summary>Checks the name of an application.</summary>
    /// <param name="applicationId">The name.</param>
    /// <exception cref="ArgumentException">The name is not allowed.</exception>
    private static void ValidateId(string applicationId)
    {
        Throw.IfNullOrWhiteSpace(applicationId, nameof(applicationId));
        if (applicationId.Length > MaximumIdLength
            || Array.Exists(applicationId.ToCharArray(), static character => character is '\\' or '/' || char.IsControl(character)))
        {
            throw new ArgumentException("The name has more than 128 characters, a slash, a backslash or a control character.", nameof(applicationId));
        }
    }

    /// <summary>Allows a process to bring its windows to the front.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns><see langword="true" /> on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool AllowForeground(uint processId) => PInvoke.AllowSetForegroundWindow(processId);

    /// <summary>Accepts later starts, one after another, until this object is disposed.</summary>
    /// <returns>A task that ends after the disposal.</returns>
    private async Task AcceptAsync()
    {
        var isActive = true;
        while (isActive)
        {
            isActive = await TryAcceptNextAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Waits for the next later start.</summary>
    /// <returns><see langword="false" /> when this object is disposed.</returns>
    private async Task<bool> TryAcceptNextAsync()
    {
        try
        {
            await _pipe.WaitForConnectionAsync().ConfigureAwait(false);
            using var connection = new InstanceConnection(_pipe);
            var limit = _settings.Time.CreateTimer(
                static state => ((InstanceConnection)state!).Dispose(),
                connection,
                _settings.ConnectionTimeout,
                Timeout.InfiniteTimeSpan);
            await using (limit.ConfigureAwait(false))
            {
                _activations.Add(await connection.ReceiveAsync().ConfigureAwait(false));
                await connection.WaitForClientExitAsync().ConfigureAwait(false);
            }

            return true;
        }
        catch (Exception exception) when (!Volatile.Read(ref _isDisposed))
        {
            Log.InstanceStartRejected(exception);

            // A process that connects again and again must not use much processor time.
            await Task.Delay(RetryMilliseconds).ConfigureAwait(false);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
