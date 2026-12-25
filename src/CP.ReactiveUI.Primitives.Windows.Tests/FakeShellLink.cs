// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Com;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Stands in for the shell link of Windows and keeps its values in memory.</summary>
internal sealed class FakeShellLink : IDisposable
{
    /// <summary>The number of methods that every COM object has.</summary>
    private const int UnknownSlots = 3;

    /// <summary>The position of the text in a native variant.</summary>
    private const int VariantTextOffset = 8;

    /// <summary>The request for a target with its environment variables.</summary>
    private const uint RawPath = 4;

    /// <summary>The native result for a call that the test does not expect.</summary>
    private const int NotImplemented = unchecked((int)0x80004001);

    /// <summary>The shell link and its other interfaces.</summary>
    private readonly ComObjectStub[] _objects;

    /// <summary>The state of the window.</summary>
    private int _windowState = 1;

    /// <summary>Initializes a new instance of the <see cref="FakeShellLink"/> class.</summary>
    internal FakeShellLink()
    {
        ValueCall unused = static (_, _) => NotImplemented;
        var link = Implement(
            IShellLinkW.IID_Guid,
            new PathCall((_, text, capacity, _, flags) => flags == RawPath ? GetText("Target", text, capacity) : NotImplemented),
            unused,
            unused,
            new TextCall((_, text, capacity) => GetText("Description", text, capacity)),
            new ValueCall((_, text) => SetText("Description", text)),
            new TextCall((_, text, capacity) => GetText("Working folder", text, capacity)),
            new ValueCall((_, text) => SetText("Working folder", text)),
            new TextCall((_, text, capacity) => GetText("Arguments", text, capacity)),
            new ValueCall((_, text) => SetText("Arguments", text)),
            unused,
            unused,
            new ValueCall((_, result) => GetNumber(_windowState, result)),
            new NumberCall((_, value) => SetNumber(ref _windowState, value)),
            new IconCall(GetIcon),
            new TextCall(SetIcon),
            unused,
            unused,
            new ValueCall((_, text) => SetText("Target", text)));
        var file = Implement(
            IPersistFile.IID_Guid,
            unused,
            unused,
            new TextCall((_, path, mode) => UseFile(mode == 0 ? "load" : "load for writing", path)),
            new TextCall((_, path, _) => UseFile("save", path)));
        var list = Implement(
            IShellLinkDataList.IID_Guid,
            unused,
            unused,
            unused,
            new ValueCall((_, result) => GetNumber(Flags, result)),
            new NumberCall((_, value) => SetFlags(value)));
        var store = Implement(IPropertyStore.IID_Guid, unused, unused, new PropertyCall(GetProperty), new PropertyCall(SetProperty), new CommitCall(Commit));
        link.Expose(IPersistFile.IID_Guid, file);
        link.Expose(IShellLinkDataList.IID_Guid, list);
        link.Expose(IPropertyStore.IID_Guid, store);
        _objects = [link, file, list, store];
    }

    /// <summary>Reads the target.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The buffer.</param>
    /// <param name="capacity">The size of the buffer.</param>
    /// <param name="data">The data of the file, which can be zero.</param>
    /// <param name="flags">The options.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int PathCall(IntPtr self, IntPtr text, int capacity, IntPtr data, uint flags);

    /// <summary>Reads the icon.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The buffer.</param>
    /// <param name="capacity">The size of the buffer.</param>
    /// <param name="index">Receives the index.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int IconCall(IntPtr self, IntPtr text, int capacity, IntPtr index);

    /// <summary>Uses a text and a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The text or buffer.</param>
    /// <param name="number">The number.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int TextCall(IntPtr self, IntPtr text, int number);

    /// <summary>Uses a text, or receives a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="value">The text or the target of the number.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ValueCall(IntPtr self, IntPtr value);

    /// <summary>Sets a number.</summary>
    /// <param name="self">The object.</param>
    /// <param name="value">The number.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int NumberCall(IntPtr self, int value);

    /// <summary>Reads or writes a property.</summary>
    /// <param name="self">The object.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int PropertyCall(IntPtr self, IntPtr key, IntPtr value);

    /// <summary>Saves the properties.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CommitCall(IntPtr self);

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => _objects[0].Pointer;

    /// <summary>Gets the texts by the name of their value.</summary>
    internal Dictionary<string, string> Texts { get; } = [];

    /// <summary>Gets the actions in their order.</summary>
    internal List<string> Actions { get; } = [];

    /// <summary>Gets or sets the flags.</summary>
    internal int Flags { get; set; }

    /// <summary>Gets or sets the index of the icon.</summary>
    internal int IconIndex { get; set; }

