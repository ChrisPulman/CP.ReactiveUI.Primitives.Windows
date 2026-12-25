// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
#nullable enable
using System.Globalization;
using System.IO.Pipes;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// Starts the program of a command on .NET Framework. The class of .NET Framework writes the byte order mark of the console encoding to the standard
/// input of each program that it starts. Nobody can prevent that without a change of the console of this application. This class writes nothing.
/// </summary>
internal static class ProcessCommandLauncher
{
    /// <summary>The size of the buffers of the readers, which is the one of .NET Framework.</summary>
    private const int BufferSize = 4096;

    /// <summary>The program has no window and does not run before its process object is ready.</summary>
    private const PROCESS_CREATION_FLAGS CreationFlags =
        PROCESS_CREATION_FLAGS.CREATE_NO_WINDOW
        | PROCESS_CREATION_FLAGS.CREATE_SUSPENDED
        | PROCESS_CREATION_FLAGS.CREATE_UNICODE_ENVIRONMENT
        | PROCESS_CREATION_FLAGS.EXTENDED_STARTUPINFO_PRESENT;

    /// <summary>Starts a program whose three streams are pipes. It inherits no other handle of this application.</summary>
    /// <param name="options">The command.</param>
    /// <param name="open">Opens the process by its identifier, before the program runs.</param>
    /// <returns>The process and its pipes.</returns>
    /// <exception cref="Win32Exception">The program cannot start.</exception>
    internal static ProcessCommandStart Start(ProcessCommandOptions options, Func<int, Process> open)
    {
        AnonymousPipeServerStream input = new(PipeDirection.Out);
        AnonymousPipeServerStream output = new(PipeDirection.In);
        AnonymousPipeServerStream errors = new(PipeDirection.In);
        try
        {
            var inputEncoding = options.Encoding ?? Console.InputEncoding;
            StreamReader outputReader = new(output, options.Encoding ?? Console.OutputEncoding, detectEncodingFromByteOrderMarks: true, BufferSize);
            StreamReader errorReader = new(errors, options.Encoding ?? Console.OutputEncoding, detectEncodingFromByteOrderMarks: true, BufferSize);
            var program = Create(options, [input, output, errors]);
            return new(Run(program, open), input, inputEncoding, outputReader, errorReader);
        }
        catch
        {
            input.Dispose();
            output.Dispose();
            errors.Dispose();
            throw;
        }
    }

    /// <summary>Opens a process.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The process. It keeps an open handle, so it can report the exit code of a program that ends at once.</returns>
    internal static Process Open(int processId)
    {
        var process = Process.GetProcessById(processId);
        _ = process.SafeHandle;
        return process;
    }

    /// <summary>Joins the program and its arguments as .NET does.</summary>
    /// <param name="info">The description of the process.</param>
    /// <returns>The command line with the null character that ends a native text.</returns>
    internal static string CreateCommandLine(ProcessStartInfo info)
    {
        var fileName = info.FileName.Trim();
        var quotationMark = fileName[0] == '"' && fileName[fileName.Length - 1] == '"' ? string.Empty : "\"";
        var arguments = info.Arguments.Length == 0 ? "\0" : $" {info.Arguments}\0";
        return string.Concat(quotationMark, fileName, quotationMark, arguments);
    }

    /// <summary>Lets the program run, or ends it when its process cannot be opened.</summary>
    /// <param name="program">The handles of the program, which this method closes.</param>
    /// <param name="open">Opens the process by its identifier.</param>
    /// <returns>The process.</returns>
    /// <exception cref="Win32Exception">The program cannot run.</exception>
    private static Process Run(PROCESS_INFORMATION program, Func<int, Process> open)
    {
        using SafeProcessHandle handle = new(program.hProcess, ownsHandle: true);
        using SafeWaitHandle thread = new(program.hThread, ownsHandle: true);
        try
        {
            var process = open(unchecked((int)program.dwProcessId));
            ThrowIfFailed(PInvoke.ResumeThread(thread) != uint.MaxValue);
            return process;
        }
        catch
        {
            ProcessTermination.End(handle);
            throw;
        }
    }

    /// <summary>Creates the process, whose program does not run yet, and closes the ends of the pipes that belong to it.</summary>
    /// <param name="options">The command.</param>
    /// <param name="pipes">The standard input, output and error.</param>
    /// <returns>The handles of the process, which the caller closes.</returns>
    /// <exception cref="Win32Exception">The program cannot start.</exception>
    private static PROCESS_INFORMATION Create(ProcessCommandOptions options, AnonymousPipeServerStream[] pipes)
    {
        var info = options.CreateStartInfo();
        var commandLine = CreateCommandLine(info).ToCharArray();
        var variables = options.Variables.Length == 0 ? null : CreateEnvironment(info);
        try
        {
            // Another start of this application can inherit the pipes from this line until they are closed.
            return Create(Array.ConvertAll(pipes, AllowInheritance), commandLine, variables, options.WorkingDirectory);
        }
        finally
        {
            Array.ForEach(pipes, static pipe => pipe.DisposeLocalCopyOfClientHandle());
        }
    }

