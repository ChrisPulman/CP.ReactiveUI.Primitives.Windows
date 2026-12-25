// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the properties of files.</summary>
public sealed class ShellFilePropertiesTests
{
    /// <summary>The slot of the method that gets a time.</summary>
    private const int GetFileTimeSlot = 15;

    /// <summary>The slot of the method that gets a text.</summary>
    private const int GetStringSlot = 17;

    /// <summary>The slot of the method that gets a whole number.</summary>
    private const int GetUInt64Slot = 19;

    /// <summary>The number of methods of the basic item.</summary>
    private const int ItemSlots = 8;

    /// <summary>The native result for an item without the property.</summary>
    private const int NotFound = unchecked((int)0x80070490);

    /// <summary>The native result of a failure without a reason.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The Windows error for a missing file.</summary>
    private const int FileNotFound = 2;

    /// <summary>The variant type of a missing value.</summary>
    private const short EmptyType = 0;

    /// <summary>The variant type of a whole number with 32 bits.</summary>
    private const short NumberType = 19;

    /// <summary>The path of a file that does not exist.</summary>
    private const string MissingFile = @"C:\CP.ReactiveUI.Primitives.Windows.missing.txt";

    /// <summary>The name of a property that Windows knows.</summary>
    private const string TitleName = "System.Title";

    /// <summary>The parameter for the name of the property.</summary>
    private const string NameParameter = "propertyName";

    /// <summary>The name of the size.</summary>
    private const string SizeName = "System.Size";

    /// <summary>The name of the last change.</summary>
    private const string ModifiedName = "System.DateModified";

    /// <summary>The path of a file that every computer has.</summary>
    private static readonly string SystemFile = Path.Combine(Environment.SystemDirectory, "kernel32.dll");

    /// <summary>Gets a property.</summary>
    /// <param name="self">The object.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetValueCall(IntPtr self, IntPtr key, IntPtr value);

    /// <summary>Verifies the values of a real file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_SystemFile_ReturnsValuesAsync()
    {
        var size = ShellFileProperties.GetNumber(SystemFile, SizeName);
        var modified = ShellFileProperties.GetTime(SystemFile, ModifiedName);
        var version = ShellFileProperties.GetText(SystemFile, "System.FileVersion");

        await Assert.That(size).IsEqualTo(new FileInfo(SystemFile).Length);
        await Assert.That(modified!.Value.Offset).IsEqualTo(TimeSpan.Zero);
        await Assert.That((modified.Value.UtcDateTime - File.GetLastWriteTimeUtc(SystemFile)).Duration()).IsLessThan(TimeSpan.FromSeconds(Two));
        await Assert.That(version).IsNotNull().And.IsNotEmpty();
    }

