// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Security.AccessControl;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies which application opens a file type or a URI scheme.</summary>
public sealed class FileAssociationsTests
{
    /// <summary>The native result for a buffer that is too small.</summary>
    private const int BufferTooSmall = unchecked((int)0x80004003);

    /// <summary>The scheme for web pages.</summary>
    private const string WebScheme = "https";

    /// <summary>The longest time to wait for a change.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies the application of a new file type of the current user is reported when it is registered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveAssociation_RegisteredExtension_ReportsChangesAsync()
    {
        using var type = new TemporaryFileType();
        var opened = new TaskCompletionSource<FileAssociation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var values = new List<FileAssociation>();
        using var subscription = FileAssociations.ObserveAssociation(type.Extension).Subscribe(value =>
        {
            values.Add(value);
            _ = value.Command == TemporaryFileType.Command && opened.TrySetResult(value);
        });
        await Assert.That(values.Count).IsEqualTo(1);
        await Assert.That(values[0].Name).IsEqualTo(type.Extension);
        await Assert.That(values[0].Command).IsNotEqualTo(TemporaryFileType.Command);

        type.Register();
        var changed = await TaskTimeout.WithinAsync(opened.Task, Timeout);

        await Assert.That(changed.Name).IsEqualTo(type.Extension);
        await Assert.That(changed.Command).IsEqualTo(TemporaryFileType.Command);
        await Assert.That(changed.ExecutablePath).IsEqualTo(TemporaryFileType.Program).IgnoringCase();
        await Assert.That(FileAssociations.GetAssociation(type.Extension).TypeName).IsEqualTo("Test document");
    }

    /// <summary>Verifies the association of a scheme can be read. A computer without a browser has no values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAssociation_Scheme_ReturnsItsNameAsync()
    {
        var association = FileAssociations.GetAssociation(WebScheme);

        await Assert.That(association.Name).IsEqualTo(WebScheme);
        await Assert.That(FileAssociations.GetAssociation(WebScheme)).IsEqualTo(association);
    }

    /// <summary>Verifies names that are neither an extension nor a scheme are refused.</summary>
    /// <param name="name">The name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    [Arguments(". txt")]
    [Arguments(".a\\b")]
    [Arguments(".a\0b")]
    [Arguments(".tar.gz")]
    [Arguments(".txt.")]
    [Arguments("https:")]
    [Arguments("1abc")]
    public async Task GetAssociation_WrongName_ThrowsAsync(string name)
    {
        var read = await Assert.That(() => FileAssociations.GetAssociation(name)).ThrowsExactly<ArgumentException>();
        var observed = await Assert.That(() => FileAssociations.ObserveAssociation(name)).ThrowsExactly<ArgumentException>();

        await Assert.That(read!.ParamName).IsEqualTo("name");
        await Assert.That(observed!.ParamName).IsEqualTo("name");
    }