    /// <summary>Gets the number of references to each interface.</summary>
    internal string References => string.Join(" ", Array.ConvertAll(_objects, static item => item.References));

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var item in _objects)
        {
            item.Dispose();
        }
    }

    /// <summary>Creates an object whose methods follow the ones of every COM object.</summary>
    /// <param name="interfaceId">The interface.</param>
    /// <param name="methods">The methods in their order.</param>
    /// <returns>The object.</returns>
    private static ComObjectStub Implement(Guid interfaceId, params Delegate[] methods)
    {
        var slots = new (int, Delegate)[methods.Length];
        for (var index = 0; index < methods.Length; index++)
        {
            slots[index] = (index + UnknownSlots, methods[index]);
        }

        return new(interfaceId, methods.Length + UnknownSlots, slots);
    }

    /// <summary>Returns a number.</summary>
    /// <param name="value">The number.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native result.</returns>
    private static int GetNumber(int value, IntPtr result)
    {
        Marshal.WriteInt32(result, value);
        return 0;
    }

    /// <summary>Replaces a number.</summary>
    /// <param name="number">The number.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The native result.</returns>
    private static int SetNumber(ref int number, int value)
    {
        number = value;
        return 0;
    }

    /// <summary>Replaces the flags.</summary>
    /// <param name="value">The new flags.</param>
    /// <returns>The native result.</returns>
    private int SetFlags(int value)
    {
        Flags = value;
        return 0;
    }

    /// <summary>Writes a text into a buffer. As in Windows, a missing text changes nothing and has the status for "no".</summary>
    /// <param name="name">The name of the value.</param>
    /// <param name="text">The buffer.</param>
    /// <param name="capacity">The size of the buffer.</param>
    /// <returns>The native result.</returns>
    private int GetText(string name, IntPtr text, int capacity)
    {
        if (!Texts.TryGetValue(name, out var value))
        {
            return 1;
        }

        var characters = $"{value}\0".ToCharArray();
        Marshal.Copy(characters, 0, text, Math.Min(characters.Length, capacity));
        return 0;
    }

    /// <summary>Replaces a text.</summary>
    /// <param name="name">The name of the value.</param>
    /// <param name="text">The new text.</param>
    /// <returns>The native result.</returns>
    private int SetText(string name, IntPtr text)
    {
        Texts[name] = Marshal.PtrToStringUni(text)!;
        Actions.Add(name);
        return 0;
    }

    /// <summary>Reads the icon.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The buffer.</param>
    /// <param name="capacity">The size of the buffer.</param>
    /// <param name="index">Receives the index.</param>
    /// <returns>The native result.</returns>
    private int GetIcon(IntPtr self, IntPtr text, int capacity, IntPtr index)
    {
        Marshal.WriteInt32(index, IconIndex);
        return GetText("Icon file", text, capacity);
    }

    /// <summary>Replaces the icon.</summary>
    /// <param name="self">The object.</param>
    /// <param name="text">The file.</param>
    /// <param name="index">The index.</param>
    /// <returns>The native result.</returns>
    private int SetIcon(IntPtr self, IntPtr text, int index)
    {
        IconIndex = index;
        return SetText("Icon file", text);
    }

    /// <summary>Loads or saves the file.</summary>
    /// <param name="action">The action.</param>
    /// <param name="path">The path.</param>
    /// <returns>The native result.</returns>
    private int UseFile(string action, IntPtr path)
    {
        Actions.Add($"{action} {Path.GetFileName(Marshal.PtrToStringUni(path))}");
        return 0;
    }

    /// <summary>Reads the Application User Model ID.</summary>
    /// <param name="self">The object.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>The native result.</returns>
    private int GetProperty(IntPtr self, IntPtr key, IntPtr value)
    {
        if (Texts.TryGetValue("Id", out var text))
        {
            Marshal.WriteInt16(value, (short)VARENUM.VT_LPWSTR);
            Marshal.WriteIntPtr(value, VariantTextOffset, Marshal.StringToCoTaskMemUni(text));
        }

        return 0;
    }

    /// <summary>Replaces or removes the Application User Model ID.</summary>
    /// <param name="self">The object.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native result.</returns>
    private int SetProperty(IntPtr self, IntPtr key, IntPtr value)
    {
        if (Marshal.ReadInt16(value) == (short)VARENUM.VT_LPWSTR)
        {
            return SetText("Id", Marshal.ReadIntPtr(value, VariantTextOffset));
        }

        _ = Texts.Remove("Id");
        Actions.Add("remove Id");
        return 0;
    }

    /// <summary>Saves the properties.</summary>
    /// <param name="self">The object.</param>
    /// <returns>The native result.</returns>
    private int Commit(IntPtr self)
    {
        Actions.Add("commit");
        return 0;
    }
}
