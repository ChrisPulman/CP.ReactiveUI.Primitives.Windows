// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Text;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the console for an application with windows. No test opens a real console window.</summary>
public sealed class ConsoleWindowTests
{
    /// <summary>The code page of the western European console.</summary>
    private const uint WesternEuropean = 850;

    /// <summary>The code page ASCII, for which the provider of code pages has no table.</summary>
    private const uint Ascii = 20_127;

    /// <summary>The code page UTF-8.</summary>
    private const uint Utf8 = 65_001;

    /// <summary>The Windows error of a refused call.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The letter that code page 850 stores as 0x84.</summary>
    private const string Umlaut = "\u00E4";

    /// <summary>The byte of the letter in code page 850.</summary>
    private const byte UmlautByte = 0x84;

    /// <summary>The text for the standard error output.</summary>
    private const string ErrorText = "error";

    /// <summary>The title of the window.</summary>
    private const string WindowTitle = "CP.ReactiveUI.Primitives.Windows test";

    /// <summary>Verifies the real console of the parent, which exists or not, depending on how the tests were started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttachToParent_RealProcess_ReturnsConsoleOnlyOnSuccessAsync()
    {
        var previous = Console.Out;
        var isAttached = ConsoleWindow.TryAttachToParent(out var console);
        console?.Dispose();
        await Assert.That(console is not null).IsEqualTo(isAttached);
        await Assert.That(Console.Out).IsSameReferenceAs(previous);
    }

    /// <summary>Verifies a missing title is refused before a window opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_WithoutTitle_IsRefusedAsync() => await Assert.That(static () => ConsoleWindow.Create(null!)).ThrowsExactly<ArgumentNullException>();

