// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Buffers;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.PropertiesSystem;
using Windows.Win32.UI.WindowsAndMessaging;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads and writes a shell link object. Use it in a single-threaded apartment.</summary>
/// <param name="link">The native shell link, which this object releases.</param>
internal sealed unsafe class ShellShortcutLink(IntPtr link) : IDisposable
{
    /// <summary>
    /// The number of characters of the text buffer. A Windows command line cannot be longer. Windows cuts a longer text without an error.
    /// </summary>
    private const int TextCapacity = 32_768;

    /// <summary>Asks for the target as it is in the file, with its environment variables (<c>SLGP_RAWPATH</c>).</summary>
    private const uint RawPath = 4;

    /// <summary>The flag behind "Run as administrator" (<c>SLDF_RUNAS_USER</c>).</summary>
    private const uint RunAsAdministrator = (uint)SHELL_LINK_DATA_FLAGS.SLDF_RUNAS_USER;

    /// <summary>The native shell link.</summary>
    private readonly IShellLinkW* _link = (IShellLinkW*)link;

    /// <summary>Reads a text of a shell link.</summary>
    /// <param name="link">The shell link.</param>
    /// <param name="text">The buffer with <see cref="TextCapacity"/> characters.</param>
    /// <param name="index">Receives the index of the icon.</param>
    /// <returns>The native result.</returns>
    private delegate HRESULT TextReader(IShellLinkW* link, PWSTR text, int* index);

    /// <summary>Releases the shell link.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = _link->Release();

    /// <summary>Creates a shell link of Windows.</summary>
    /// <returns>The shell link.</returns>
    /// <exception cref="Win32Exception">Windows cannot create the shell link.</exception>
    internal static IntPtr CreateNative()
    {
        NativeError.ThrowIfFailed(ShellLink.CreateInstance<IShellLinkW>(out var link));
        return (IntPtr)link;
    }

    /// <summary>Loads a shortcut file. It does not look for the target.</summary>
    /// <param name="path">The full path.</param>
    /// <param name="isChanged">Whether the values change after this. Then the file must allow it.</param>
    /// <exception cref="Win32Exception">The file cannot be read or is no shortcut.</exception>
    internal void Load(string path, bool isChanged)
    {
        var file = GetInterface<IPersistFile>();
        try
        {
            NativeError.ThrowIfFailed(file->Load(path, isChanged ? STGM.STGM_READWRITE : STGM.STGM_READ));
        }
        finally
        {
            _ = file->Release();
        }
    }

    /// <summary>Writes the shortcut file.</summary>
    /// <param name="path">The full path.</param>
    /// <exception cref="Win32Exception">The file cannot be written.</exception>
    internal void Save(string path)
    {
        var file = GetInterface<IPersistFile>();
        try
        {
            NativeError.ThrowIfFailed(file->Save(path, true));
        }
        finally
        {
            _ = file->Release();
        }
    }

    /// <summary>Reads all values.</summary>
    /// <returns>The values.</returns>
    /// <exception cref="Win32Exception">A value cannot be read.</exception>
    internal ShellShortcutData Read()
    {
        SHOW_WINDOW_CMD windowState;
        NativeError.ThrowIfFailed(_link->GetShowCmd(&windowState));
        return new()
        {
            TargetPath = ReadTarget(),
            Arguments = ReadText(static (link, text, _) => link->GetArguments(text, TextCapacity), out _),
            WorkingDirectory = ReadText(static (link, text, _) => link->GetWorkingDirectory(text, TextCapacity), out _),
            Description = ReadText(static (link, text, _) => link->GetDescription(text, TextCapacity), out _),
            IconPath = ReadText(static (link, text, index) => link->GetIconLocation(text, TextCapacity, index), out var iconIndex),
            IconIndex = iconIndex,
            WindowState = (ShowWindowCommands)windowState,
            ApplicationUserModelId = AccessApplicationId(null),
            RunsAsAdministrator = (AccessFlags(null) & RunAsAdministrator) != 0,
        };
    }

