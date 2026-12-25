// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads the properties that Explorer shows for files and folders, for example the author of a document or the length of a video.</summary>
/// <remarks>
/// <para>
/// A property has a name such as <c>System.Title</c>, <c>System.Author</c>, <c>System.Photo.CameraModel</c> or <c>System.Media.Duration</c>. The
/// list is on https://learn.microsoft.com/windows/win32/properties/props.
/// </para>
/// <para>
/// The methods work on every thread. Windows opens the file for many properties, so call them on a background thread when the file can be in a
/// network. A property is missing when no program on the computer can read it from this file type.
/// </para>
/// </remarks>
/// <example><c>string? title = ShellFileProperties.GetText(@"C:\Videos\Holiday.mp4", "System.Title");</c></example>
public static class ShellFileProperties
{
    /// <summary>Gets a property as text.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="propertyName">The name of the property, for example <c>System.Title</c>.</param>
    /// <returns>The text, or <see langword="null"/> when the file does not have the property. Semicolons separate several values.</returns>
    /// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A value is empty, has only white space, or contains a null character, or Windows does not know <paramref name="propertyName"/>.
    /// </exception>
    /// <exception cref="Win32Exception">The file does not exist or cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? GetText(string path, string propertyName) => Read(path, propertyName, ShellPropertyReader.ReadText);

    /// <summary>Gets a property as a whole number, for example <c>System.Size</c>.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="propertyName">
    /// The name of the property. The length of a video, <c>System.Media.Duration</c>, is a number for <see cref="TimeSpan.FromTicks"/>.
    /// </param>
    /// <returns>The number, or <see langword="null"/> when the file does not have the property.</returns>
    /// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A value is empty, has only white space, or contains a null character, or Windows does not know <paramref name="propertyName"/>.
    /// </exception>
    /// <exception cref="Win32Exception">The file does not exist or cannot be read, or the property is no whole number.</exception>
    /// <exception cref="OverflowException">The number is larger than <see cref="long.MaxValue"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long? GetNumber(string path, string propertyName) => Read(path, propertyName, ShellPropertyReader.ReadNumber);

    /// <summary>Gets a property as a time, for example <c>System.Photo.DateTaken</c>.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The time in UTC, or <see langword="null"/> when the file does not have the property.</returns>
    /// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A value is empty, has only white space, or contains a null character, or Windows does not know <paramref name="propertyName"/>.
    /// </exception>
    /// <exception cref="Win32Exception">The file does not exist or cannot be read, or the property is no time.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The time is later than the year 9999.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DateTimeOffset? GetTime(string path, string propertyName) => Read(path, propertyName, ShellPropertyReader.ReadTime);

    /// <summary>Checks the arguments and reads a property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="read">Reads the property.</param>
    /// <returns>The value.</returns>
    private static T Read<T>(string path, string propertyName, Func<string, PROPERTYKEY, T> read)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        ShellPath.ThrowIfCut(path, nameof(path));
        Throw.IfNullOrWhiteSpace(propertyName, nameof(propertyName));
        ShellPath.ThrowIfCut(propertyName, nameof(propertyName));
        return ComApartment.Run(ApartmentState.STA, () => read(path, ShellPropertyReader.GetKey(propertyName, nameof(propertyName))));
    }
}
