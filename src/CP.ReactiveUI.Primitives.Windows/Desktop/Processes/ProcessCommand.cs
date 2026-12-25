// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// An immutable description of a program to run without a window. Each <c>With</c> method returns a changed copy. Nothing starts before
/// <see cref="Observe()"/> has a subscriber or <see cref="RunAsync()"/> is called.
/// </summary>
/// <remarks>
/// <para>
/// The program ends together with the processes that it started when you dispose the subscription, cancel the task, or when this application
/// ends, also after a crash. After a normal end, the processes that it left running go on. A process that the program starts in its very first
/// moments can escape, because the program joins a <see cref="ProcessJob"/> only after its start.
/// </para>
/// <para>
/// On .NET Framework, the program inherits its three pipes and no other handle of this application.
/// </para>
/// <para>
/// Batch files and <c>cmd.exe</c> do not follow the usual rules for quoted arguments. Never pass text that you do not trust to a <c>.bat</c> or
/// <c>.cmd</c> file, because it can run other commands.
/// </para>
/// </remarks>
[DebuggerDisplay("{FileName} {_options.CommandLine}")]
public sealed class ProcessCommand
{
    /// <summary>The values.</summary>
    private readonly ProcessCommandOptions _options;

    /// <summary>Initializes a new instance of the <see cref="ProcessCommand"/> class.</summary>
    /// <param name="options">The values.</param>
    private ProcessCommand(ProcessCommandOptions options)
    {
        _options = options;
        Arguments = Array.AsReadOnly(options.Arguments);
    }

    /// <summary>Gets the program.</summary>
    public string FileName => _options.FileName;

    /// <summary>Gets the arguments.</summary>
    public IReadOnlyList<string> Arguments { get; }

    /// <summary>Describes a program without arguments.</summary>
    /// <param name="fileName">
    /// The path of the program, or a name that Windows finds. Windows searches the folder of this application and the current folder before the
    /// search path, so pass a full path when you know it.
    /// </param>
    /// <returns>The command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fileName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="fileName"/> is empty, has only white space, or contains a null character.</exception>
    public static ProcessCommand ForExecutable(string fileName)
    {
        Throw.IfNullOrWhiteSpace(fileName, nameof(fileName));
        ShellPath.ThrowIfCut(fileName, nameof(fileName));
        return new(new ProcessCommandOptions(fileName));
    }

    /// <summary>Replaces the arguments.</summary>
    /// <param name="arguments">The arguments. Each value arrives as one argument, also with spaces and quotation marks.</param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="arguments"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is <see langword="null"/> or contains a null character.</exception>
    public ProcessCommand WithArguments(params string[] arguments)
    {
        var commandLine = CommandLineArguments.Join(arguments);
        ShellPath.ThrowIfCut(commandLine, nameof(arguments));
        return new(_options with { Arguments = [.. arguments], CommandLine = commandLine });
    }

    /// <summary>Sets the working directory.</summary>
    /// <param name="workingDirectory">The directory. The default is the current directory of this application.</param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workingDirectory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="workingDirectory"/> is empty, has only white space, or contains a null character.</exception>
    public ProcessCommand WithWorkingDirectory(string workingDirectory)
    {
        Throw.IfNullOrWhiteSpace(workingDirectory, nameof(workingDirectory));
        ShellPath.ThrowIfCut(workingDirectory, nameof(workingDirectory));
        return new(_options with { WorkingDirectory = workingDirectory });
    }

    /// <summary>Sets or removes an environment variable of the program. The other variables come from this application.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value, or <see langword="null"/> to remove the variable.</param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty or contains an equals sign, or one of the texts contains a null character.
    /// </exception>
    public ProcessCommand WithEnvironmentVariable(string name, string? value)
    {
        Throw.IfNullOrEmpty(name, nameof(name));
        ShellPath.ThrowIfCut(name, nameof(name));
        ShellPath.ThrowIfCut(value, nameof(value));
        if (name.AsSpan().IndexOf('=') >= 0)
        {
            throw new ArgumentException("The name of a variable cannot contain an equals sign.", nameof(name));
        }

        return new(_options with { Variables = [.. _options.Variables, (name, value)] });
    }