    /// <summary>Verifies text and input use the console with its code pages until the connection is disposed, which happens once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttachToParent_Console_ConnectsTextUntilDisposedAsync()
    {
        var previous = ConsoleText.Capture();
        using var api = new FakeApi(UmlautByte, (byte)'\r', (byte)'\n');
        var connector = new ConsoleConnector(api);

        await Assert.That(connector.TryAttachToParent(out var console)).IsTrue();
        Write(Umlaut, ErrorText);
        var line = Console.ReadLine();
        var kept = ConsoleText.Capture();
        console!.Dispose();
        console.Dispose();

        await Assert.That(api.Output.ToArray()).IsEquivalentTo([UmlautByte]);
        await Assert.That(Encoding.ASCII.GetString(api.Error.ToArray())).IsEqualTo(ErrorText);
        await Assert.That(line).IsEqualTo(Umlaut);
        await Assert.That(ConsoleText.Capture()).IsEqualTo(previous);
        await Assert.That(api.Calls).IsEqualTo("attach input output error free");
        await Assert.That(api.Output.CanWrite).IsFalse();
        await Assert.That(() => kept.Input.ReadLine()).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => kept.Output.Write(ErrorText)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => kept.Error.Write(ErrorText)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Verifies a process without a console of its parent keeps its objects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttachToParent_WithoutConsole_ReturnsFalseAsync()
    {
        var previous = ConsoleText.Capture();
        using var api = new FakeApi { IsRefusing = true };

        await Assert.That(new ConsoleConnector(api).TryAttachToParent(out var console)).IsFalse();
        await Assert.That(console).IsNull();
        await Assert.That(ConsoleText.Capture()).IsEqualTo(previous);
        await Assert.That(api.Calls).IsEqualTo("attach");
    }

    /// <summary>Verifies files and pipes from the start of the process are opened before the console replaces them, and only once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttachToParent_RedirectedStreams_KeepsThemForLaterConsolesAsync()
    {
        const uint DiskFile = 1;
        const uint Pipe = 3;
        using var api = new FakeApi((byte)'x') { InputType = Pipe, OutputType = DiskFile, ErrorType = DiskFile };
        var connector = new ConsoleConnector(api);

        _ = connector.TryAttachToParent(out var first);
        Write("1", string.Empty);
        first!.Dispose();
        await Assert.That(api.Calls).IsEqualTo("input output error attach free");

        _ = connector.TryAttachToParent(out var second);
        Write("2", string.Empty);
        var input = Console.Read();
        second!.Dispose();
        await Assert.That(api.Calls).IsEqualTo("input output error attach free attach free");
        await Assert.That(Encoding.ASCII.GetString(api.Output.ToArray())).IsEqualTo("12");
        await Assert.That(input).IsEqualTo('x');
    }

    /// <summary>Verifies a later console still uses the file for the output when only the output was redirected at the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttachToParent_OnlyOutputRedirected_KeepsItForLaterConsolesAsync()
    {
        const uint DiskFile = 1;
        const uint Unknown = 0;
        using var api = new FakeApi { OutputType = DiskFile };
        var connector = new ConsoleConnector(api);

        _ = connector.TryAttachToParent(out var first);
        first!.Dispose();
        api.OutputType = Unknown;
        _ = connector.TryAttachToParent(out var second);
        second!.Dispose();

        await Assert.That(api.Calls).IsEqualTo("output attach input error free attach input error free");
    }

    /// <summary>Verifies a new window gets its title, and UTF-8 text has no mark at the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_NewWindow_SetsTitleAsync()
    {
        using var api = new FakeApi { CodePage = Utf8 };
        using (new ConsoleConnector(api).Create(WindowTitle))
        {
            Write(Umlaut, string.Empty);
        }

        await Assert.That(api.Title).IsEqualTo(WindowTitle);
        await Assert.That(api.Output.ToArray()).IsEquivalentTo("\u00E4"u8.ToArray());
        await Assert.That(api.Calls).IsEqualTo("allocate input output error title free");
    }

    /// <summary>Verifies a window that Windows does not open is reported with the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_Refused_ReportsWindowsErrorAsync()
    {
        using var api = new FakeApi { IsRefusing = true };
        var connector = new ConsoleConnector(api);
        var error = await Assert.That(() => connector.Create(WindowTitle)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(error!.NativeErrorCode).IsEqualTo(InvalidParameter);
    }

    /// <summary>Verifies the window closes again when the title is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_RefusedTitle_ClosesWindowAsync()
    {
        var previous = ConsoleText.Capture();
        using var api = new FakeApi { IsRefusingTitle = true };
        var connector = new ConsoleConnector(api);
        await Assert.That(() => connector.Create(WindowTitle)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(api.Calls).IsEqualTo("allocate input output error title free");
        await Assert.That(ConsoleText.Capture()).IsEqualTo(previous);
    }

    /// <summary>Verifies the observed console signals are registered again when the console changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Console_ObservedSignals_AreRegisteredAgainAsync()
    {
        var calls = new List<bool>();
        using var operations = ConsoleControl.OverrideOperationsForTesting((_, isAdded) =>
        {
            calls.Add(isAdded);
            return true;
        });
        using (ConsoleControl.ObserveSignals().Subscribe(static _ => { }))
        {
            using var api = new FakeApi();
            _ = new ConsoleConnector(api).TryAttachToParent(out var console);
            await Assert.That(calls).IsEquivalentTo([true, false, true]);
            console!.Dispose();
            await Assert.That(calls).IsEquivalentTo([true, false, true, false, true]);
        }
    }

    /// <summary>Verifies each code page has an encoding without a mark at the start, also when .NET has no table for the code page.</summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(Ascii)]
    [Arguments(WesternEuropean)]
    [Arguments(Utf8)]
    public async Task GetEncoding_CodePage_ReturnsEncodingWithoutMarkAsync(uint codePage)
    {
        var encoding = ConsoleConnector.GetEncoding(codePage);
        await Assert.That(encoding.GetPreamble()).IsEmpty();
        await Assert.That(encoding.GetBytes("a")).IsEquivalentTo([(byte)'a']);
    }

    /// <summary>Verifies the calls to Windows and .NET, with replaced functions where a real call would change the console of the tests.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConsoleApi_InvalidOrReplacedCalls_ForwardResultsAsync()
    {
        const int UnknownHandle = 0;
        var api = new ConsoleApi();
        await Assert.That(api.GetFileType(UnknownHandle)).IsEqualTo(0U);
        await Assert.That(api.GetInputCodePage()).IsLessThanOrEqualTo(Utf8);
        await Assert.That(api.GetOutputCodePage()).IsLessThanOrEqualTo(Utf8);
        await Assert.That(api.OpenInput()).IsNotNull();
        await Assert.That(api.OpenOutput()).IsNotNull();
        await Assert.That(api.OpenError()).IsNotNull();
        await Assert.That(() => api.SetTitle(null!)).ThrowsExactly<ArgumentNullException>();

        var freed = 0;
        using (Kernel32Api.OverrideOperationsForTesting(CreateOperations(() =>
        {
            freed++;
            return true;
        })))
        {
            await Assert.That(api.Allocate()).IsTrue();
            await Assert.That(api.AttachToParent()).IsFalse();
            api.Free();
        }

        await Assert.That(freed).IsEqualTo(1);
    }

    /// <summary>Writes text to the current outputs of <see cref="Console" />.</summary>
    /// <param name="output">The text for the standard output.</param>
    /// <param name="error">The text for the standard error output.</param>
    private static void Write(string output, string error)
    {
        var text = ConsoleText.Capture();
        text.Output.Write(output);
        text.Error.Write(error);
    }

    /// <summary>Creates functions that open a console, do not attach to one, and leave it.</summary>
    /// <param name="free">Leaves the console.</param>
    /// <returns>The functions.</returns>
    private static unsafe Kernel32Operations CreateOperations(Func<bool> free) => new()
    {
        SetDefaultDllDirectories = static _ => true,
        SetDllDirectory = static _ => true,
        AllocConsole = static () => true,
        AttachConsole = static processId => processId != uint.MaxValue,
        FreeConsole = free,
        CloseHandle = static _ => true,
        OpenProcess = static (_, _, _) => IntPtr.Zero,
        QueryDosDevice = static (_, _, _) => 0,
        QueryFullProcessImageName = static (IntPtr _, uint _, char* _, ref int _) => false,
        GetVersionEx = static _ => false,
        GetPackageFullName = static (IntPtr _, ref int _, char* _) => InvalidParameter,
    };

    /// <summary>Takes the place of Windows and records the calls.</summary>
    /// <param name="input">The bytes that the user enters.</param>
    private sealed class FakeApi(params byte[] input) : IConsoleApi, IDisposable
    {
        /// <summary>The type of a console (FILE_TYPE_CHAR).</summary>
        private const uint CharacterFile = 2;

        /// <summary>The recorded calls.</summary>
        private readonly List<string> _calls = [];

        /// <summary>Gets the calls.</summary>
        internal string Calls => string.Join(" ", _calls);

        /// <summary>Gets the text that the test wrote.</summary>
        internal MemoryStream Output { get; private set; } = new();

        /// <summary>Gets the errors that the test wrote.</summary>
        internal MemoryStream Error { get; private set; } = new();

        /// <summary>Gets or sets the code page of the console.</summary>
        internal uint CodePage { get; set; } = WesternEuropean;

        /// <summary>Gets or sets the type of the standard input.</summary>
        internal uint InputType { get; set; } = CharacterFile;

        /// <summary>Gets or sets the type of the standard output.</summary>
        internal uint OutputType { get; set; }

        /// <summary>Gets or sets the type of the standard error output.</summary>
        internal uint ErrorType { get; set; }

        /// <summary>Gets or sets a value indicating whether there is no console.</summary>
        internal bool IsRefusing { get; set; }

        /// <summary>Gets or sets a value indicating whether the title is refused.</summary>
        internal bool IsRefusingTitle { get; set; }

        /// <summary>Gets the title of the window.</summary>
        internal string? Title { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            Output.Dispose();
            Error.Dispose();
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool AttachToParent() => Open("attach");

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Allocate() => Open("allocate");

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Free() => _calls.Add("free");

        /// <inheritdoc />
        public uint GetFileType(int standardHandle) => standardHandle switch
        {
            ConsoleConnector.StandardInput => InputType,
            ConsoleConnector.StandardOutput => OutputType,
            _ => ErrorType,
        };

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetInputCodePage() => CodePage;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetOutputCodePage() => CodePage;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Stream OpenInput() => Record("input", new(input));

        /// <inheritdoc />
        public Stream OpenOutput()
        {
            Output = new();
            return Record("output", Output);
        }

        /// <inheritdoc />
        public Stream OpenError()
        {
            Error = new();
            return Record("error", Error);
        }

        /// <inheritdoc />
        public void SetTitle(string title)
        {
            _calls.Add("title");
            Title = !IsRefusingTitle ? title : throw new ArgumentOutOfRangeException(nameof(title));
        }

        /// <summary>Records a call that opens a stream.</summary>
        /// <param name="call">The call.</param>
        /// <param name="stream">The stream.</param>
        /// <returns>The same stream.</returns>
        private MemoryStream Record(string call, MemoryStream stream)
        {
            _calls.Add(call);
            return stream;
        }

        /// <summary>Records a call that opens a console.</summary>
        /// <param name="call">The name of the call.</param>
        /// <returns><see langword="true"/> on success.</returns>
        private bool Open(string call)
        {
            _calls.Add(call);
            if (!IsRefusing)
            {
                return true;
            }

            // The process does not exist, so this call sets the Windows error.
            _ = Kernel32Api.OpenProcess(ProcessAccessRights.QueryInformation, inheritHandle: false, 0);
            return false;
        }
    }
}
