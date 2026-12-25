// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Represents a link of Windows with its property store. It keeps the values, and a test decides which method fails.</summary>
internal sealed class FakeJumpListLink : IDisposable
{
    /// <summary>The number of slots in the method table of a link.</summary>
    private const int LinkSlotCount = 21;

    /// <summary>The number of slots in the method table of a property store.</summary>
    private const int StoreSlotCount = 8;

    /// <summary>The slot of the method that sets the icon.</summary>
    private const int SetIconLocationSlot = 17;

    /// <summary>The slot of the method that sets the path.</summary>
    private const int SetPathSlot = 20;

    /// <summary>The position of the data in a value.</summary>
    private const int DataOffset = 8;

    /// <summary>The link.</summary>
    private readonly ComObjectStub _link;

    /// <summary>The property store.</summary>
    private readonly ComObjectStub _store;

    /// <summary>Gets the native result by the name of the method.</summary>
    private readonly Func<string, int> _getStatus;

    /// <summary>The texts by the name of the method that sets them.</summary>
    private readonly Dictionary<string, string> _texts = [];

    /// <summary>The position of the icon.</summary>
    private int _iconIndex;

    /// <summary>Initializes a new instance of the <see cref="FakeJumpListLink"/> class.</summary>
    /// <param name="getStatus">Gets the native result by the name of the method.</param>
    /// <param name="getStoredPath">Gets the path that the link stores.</param>
    internal FakeJumpListLink(Func<string, int> getStatus, Func<string, string> getStoredPath)
    {
        _getStatus = getStatus;
        GetPathCall getPath = (_, buffer, length, _, _) => Read(nameof(IShellLinkW.SetPath), buffer, length);
        GetTextCall getArguments = (_, buffer, length) => Read(nameof(IShellLinkW.SetArguments), buffer, length);
        SetTextCall setDescription = (_, text) => Write(nameof(IShellLinkW.SetDescription), text);
        SetTextCall setWorkingDirectory = (_, text) => Write(nameof(IShellLinkW.SetWorkingDirectory), text);
        SetTextCall setArguments = (_, text) => Write(nameof(IShellLinkW.SetArguments), text);
        SetIconCall setIcon = SetIcon;
        SetTextCall setPath = (_, text) =>
        {
            var status = Write(nameof(IShellLinkW.SetPath), text);
            _texts[nameof(IShellLinkW.SetPath)] = getStoredPath(Get(nameof(IShellLinkW.SetPath)));
            return status;
        };
        _link = new(
            IShellLinkW.IID_Guid,
            LinkSlotCount,
            (Three, getPath),
            (Seven, setDescription),
            (Nine, setWorkingDirectory),
            (Ten, getArguments),
            (Eleven, setArguments),
            (SetIconLocationSlot, setIcon),
            (SetPathSlot, setPath));
        SetValueCall setValue = SetValue;
        CommitCall commit = _ => getStatus(nameof(IPropertyStore.Commit));
        _store = new(IPropertyStore.IID_Guid, StoreSlotCount, (Six, setValue), (Seven, commit));
        if (getStatus(nameof(IPropertyStore)) == 0)
        {
            _link.Expose(IPropertyStore.IID_Guid, _store);
        }
    }

    /// <summary>Reads the path.</summary>
    /// <param name="self">The link.</param>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="length">The number of characters.</param>
    /// <param name="file">Receives the file properties.</param>
    /// <param name="options">The kind of the path.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetPathCall(IntPtr self, IntPtr buffer, int length, IntPtr file, uint options);

    /// <summary>Reads a text.</summary>
    /// <param name="self">The link.</param>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetTextCall(IntPtr self, IntPtr buffer, int length);

    /// <summary>Writes a text.</summary>
    /// <param name="self">The link.</param>
    /// <param name="text">The text.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetTextCall(IntPtr self, IntPtr text);

    /// <summary>Writes the icon.</summary>
    /// <param name="self">The link.</param>
    /// <param name="path">The file.</param>
    /// <param name="index">The position of the icon.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetIconCall(IntPtr self, IntPtr path, int index);

    /// <summary>Writes a property.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetValueCall(IntPtr self, IntPtr key, IntPtr value);

    /// <summary>Saves the properties.</summary>
    /// <param name="self">The property store.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CommitCall(IntPtr self);

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => _link.Pointer;

    /// <summary>Gets the number of references to the link and to its property store, which starts with one for each of them.</summary>
    internal int References => _link.References + _store.References;

    /// <inheritdoc />
    public void Dispose()
    {
        _store.Dispose();
        _link.Dispose();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        if (!_texts.TryGetValue(nameof(IPropertyStore), out var title))
        {
            return "-";
        }

        var command = $"{Get(nameof(IShellLinkW.SetPath))} {Get(nameof(IShellLinkW.SetArguments))}";
        var icon = $"{Get(nameof(IShellLinkW.SetIconLocation))},{_iconIndex}";
        return $"{title}|{command}|{Get(nameof(IShellLinkW.SetDescription))}|{Get(nameof(IShellLinkW.SetWorkingDirectory))}|{icon}";
    }

    /// <summary>Gets a text.</summary>
    /// <param name="method">The name of the method that sets the text.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string Get(string method) => _texts[method];

    /// <summary>Copies a text to the caller.</summary>
    /// <param name="method">The name of the method that sets the text.</param>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The native status.</returns>
    private int Read(string method, IntPtr buffer, int length)
    {
        var text = $"{Get(method)}\0".ToCharArray();
        Marshal.Copy(text, 0, buffer, Math.Min(length, text.Length));
        return 0;
    }

    /// <summary>Keeps a text.</summary>
    /// <param name="method">The name of the method.</param>
    /// <param name="text">The text.</param>
    /// <returns>The native status.</returns>
    private int Write(string method, IntPtr text)
    {
        _texts[method] = Marshal.PtrToStringUni(text)!;
        return _getStatus(method);
    }

    /// <summary>Keeps the icon.</summary>
    /// <param name="self">The link.</param>
    /// <param name="path">The file.</param>
    /// <param name="index">The position of the icon.</param>
    /// <returns>The native status.</returns>
    private int SetIcon(IntPtr self, IntPtr path, int index)
    {
        _iconIndex = index;
        return Write(nameof(IShellLinkW.SetIconLocation), path);
    }

    /// <summary>Keeps the title. The only flag marks a separator, which has no title.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native status.</returns>
    private int SetValue(IntPtr self, IntPtr key, IntPtr value)
    {
        if ((VARENUM)Marshal.ReadInt16(value) == VARENUM.VT_LPWSTR)
        {
            _ = Write(nameof(IPropertyStore), Marshal.ReadIntPtr(value, DataOffset));
        }

        return _getStatus(nameof(IPropertyStore.SetValue));
    }
}
