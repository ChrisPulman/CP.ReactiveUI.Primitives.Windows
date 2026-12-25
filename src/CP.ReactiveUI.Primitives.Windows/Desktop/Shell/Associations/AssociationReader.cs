// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Reads the values of an association.</summary>
/// <param name="query">Asks Windows for a value.</param>
/// <param name="name">The extension or scheme.</param>
internal sealed unsafe class AssociationReader(AssociationQuery query, string name)
{
    /// <summary>The number of characters of the first buffer. Longer values need a second call.</summary>
    private const int FirstCapacity = 512;

    /// <summary>The native result for a buffer that is too small (<c>E_POINTER</c>).</summary>
    private const int BufferTooSmall = unchecked((int)0x80004003);

    /// <summary>
    /// The options. An unknown extension has no values, because without this Windows returns its "Open with" program. A scheme uses the choice
    /// of the user.
    /// </summary>
    private readonly ASSOCF _options = ASSOCF.ASSOCF_NOTRUNCATE | (AssociationName.IsExtension(name) ? ASSOCF.ASSOCF_INIT_IGNOREUNKNOWN : ASSOCF.ASSOCF_IS_PROTOCOL);

    /// <summary>Reads an association with the native function.</summary>
    /// <param name="name">The extension or scheme.</param>
    /// <returns>The association.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static FileAssociation Read(string name) =>
        new AssociationReader(static (options, value, name, text, length) => PInvoke.AssocQueryString(options, value, name, null, text, length), name).Read();

    /// <summary>Reads all values.</summary>
    /// <returns>The association.</returns>
    internal FileAssociation Read() => new()
    {
        Name = name,
        ProgramId = ReadText(ASSOCSTR.ASSOCSTR_PROGID),
        TypeName = ReadText(ASSOCSTR.ASSOCSTR_FRIENDLYDOCNAME),
        ApplicationName = ReadText(ASSOCSTR.ASSOCSTR_FRIENDLYAPPNAME),
        ExecutablePath = ReadText(ASSOCSTR.ASSOCSTR_EXECUTABLE),
        Command = ReadText(ASSOCSTR.ASSOCSTR_COMMAND),
        ContentType = ReadText(ASSOCSTR.ASSOCSTR_CONTENTTYPE),
        IconLocation = ReadText(ASSOCSTR.ASSOCSTR_DEFAULTICON),
        ApplicationUserModelId = ReadText(ASSOCSTR.ASSOCSTR_APPID),
    };

    /// <summary>Reads one value. The value can grow between two calls, so a buffer that is too small is replaced as often as needed.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or null when Windows has none.</returns>
    private string? ReadText(ASSOCSTR value)
    {
        uint capacity = FirstCapacity;
        while (true)
        {
            var buffer = new char[capacity];
            var length = capacity;
            HRESULT result;
            fixed (char* nameText = name.AsSpan(), text = &buffer[0])
            {
                result = query(_options, value, nameText, text, &length);
            }

            if (result.Value != BufferTooSmall || length <= capacity)
            {
                return result.Value == 0 && buffer[0] != '\0' ? new(buffer, 0, buffer.AsSpan().IndexOf('\0')) : null;
            }

            capacity = length;
        }
    }
}