    /// <summary>Creates the process.</summary>
    /// <param name="handles">The standard input, output and error of the program, which are the only handles that it inherits.</param>
    /// <param name="commandLine">The command line, which Windows can change.</param>
    /// <param name="variables">The environment, or <see langword="null"/> for the one of this application.</param>
    /// <param name="workingDirectory">The working directory, or <see langword="null"/> for the one of this application.</param>
    /// <returns>The handles of the process.</returns>
    /// <exception cref="Win32Exception">The program cannot start.</exception>
    private static unsafe PROCESS_INFORMATION Create(HANDLE[] handles, char[] commandLine, string? variables, string? workingDirectory)
    {
        STARTUPINFOEXW startup = default;
        startup.StartupInfo.cb = (uint)sizeof(STARTUPINFOEXW);
        startup.StartupInfo.dwFlags = STARTUPINFOW_FLAGS.STARTF_USESTDHANDLES;
        startup.StartupInfo.hStdInput = handles[0];
        startup.StartupInfo.hStdOutput = handles[1];
        startup.StartupInfo.hStdError = handles[handles.Length - 1];
        PROCESS_INFORMATION program;
        nuint size = 0;

        // This call only gives the size of the list.
        _ = PInvoke.InitializeProcThreadAttributeList(default, 1, 0, &size);
        fixed (byte* attributes = new byte[(int)size].AsSpan())
        {
            startup.lpAttributeList = new(attributes);
            ThrowIfFailed(PInvoke.InitializeProcThreadAttributeList(startup.lpAttributeList, 1, 0, &size));

            // The three handles of the structure follow each other, so they are the array that Windows asks for.
            ThrowIfFailed(PInvoke.UpdateProcThreadAttribute(
                startup.lpAttributeList,
                0,
                PInvoke.PROC_THREAD_ATTRIBUTE_HANDLE_LIST,
                &startup.StartupInfo.hStdInput,
                (nuint)(handles.Length * sizeof(HANDLE)),
                null,
                null));
            fixed (char* line = commandLine.AsSpan(), environment = variables.AsSpan(), directory = workingDirectory.AsSpan())
            {
                var isCreated = PInvoke.CreateProcess(null, line, null, null, true, CreationFlags, environment, directory, (STARTUPINFOW*)&startup, &program);
                PInvoke.DeleteProcThreadAttributeList(startup.lpAttributeList);
                ThrowIfFailed(isCreated);
            }
        }

        return program;
    }

    /// <summary>Lets the program inherit its end of a pipe.</summary>
    /// <param name="pipe">The pipe.</param>
    /// <returns>The end of the program, which the pipe keeps open.</returns>
    /// <exception cref="Win32Exception">Windows refused the change.</exception>
    private static HANDLE AllowInheritance(AnonymousPipeServerStream pipe)
    {
        ThrowIfFailed(PInvoke.SetHandleInformation(pipe.ClientSafePipeHandle, (uint)HANDLE_FLAGS.HANDLE_FLAG_INHERIT, HANDLE_FLAGS.HANDLE_FLAG_INHERIT));
        return new(new IntPtr(long.Parse(pipe.GetClientHandleAsString(), CultureInfo.InvariantCulture)));
    }

    /// <summary>Joins the environment variables in the order that Windows asks for.</summary>
    /// <param name="info">The description of the process.</param>
    /// <returns>The variables. A null character ends each of them and the whole text.</returns>
    private static string CreateEnvironment(ProcessStartInfo info)
    {
        SortedDictionary<string, string> variables = new(StringComparer.OrdinalIgnoreCase);
        foreach (var variable in info.Environment)
        {
            variables[variable.Key] = variable.Value;
        }

        StringBuilder block = new();
        foreach (var variable in variables)
        {
            _ = block.Append(variable.Key).Append('=').Append(variable.Value).Append('\0');
        }

        return block.Append('\0').ToString();
    }

    /// <summary>Throws the exception of the last native function when it failed.</summary>
    /// <param name="isSuccess">Whether the function succeeded.</param>
    /// <exception cref="Win32Exception">The function failed.</exception>
    private static void ThrowIfFailed(bool isSuccess)
    {
        if (!isSuccess)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
#endif
