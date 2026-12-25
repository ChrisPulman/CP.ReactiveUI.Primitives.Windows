// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if NETFRAMEWORK
using System.IO.Pipes;
#endif
using System.Text;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the program of a command starts, which is different on .NET Framework.</summary>
public sealed class ProcessCommandStartTests
{
    /// <summary>
    /// Verifies the first line of the input has no byte order mark when the encoding of the console has one. A process without a console keeps
    /// its encoding, because Windows refuses the change.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithInput_Utf8Console_SendsNoMarkAsync()
    {
        using var input = new ManualObservable<string>("one", emitInitial: true);
        ProcessResult result;
        var original = Console.InputEncoding;
        TrySetInputEncoding(Encoding.UTF8);
        try
        {
            // The brackets keep a mark visible. The reader of .NET removes one only at the start of the output.
            result = await Script("set /p line=& echo [!line!]").WithInput(input).RunAsync();
        }
        finally
        {
            TrySetInputEncoding(original);
        }

        await Assert.That(string.Join("|", result.Output)).IsEqualTo("[one]");
    }

    /// <summary>Verifies a file name can have quotation marks, and that a wrong one is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_QuotedFileName_RunsProgramAsync()
    {
        var result = await ProcessCommand.ForExecutable($" \"{ProcessTestChild.CommandInterpreter}\" ").WithArguments("/d", "/c", "exit 3").RunAsync();

        await Assert.That(result.ExitCode).IsEqualTo(Three);
        await Assert.That(static () => ProcessCommand.ForExecutable("\"missing").RunAsync()).ThrowsExactly<NativeWin32Exception>();
    }

    /// <summary>Verifies a changed variable leaves the other variables of this application as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithEnvironmentVariable_OneName_KeepsOtherVariablesAsync()
    {
        const string InheritedName = "CP_INHERITED";
        ProcessResult result;
        Environment.SetEnvironmentVariable(InheritedName, "a=b");
        try
        {
            result = await Script("echo [%CP_INHERITED%][%CP_ADDED%]").WithEnvironmentVariable("CP_ADDED", "c").RunAsync();
        }
        finally
        {
            Environment.SetEnvironmentVariable(InheritedName, null);
        }

        await Assert.That(string.Join("|", result.Output)).IsEqualTo("[a=b][c]");
    }

#if NETFRAMEWORK
    /// <summary>Verifies the command line is the one of .NET: the file name has quotation marks once, and nothing follows it without arguments.</summary>
    /// <param name="fileName">The program.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="expected">The expected command line without the null character at its end.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a b.exe", "", "\"a b.exe\"")]
    [Arguments(" \"a b.exe\" ", "/c \"d e\"", "\"a b.exe\" /c \"d e\"")]
    public async Task CreateCommandLine_Values_MatchesDotNetAsync(string fileName, string arguments, string expected) =>
        await Assert.That(ProcessCommandLauncher.CreateCommandLine(new(fileName, arguments))).IsEqualTo($"{expected}\0");

    /// <summary>Verifies the program does not keep a pipe open that belongs to another part of this application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_InheritableHandle_DoesNotReachProgramAsync()
    {
        using var input = new ManualObservable<string>();
        using var pipe = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
        StreamRecorder<ProcessMessage> recorder = new();
        using var run = Script("echo one& set /p line=").WithInput(input).Observe().Subscribe(recorder);
        pipe.DisposeLocalCopyOfClientHandle();

        // The pipe ends when no process can write to it.
        var end = await TaskTimeout.WithinAsync(Task.Run(pipe.ReadByte), TimeSpan.FromSeconds(Sixty));

        await Assert.That(end).IsEqualTo(-One);
        await Assert.That(recorder.HasEnded).IsFalse();
    }

    /// <summary>Verifies a program never runs when its process cannot be opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_ProcessCannotBeOpened_EndsProcessAsync()
    {
        var failure = new InvalidOperationException("open");
        Process? process = null;
        ProcessCommandOptions options = new(ProcessTestChild.CommandInterpreter) { CommandLine = "/d /c exit 3" };
        var error = await Assert.That(() => ProcessCommandLauncher.Start(options, processId =>
        {
            process = ProcessCommandLauncher.Open(processId);
            throw failure;
        })).ThrowsExactly<InvalidOperationException>();
        using (process)
        {
            await Assert.That(error).IsSameReferenceAs(failure);
            await Assert.That(process!.WaitForExit((int)TimeSpan.FromSeconds(Sixty).TotalMilliseconds)).IsTrue();
            await Assert.That(process.ExitCode).IsEqualTo(ProcessTermination.ExitCode);
        }
    }
#endif

    /// <summary>Describes a script of the command interpreter, which can read a variable that the same line changes.</summary>
    /// <param name="script">The script, which has no quotation marks.</param>
    /// <returns>The command.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ProcessCommand Script(string script) =>
        ProcessCommand.ForExecutable(ProcessTestChild.CommandInterpreter).WithArguments("/v:on", "/d", "/c", script);

    /// <summary>Changes the encoding of the console input when this process has a console.</summary>
    /// <param name="encoding">The encoding.</param>
    private static void TrySetInputEncoding(Encoding encoding)
    {
        try
        {
            Console.InputEncoding = encoding;
        }
        catch (IOException exception)
        {
            TestLogging.Write("The process has no console: {0}", exception.Message);
        }
    }
}