    /// <summary>Changes all values that differ from the current ones.</summary>
    /// <param name="data">The new values.</param>
    /// <exception cref="Win32Exception">A value cannot be written.</exception>
    /// <exception cref="InvalidOperationException">There is no new target, but the shell link has one.</exception>
    internal void Write(ShellShortcutData data)
    {
        // Setting a target replaces the identifier list of the item, and with it targets that are not files. So an unchanged target stays.
        if (ReadTarget() != data.TargetPath)
        {
            if (data.TargetPath.Length == 0)
            {
                throw new InvalidOperationException("The shortcut file has a target, but the new values have none.");
            }

            NativeError.ThrowIfFailed(_link->SetPath(data.TargetPath));
        }

        NativeError.ThrowIfFailed(_link->SetArguments(data.Arguments));
        NativeError.ThrowIfFailed(_link->SetWorkingDirectory(data.WorkingDirectory));
        NativeError.ThrowIfFailed(_link->SetDescription(data.Description));
        NativeError.ThrowIfFailed(_link->SetIconLocation(data.IconPath, data.IconIndex));
        NativeError.ThrowIfFailed(_link->SetShowCmd((SHOW_WINDOW_CMD)data.WindowState));
        _ = AccessApplicationId(data.ApplicationUserModelId);
        _ = AccessFlags(data.RunsAsAdministrator);
    }

    /// <summary>Reads the target.</summary>
    /// <returns>The path, or an empty text when the target is not a file.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string ReadTarget() => ReadText(static (link, text, _) => link->GetPath(text, TextCapacity, null, RawPath), out _);

    /// <summary>Reads a text.</summary>
    /// <param name="read">Reads the text into a buffer.</param>
    /// <param name="index">Receives the index of the icon, or zero.</param>
    /// <returns>The text.</returns>
    private string ReadText(TextReader read, out int index)
    {
        var buffer = ArrayPool<char>.Shared.Rent(TextCapacity);
        try
        {
            // Windows does not have to write anything when there is no text.
            buffer[0] = '\0';
            var number = 0;
            fixed (char* text = &buffer[0])
            {
                NativeError.ThrowIfFailed(read(_link, text, &number));
                index = number;
                return new(text);
            }
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    /// <summary>Reads the Application User Model ID, and replaces it when another one is given.</summary>
    /// <param name="replacement">The new ID, an empty text to remove it, or null to read only.</param>
    /// <returns>The previous ID, or an empty text without one.</returns>
    private string AccessApplicationId(string? replacement)
    {
        var store = GetInterface<IPropertyStore>();
        try
        {
            var current = PropertyStoreAccess.GetText(store, PInvoke.PKEY_AppUserModel_ID) ?? string.Empty;
            if (replacement is not null && replacement != current)
            {
                PropertyStoreAccess.SetText(store, PInvoke.PKEY_AppUserModel_ID, replacement.Length == 0 ? null : replacement);
                NativeError.ThrowIfFailed(store->Commit());
            }

            return current;
        }
        finally
        {
            _ = store->Release();
        }
    }

    /// <summary>Reads the flags of the shell link, and changes the flag for administrator rights when a value is given.</summary>
    /// <param name="runsAsAdministrator">The new value, or null to read only.</param>
    /// <returns>The previous flags.</returns>
    private uint AccessFlags(bool? runsAsAdministrator)
    {
        var list = GetInterface<IShellLinkDataList>();
        try
        {
            uint flags;
            NativeError.ThrowIfFailed(list->GetFlags(&flags));
            if (runsAsAdministrator is { } isRequired)
            {
                NativeError.ThrowIfFailed(list->SetFlags(isRequired ? flags | RunAsAdministrator : flags & ~RunAsAdministrator));
            }

            return flags;
        }
        finally
        {
            _ = list->Release();
        }
    }

    /// <summary>Gets another interface of the shell link.</summary>
    /// <typeparam name="T">The interface.</typeparam>
    /// <returns>The interface, which the caller releases.</returns>
    /// <exception cref="Win32Exception">The shell link does not have the interface.</exception>
    private T* GetInterface<T>()
        where T : unmanaged
    {
        NativeError.ThrowIfFailed(_link->QueryInterface<T>(out var result));
        return result;
    }
}
