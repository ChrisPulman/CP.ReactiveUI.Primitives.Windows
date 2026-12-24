// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>The functions of Windows and .NET that open, use and leave a console.</summary>
internal interface IConsoleApi
{
    /// <summary>Attaches this process to the console of the process that started it.</summary>
    /// <returns><see langword="true" /> on success; otherwise the last Windows error has the reason.</returns>
    bool AttachToParent();

    /// <summary>Opens a new console for this process.</summary>
    /// <returns><see langword="true" /> on success; otherwise the last Windows error tells why.</returns>
    bool Allocate();

    /// <summary>Leaves the console.</summary>
    void Free();

    /// <summary>Gets the type of a standard handle.</summary>
    /// <param name="standardHandle">The number of the standard handle.</param>
    /// <returns>The type of the file, or zero when there is no such file.</returns>
    uint GetFileType(int standardHandle);

    /// <summary>Gets the code page for the text that the user enters.</summary>
    /// <returns>The number of the code page, or zero without a console.</returns>
    uint GetInputCodePage();

    /// <summary>Gets the code page for the text that the application writes.</summary>
    /// <returns>The code page, or zero when there is no console.</returns>
    uint GetOutputCodePage();

    /// <summary>Opens the standard input.</summary>
    /// <returns>The stream, which is empty without a valid handle.</returns>
    Stream OpenInput();

    /// <summary>Opens the standard output.</summary>
    /// <returns>The stream, which ignores all data without a valid handle.</returns>
    Stream OpenOutput();

    /// <summary>Opens the standard error output.</summary>
    /// <returns>The stream for errors, which ignores all data without a valid handle.</returns>
    Stream OpenError();

    /// <summary>Sets the title of the console window.</summary>
    /// <param name="title">The title.</param>
    void SetTitle(string title);
}