    /// <summary>Sets the encoding of the standard input, output and error.</summary>
    /// <param name="encoding">The encoding. The default is the one of the console.</param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="encoding"/> is <see langword="null"/>.</exception>
    public ProcessCommand WithEncoding(Encoding encoding)
    {
        Throw.IfNull(encoding, nameof(encoding));
        return new(_options with { Encoding = encoding });
    }

    /// <summary>
    /// Writes lines to the standard input and closes it when the stream completes. Without this method the input is closed at once, so a program
    /// that asks a question does not wait for ever.
    /// </summary>
    /// <param name="lines">
    /// The lines. Each run subscribes to them. An error of this stream ends the program and the run. Lines that the program does not read yet
    /// stay in memory, and lines that it never reads are ignored.
    /// </param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> is <see langword="null"/>.</exception>
    /// <remarks>The program gets no byte order mark before the first line, also when the encoding has one.</remarks>
    public ProcessCommand WithInput(IObservable<string> lines)
    {
        Throw.IfNull(lines, nameof(lines));
        return new(_options with { Input = lines });
    }

    /// <summary>
    /// Limits the resources of the program and of the processes that it starts. Processes that a finished program left running keep the limits.
    /// </summary>
    /// <param name="limits">The limits. <see cref="ProcessJobLimits.KillOnDispose"/> only decides what happens when this application ends.</param>
    /// <returns>The changed command.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="limits"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero, negative or too large.</exception>
    public ProcessCommand WithLimits(ProcessJobLimits limits)
    {
        Throw.IfNull(limits, nameof(limits));
        limits.Check();
        return new(_options with { Limits = limits });
    }

    /// <summary>Runs the program for each subscription, and reports its start, its lines and its end.</summary>
    /// <returns>
    /// A stream that completes after <see cref="ProcessMessageKind.Exited"/>. An exit code other than zero is not an error. The stream ends with
    /// <see cref="Win32Exception"/> when the program cannot start, for example because its file does not exist.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Subscribe starts the program and reports <see cref="ProcessMessageKind.Started"/> before it returns. The other messages arrive on background
    /// threads, one after another. The order between lines of the output and lines of the errors is not exact. A slow observer slows the program
    /// down, because its pipe fills.
    /// </para>
    /// <para>
    /// The run ends when the program ended and all its lines arrived. A program that it left running can keep the pipes open, so the run also ends
    /// five seconds after the exit when no line came in this time. On .NET Framework, a program that this application starts at the same moment,
    /// but not with a <see cref="ProcessCommand"/>, can keep them open too.
    /// </para>
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<ProcessMessage> Observe() => Observe(ProcessCommandSettings.Default);

    /// <summary>Runs the program and collects its lines. Nothing cancels the run.</summary>
    /// <returns>The outcome, also for an exit code that means an error.</returns>
    /// <exception cref="Win32Exception">The program cannot start, for example because its file does not exist.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<ProcessResult> RunAsync() => RunAsync(CancellationToken.None);

    /// <summary>Runs the program and collects its lines.</summary>
    /// <param name="cancellationToken">A token that ends the program and the processes that it started.</param>
    /// <returns>The outcome, also for an exit code that means an error.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled. A token that was cancelled before the call starts nothing.</exception>
    /// <exception cref="Win32Exception">The program cannot start, for example because its file does not exist.</exception>
    public async Task<ProcessResult> RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ProcessResultCollector collector = new(cancellationToken);
        using var run = Observe().Subscribe(collector);
        Action<object?> cancel = static state => ((ProcessResultCollector)state!).Cancel();
#if NETFRAMEWORK
        using var cancellation = cancellationToken.Register(cancel, collector);
#else
        await using var cancellation = cancellationToken.UnsafeRegister(cancel, collector).ConfigureAwait(false);
#endif
        return await collector.Result.ConfigureAwait(false);
    }

    /// <summary>Runs the program for each subscription.</summary>
    /// <param name="settings">The surroundings.</param>
    /// <returns>The stream.</returns>
    internal IObservable<ProcessMessage> Observe(ProcessCommandSettings settings)
    {
        var options = _options;
        return ReactiveSignal.Create<ProcessMessage>(observer => ProcessCommandRun.Start(options, settings, observer));
    }
}