    /// <summary>Verifies a missing name is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAssociation_Null_ThrowsAsync()
    {
        await Assert.That(static () => FileAssociations.GetAssociation(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => FileAssociations.ObserveAssociation(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Verifies each subscription watches the keys that exist at this time, and that a missing key is not created.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveExistingKeys_KeyAppearsLater_IsWatchedByNextSubscriptionAsync()
    {
        const string ValueName = "Number";
        using var type = new TemporaryFileType();
        var stream = FileAssociations.ObserveExistingKeys(() => AssociationKeys.ReadText(type.ExtensionKey, ValueName), [type.ExtensionKey]);
        stream.Subscribe(static _ => { }).Dispose();
        await Assert.That(AssociationKeys.Exists(type.ExtensionKey)).IsFalse();

        AssociationKeys.Write(type.ExtensionKey, ValueName, "1");
        var changed = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? first = null;
        using var subscription = stream.Subscribe(value =>
        {
            first ??= value;
            _ = value == "2" && changed.TrySetResult(value);
        });
        await Assert.That(first).IsEqualTo("1");

        AssociationKeys.Write(type.ExtensionKey, ValueName, "2");
        await Assert.That(await TaskTimeout.WithinAsync(changed.Task, Timeout)).IsEqualTo("2");
    }

    /// <summary>Verifies a key that this process may not read ends the stream with the documented exception and the Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveExistingKeys_RefusedAccess_ReportsWindowsErrorAsync()
    {
        const int AccessDenied = 5;
        using var type = new TemporaryFileType();
        AssociationKeys.Write(type.ExtensionKey, "Number", "1");
        using var denial = RegistryAccess.Deny(type.ExtensionKey, RegistryRights.ReadKey);
        var observer = new CoreInteropCoverageTests.RecordingObserver<string?>();
        using var subscription = FileAssociations.ObserveExistingKeys<string?>(static () => null, [type.ExtensionKey]).Subscribe(observer);

        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(AccessDenied);
        await Assert.That(observer.Error!.Message).IsNotEmpty();
    }

    /// <summary>Verifies each value is asked for with the options for an extension or a scheme.</summary>
    /// <param name="name">The extension or scheme.</param>
    /// <param name="options">The expected options.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(".txt", 0x420)]
    [Arguments(WebScheme, 0x1020)]
    public async Task Read_EachValue_UsesItsNativeNumberAsync(string name, int options)
    {
        var query = new FakeQuery(static (value, _) => $"Value {(int)value}");
        var association = query.CreateReader(name).Read();

        await Assert.That(association).IsEqualTo(
            new()
            {
                Name = name,
                Command = "Value 1",
                ExecutablePath = "Value 2",
                TypeName = "Value 3",
                ApplicationName = "Value 4",
                ContentType = "Value 14",
                IconLocation = "Value 15",
                ProgramId = "Value 20",
                ApplicationUserModelId = "Value 21",
            });
        await Assert.That(query.Names.TrueForAll(text => text == name)).IsTrue();
        await Assert.That(query.Options.TrueForAll(value => value == options)).IsTrue();
    }

    /// <summary>Verifies long values, which can grow between two calls, and values that Windows does not have.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_LongAndMissingValues_ReturnsWholeTextOrNullAsync()
    {
        const int Long = 600;
        const int Longer = 1500;
        var command = new string('c', Longer);
        var query = new FakeQuery((value, call) => value switch
        {
            ASSOCSTR.ASSOCSTR_COMMAND => call == 1 ? new('c', Long) : command,
            ASSOCSTR.ASSOCSTR_EXECUTABLE => string.Empty,
            _ => null,
        });
        var association = query.CreateReader(".txt").Read();

        await Assert.That(association).IsEqualTo(new() { Name = ".txt", Command = command });
        await Assert.That(query.Capacities).IsEquivalentTo([Long + 1, Longer + 1]);
    }

    /// <summary>
    /// Verifies a text counts only with the native result for success, and that a result that asks for a larger buffer without a size does not
    /// repeat the call forever.
    /// </summary>
    /// <param name="result">The native result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BufferTooSmall)]
    [Arguments(1)]
    public async Task Read_OtherResult_ReturnsNullAsync(int result)
    {
        var query = new FakeQuery(static (_, _) => "x") { Result = result };

        await Assert.That(query.CreateReader(".txt").Read()).IsEqualTo(new() { Name = ".txt" });
    }

    /// <summary>Stands in for the native query.</summary>
    /// <param name="read">Gets the text of a value for the number of the call, or null without a text.</param>
    private sealed unsafe class FakeQuery(Func<ASSOCSTR, int, string?> read)
    {
        /// <summary>The native result for a name without an application.</summary>
        private const int NoAssociation = unchecked((int)0x80070483);

        /// <summary>The number of calls for each value.</summary>
        private readonly Dictionary<ASSOCSTR, int> _calls = [];

        /// <summary>Gets the names.</summary>
        internal List<string> Names { get; } = [];

        /// <summary>Gets the options.</summary>
        internal List<int> Options { get; } = [];

        /// <summary>Gets the sizes of the buffers after the first one of each value.</summary>
        internal List<int> Capacities { get; } = [];

        /// <summary>Gets or sets the result of a call that wrote a text.</summary>
        internal int Result { get; set; }

        /// <summary>Creates a reader that uses this query.</summary>
        /// <param name="name">The extension or scheme.</param>
        /// <returns>The reader.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal AssociationReader CreateReader(string name) => new(Query, name);

        /// <summary>Answers a call.</summary>
        /// <param name="options">The options.</param>
        /// <param name="value">The value.</param>
        /// <param name="name">The extension or scheme.</param>
        /// <param name="text">The buffer.</param>
        /// <param name="length">The size of the buffer.</param>
        /// <returns>The native result.</returns>
        private HRESULT Query(ASSOCF options, ASSOCSTR value, char* name, char* text, uint* length)
        {
            Names.Add(new(name));
            Options.Add((int)options);
            _ = _calls.TryGetValue(value, out var calls);
            _calls[value] = ++calls;
            if (calls > 1)
            {
                Capacities.Add((int)*length);
            }

            var result = read(value, calls);
            if (result is null)
            {
                return new(NoAssociation);
            }

            var capacity = *length;
            *length = (uint)result.Length + 1;
            if (*length > capacity)
            {
                return new(BufferTooSmall);
            }

            $"{result}\0".AsSpan().CopyTo(new(text, (int)capacity));
            return new(Result);
        }
    }

    /// <summary>A file type of the current user with a new extension, which is deleted afterwards.</summary>
    private sealed class TemporaryFileType : IDisposable
    {
        /// <summary>The program of the file type.</summary>
        internal static readonly string Program = Path.Combine(Environment.SystemDirectory, "cmd.exe");

        /// <summary>The command of the file type.</summary>
        internal static readonly string Command = $"\"{Program}\" /c \"%1\"";

        /// <summary>The part of the names that no other test uses.</summary>
        private readonly string _id = Guid.NewGuid().ToString("N");

        /// <summary>Gets the extension.</summary>
        internal string Extension => $".cp{_id}";

        /// <summary>Gets the key of the extension.</summary>
        internal string ExtensionKey => $@"Software\Classes\{Extension}";

        /// <summary>Gets the programmatic identifier.</summary>
        private string ProgramId => $"CP.Test.{_id}";

        /// <summary>Gets the key of the programmatic identifier.</summary>
        private string ProgramKey => $@"Software\Classes\{ProgramId}";

        /// <inheritdoc />
        public void Dispose()
        {
            Registry.CurrentUser.DeleteSubKeyTree(ExtensionKey, throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree(ProgramKey, throwOnMissingSubKey: false);
        }

        /// <summary>Registers the file type.</summary>
        internal void Register()
        {
            using var type = Registry.CurrentUser.CreateSubKey(ProgramKey);
            type.SetValue(null, "Test document");
            using var command = type.CreateSubKey(@"shell\open\command");
            command.SetValue(null, Command);
            using var extension = Registry.CurrentUser.CreateSubKey(ExtensionKey);
            extension.SetValue(null, ProgramId);
        }
    }
}