    /// <summary>Verifies a property that a file does not have is null, and a missing file is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetText_MissingValueOrFile_ReturnsNullOrThrowsAsync()
    {
        var path = CreateEmptyFile();
        try
        {
            await Assert.That(ShellFileProperties.GetText(path, TitleName)).IsNull();
        }
        finally
        {
            File.Delete(path);
        }

        var exception = await Assert.That(static () => ShellFileProperties.GetText(MissingFile, TitleName)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(exception!.NativeErrorCode).IsEqualTo(FileNotFound);
    }

    /// <summary>Verifies wrong arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_WrongArguments_ThrowsAsync()
    {
        await Assert.That(static () => ShellFileProperties.GetText(null!, TitleName)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => ShellFileProperties.GetNumber("a\0b", TitleName)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => ShellFileProperties.GetTime(SystemFile, " ")).ThrowsExactly<ArgumentException>();
        var cut = await Assert.That(static () => ShellFileProperties.GetText(SystemFile, $"{TitleName}\0x")).ThrowsExactly<ArgumentException>();
        await Assert.That(cut!.ParamName).IsEqualTo(NameParameter);
        await Assert.That(static () => ShellPropertyReader.ReadText(@"C:\a<b.txt", default)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(ShellPropertyReader.CreateNameException(TitleName, "name", Failure)).IsTypeOf<NativeWin32Exception>();
    }

    /// <summary>Verifies a name that Windows does not know is a wrong argument.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetText_UnknownName_ThrowsAsync()
    {
        var exception = await Assert.That(static () => ShellFileProperties.GetText(SystemFile, "No.Such.Property")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception!.ParamName).IsEqualTo(NameParameter);
    }

    /// <summary>Verifies each native answer for a property without a value gives null.</summary>
    /// <param name="result">The native result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(NotFound)]
    [Arguments(0)]
    public async Task Read_NoValue_ReturnsNullAsync(int result)
    {
        using var file = new FakeFile(result, EmptyType);

        await Assert.That(ShellPropertyReader.ReadText(MissingFile, default)).IsNull();
        await Assert.That(ShellPropertyReader.ReadNumber(MissingFile, default)).IsNull();
        await Assert.That(ShellPropertyReader.ReadTime(MissingFile, default)).IsNull();
        await Assert.That(file.References).IsEqualTo((1, 1));
    }

    /// <summary>Verifies the values of the native methods are converted, also a number and a time that use all bits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_Value_ConvertsAsync()
    {
        const long NativeTime = 0x01DA_9F7C_FFFF_FFFE;
        using var file = new FakeFile(0, NumberType);
        file.Set(GetStringSlot, static value => Marshal.WriteIntPtr(value, Marshal.StringToCoTaskMemUni("Title")));
        file.Set(GetUInt64Slot, static value => Marshal.WriteInt64(value, long.MaxValue));
        file.Set(GetFileTimeSlot, static value => Marshal.WriteInt64(value, NativeTime));

        await Assert.That(ShellPropertyReader.ReadText(MissingFile, default)).IsEqualTo("Title");
        await Assert.That(ShellPropertyReader.ReadNumber(MissingFile, default)).IsEqualTo(long.MaxValue);
        var time = ShellPropertyReader.ReadTime(MissingFile, default)!.Value;
        await Assert.That((time.ToFileTime(), time.Offset)).IsEqualTo((NativeTime, TimeSpan.Zero));

        file.Set(GetUInt64Slot, static value => Marshal.WriteInt64(value, -1));
        await Assert.That(static () => ShellPropertyReader.ReadNumber(MissingFile, default)).ThrowsExactly<OverflowException>();
        await Assert.That(file.References).IsEqualTo((1, 1));
    }

    /// <summary>Verifies the content of the value that only shows whether the property exists is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_ValueWithObject_ReleasesItAsync()
    {
        const short ObjectType = 13;
        const int ContentOffset = 8;
        using var content = new ComObjectStub(NativeShellItem.IID_Guid, ItemSlots);
        using var file = new FakeFile(0, ObjectType);
        file.Set(FakeFile.GetPropertySlot, value => Marshal.WriteIntPtr(value, ContentOffset, TakeReference(content)));
        file.Set(GetUInt64Slot, static value => Marshal.WriteInt64(value, One));

        await Assert.That(ShellPropertyReader.ReadNumber(MissingFile, default)).IsEqualTo(One);
        await Assert.That(content.References).IsEqualTo(1);
    }

    /// <summary>Verifies each native failure is reported, and the item is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_NativeFailure_ThrowsAsync()
    {
        using (var file = new FakeFile(Failure, EmptyType))
        {
            var exception = await Assert.That(static () => ShellPropertyReader.ReadText(MissingFile, default)).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(exception!.NativeErrorCode).IsEqualTo(Failure);
            await Assert.That(file.References).IsEqualTo((1, 1));
        }

        using (var file = new FakeFile(0, NumberType))
        {
            await Assert.That(static () => ShellPropertyReader.ReadText(MissingFile, default)).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(static () => ShellPropertyReader.ReadNumber(MissingFile, default)).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(static () => ShellPropertyReader.ReadTime(MissingFile, default)).ThrowsExactly<NativeWin32Exception>();
            await Assert.That(file.References).IsEqualTo((1, 1));
        }

        using var item = new ComObjectStub(NativeShellItem.IID_Guid, ItemSlots);
        using var scope = ShellItems.OverrideCreateForTesting(_ => TakeReference(item));
        await Assert.That(static () => ShellPropertyReader.ReadText(MissingFile, default)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(item.References).IsEqualTo(1);
    }

    /// <summary>Creates an empty temporary text file.</summary>
    /// <returns>The path.</returns>
    private static string CreateEmptyFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"Properties {Guid.NewGuid():N}.txt");
        File.WriteAllText(path, string.Empty);
        return path;
    }

    /// <summary>Adds the reference that the reader releases.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The native object.</returns>
    private static IntPtr TakeReference(ComObjectStub item)
    {
        _ = Marshal.AddRef(item.Pointer);
        return item.Pointer;
    }

    /// <summary>A file whose native methods the test controls. A method without a value fails.</summary>
    private sealed class FakeFile : IDisposable
    {
        /// <summary>The slot of the method that gets a value of each type.</summary>
        internal const int GetPropertySlot = 13;

        /// <summary>The number of methods of the item.</summary>
        private const int PropertySlots = 21;

        /// <summary>The values by slot.</summary>
        private readonly Dictionary<int, Action<IntPtr>> _values = [];

        /// <summary>The object with the properties.</summary>
        private readonly ComObjectStub _properties;

        /// <summary>The item.</summary>
        private readonly ComObjectStub _item;

        /// <summary>Restores the items of Windows.</summary>
        private readonly IDisposable _scope;

        /// <summary>Initializes a new instance of the <see cref="FakeFile"/> class.</summary>
        /// <param name="result">The native result for the value of each type.</param>
        /// <param name="valueType">The variant type of that value.</param>
        internal FakeFile(int result, short valueType)
        {
            GetValueCall getProperty = (_, _, value) =>
            {
                Marshal.WriteInt16(value, valueType);
                if (_values.TryGetValue(GetPropertySlot, out var write))
                {
                    write(value);
                }

                return result;
            };
            _properties = new(
                IShellItem2.IID_Guid,
                PropertySlots,
                (GetPropertySlot, getProperty),
                (GetStringSlot, Answer(GetStringSlot)),
                (GetUInt64Slot, Answer(GetUInt64Slot)),
                (GetFileTimeSlot, Answer(GetFileTimeSlot)));
            _item = new(NativeShellItem.IID_Guid, ItemSlots);
            _item.Expose(IShellItem2.IID_Guid, _properties);
            _scope = ShellItems.OverrideCreateForTesting(_ => TakeReference(_item));
        }

        /// <summary>Gets the references of both objects.</summary>
        internal (int Item, int Properties) References => (_item.References, _properties.References);

        /// <inheritdoc />
        public void Dispose()
        {
            _scope.Dispose();
            _item.Dispose();
            _properties.Dispose();
        }

        /// <summary>Sets the value of a native method.</summary>
        /// <param name="slot">The slot.</param>
        /// <param name="write">Writes the value.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Set(int slot, Action<IntPtr> write) => _values[slot] = write;

        /// <summary>Creates a native method that writes the value of its slot.</summary>
        /// <param name="slot">The slot.</param>
        /// <returns>The method.</returns>
        private GetValueCall Answer(int slot) => (_, _, value) =>
        {
            if (!_values.TryGetValue(slot, out var write))
            {
                return Failure;
            }

            write(value);
            return 0;
        };
    }
}
