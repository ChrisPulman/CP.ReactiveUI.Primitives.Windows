// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using System.Globalization;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Structs;
#endif

/// <summary>An input language with its keyboard layout or input method.</summary>
/// <param name="Handle">
/// The input locale identifier (HKL) of Windows, or zero for the default value. It is a number for the user session, not a handle to close.
/// </param>
[System.Diagnostics.DebuggerDisplay("{Handle}, LanguageId = {LanguageId}")]
public readonly record struct KeyboardLayout(long Handle)
{
    /// <summary>The bits of the input locale identifier that hold the language.</summary>
    private const long LanguageMask = 0xFFFF;

    /// <summary>Gets the language identifier (LANGID).</summary>
    public int LanguageId => (int)(Handle & LanguageMask);

    /// <summary>
    /// Gets the culture of the language, or <see langword="null"/> when .NET does not know the language identifier. It is always
    /// <see langword="null"/> in applications with invariant globalization.
    /// </summary>
    public CultureInfo? Culture
    {
        get
        {
            if (LanguageId == 0)
            {
                return null;
            }

            try
            {
                return CultureInfo.GetCultureInfo(LanguageId);
            }
            catch (CultureNotFoundException)
            {
                return null;
            }
        }
    }
}
