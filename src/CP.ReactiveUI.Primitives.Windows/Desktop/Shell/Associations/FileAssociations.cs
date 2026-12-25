// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Reads and observes which application opens a file type or a URI scheme for the current user.</summary>
/// <remarks>
/// The class only reads. Only the user can choose the default application, on the settings page of Windows. The class works on every thread and
/// does not need Explorer. A service sees the choice of its own account.
/// </remarks>
/// <example><c>string? browser = FileAssociations.GetAssociation("https").ApplicationName;</c></example>
public static class FileAssociations
{
    /// <summary>The keys that change with an association. The first one always exists.</summary>
    private static readonly string[] Keys =
    [
        @"Software\Classes",
        @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts",
        @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations",
    ];

    /// <summary>Gets the application that opens an extension or a URI scheme.</summary>
    /// <param name="name">An extension with its period, for example <c>.pdf</c>, or a URI scheme without the colon, for example <c>https</c>.</param>
    /// <returns>The association. When Windows knows no application, only <see cref="FileAssociation.Name"/> has a value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is neither an extension nor a URI scheme.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static FileAssociation GetAssociation(string name) => AssociationReader.Read(Validate(name));

    /// <summary>Observes the application that opens an extension or a URI scheme.</summary>
    /// <param name="name">An extension with its period, for example <c>.pdf</c>, or a URI scheme without the colon, for example <c>https</c>.</param>
    /// <returns>
    /// The current association while <c>Subscribe</c> runs, and then each different one on a thread pool thread. The stream never completes. It
    /// ends with a <see cref="NativeWin32Exception"/> when this process may not read a key, or when Windows cannot watch it.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is neither an extension nor a URI scheme.</exception>
    /// <remarks>
    /// <para>
    /// The stream reads the association again after each change of the file classes of the current user and of the two registry keys in which
    /// Windows stores the choice of the user, <c>FileExts</c> and <c>UrlAssociations</c>. Microsoft does not document these two keys. The library
    /// only watches them and never writes to them. A key that does not exist when an observer subscribes is not watched.
    /// </para>
    /// <para>The stream does not report an application that is only registered for all users.</para>
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<FileAssociation> ObserveAssociation(string name)
    {
        _ = Validate(name);
        return ObserveExistingKeys(() => AssociationReader.Read(name), Keys);
    }

    /// <summary>
    /// Observes a value that depends on keys, of which only those count that exist when an observer subscribes. Watching a missing key would
    /// create it, and the library must not change the keys of Windows.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="read">Reads the current value.</param>
    /// <param name="paths">The paths below <c>HKEY_CURRENT_USER</c>.</param>
    /// <returns>The current value and then each different one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<T> ObserveExistingKeys<T>(Func<T> read, string[] paths) =>
        ReactiveSignal.Defer(() => CurrentUserKeys.ObserveValue(read, FindExistingKeys(paths)));

    /// <summary>Finds the keys that exist.</summary>
    /// <param name="paths">The paths below <c>HKEY_CURRENT_USER</c>.</param>
    /// <returns>The paths of the existing keys.</returns>
    /// <exception cref="NativeWin32Exception">This process may not read a key.</exception>
    private static string[] FindExistingKeys(string[] paths)
    {
        try
        {
            return Array.FindAll(paths, AssociationKeys.Exists);
        }
        catch (Exception exception)
        {
            throw new NativeWin32Exception(NativeError.ToErrorCode(exception), exception.Message);
        }
    }

    /// <summary>Checks a name.</summary>
    /// <param name="name">The extension or scheme.</param>
    /// <returns>The same name.</returns>
    /// <exception cref="ArgumentNullException">The name is null.</exception>
    private static string Validate(string name)
    {
        Throw.IfNull(name, nameof(name));
        return AssociationName.IsExtension(name) ? AssociationName.ValidateExtension(name, nameof(name)) : AssociationName.ValidateScheme(name, nameof(name));
    }
}
