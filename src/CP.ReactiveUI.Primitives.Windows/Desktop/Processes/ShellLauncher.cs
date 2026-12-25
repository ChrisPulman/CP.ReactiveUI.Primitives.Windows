// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Opens files, folders and web pages, starts programs as administrator and shows files in Explorer.</summary>
/// <remarks>
/// <para>
/// The methods work on every thread and need no window and no message loop. They wait until Windows has started the application, which can take
/// seconds, so do not call them on a user interface thread that must stay responsive.
/// </para>
/// <para>
/// A started application has the rights of this process, also when this process is elevated. In a service it runs in session 0, where no user
/// sees it.
/// </para>
/// </remarks>
public static class ShellLauncher
{
    /// <summary>The verb that starts a program with administrator rights.</summary>
    private const string ElevationVerb = "runas";

    /// <summary>The characters that no name of a file has, for example the separators of folders.</summary>
    private static readonly char[] InvalidNameCharacters = Path.GetInvalidFileNameChars();

    /// <summary>The native functions used by this process.</summary>
    private static IShellLaunchApi _api = new ShellLaunchApi();

    /// <summary>Gets the native functions used by this process.</summary>
    internal static IShellLaunchApi Api => Volatile.Read(ref _api);

    /// <summary>Opens a file or folder with its default application. A program or script runs.</summary>
    /// <param name="path">
    /// The path. A relative path starts at the current directory. The method opens only the file or folder that has exactly this path. So it
    /// never starts the application of an address such as <c>https://example.com</c>, and never the program <c>Setup.exe</c> for the path of
    /// a folder <c>Setup</c>.
    /// </param>
    /// <returns>The outcome, for example <see cref="ShellLaunchStatus.NotFound"/> for a missing file.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="PathTooLongException"><paramref name="path"/> is longer than Windows allows.</exception>
    /// <exception cref="Win32Exception">COM cannot be initialized.</exception>
    public static ShellLaunchResult Open(string path)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        var fullPath = ShellPath.GetFullPath(path);
        var api = Api;
        return new(ComApartment.Run(ApartmentState.STA, () => ShellItemLaunch.Open(api, fullPath)));
    }

    /// <summary>Opens a web page in the default browser.</summary>
    /// <param name="address">
    /// An absolute address that starts with <c>http</c> or <c>https</c>. Other addresses can start any program. Use <see cref="ShellLaunchBuilder"/>
    /// for one that you trust.
    /// </param>
    /// <returns>The outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="address"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="address"/> is relative or is not the address of a web page.</exception>
    /// <exception cref="Win32Exception">COM cannot be initialized.</exception>
    public static ShellLaunchResult OpenWebPage(Uri address)
    {
        Throw.IfNull(address, nameof(address));
        if (!address.IsAbsoluteUri || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("The address must be an absolute http or https address.", nameof(address));
        }

        return new ShellLaunchBuilder(address.AbsoluteUri).Start();
    }

    /// <summary>Starts a program with administrator rights. Windows asks the user first, unless this process has these rights already.</summary>
    /// <param name="fileName">The program. Pass a full path, because a user cannot see from the prompt which program with the same name runs.</param>
    /// <param name="arguments">The arguments. Each value arrives as one argument, also with spaces and quotation marks.</param>
    /// <returns>The outcome, which is <see cref="ShellLaunchStatus.Cancelled"/> when the user refused.</returns>
    /// <exception cref="ArgumentNullException">An argument of the method is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="fileName"/> is empty or has only white space, an argument is <see langword="null"/>, or a text contains a null character.
    /// </exception>
    /// <exception cref="Win32Exception">COM cannot be initialized.</exception>
    /// <remarks>The program can start in another working directory than this one. Pass full paths in the arguments.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ShellLaunchResult RunAsAdministrator(string fileName, params string[] arguments) =>
        new ShellLaunchBuilder(fileName).WithVerb(ElevationVerb).WithArguments(arguments).Start();

    /// <summary>Opens the parent folder in Explorer and selects the file or folder.</summary>
    /// <param name="path">The path. A relative path starts at the current directory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="PathTooLongException"><paramref name="path"/> is longer than Windows allows.</exception>
    /// <exception cref="Win32Exception">The file or folder does not exist, or Explorer cannot show it.</exception>
    public static void ShowInExplorer(string path)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        var fullPath = ShellPath.GetFullPath(path);
        var api = Api;
        _ = ComApartment.Run(ApartmentState.STA, () => ShellItemSelection.Show(api, fullPath));
    }

    /// <summary>Opens a folder in Explorer and selects items in it.</summary>
    /// <param name="directory">The path of the folder. A relative path starts at the current directory.</param>
    /// <param name="itemNames">The names of files and folders directly inside the folder. An empty list only opens the folder.</param>
    /// <exception cref="ArgumentNullException">An argument of the method is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="directory"/> is empty, has only white space, or contains a null character, or an item is not the name of a file or
    /// folder, for example because it is a path.
    /// </exception>
    /// <exception cref="PathTooLongException"><paramref name="directory"/> is longer than Windows allows.</exception>
    /// <exception cref="Win32Exception">The folder or an item does not exist, or Explorer cannot show it.</exception>
    public static void ShowInExplorer(string directory, params string[] itemNames)
    {
        Throw.IfNullOrWhiteSpace(directory, nameof(directory));
        Throw.IfNull(itemNames, nameof(itemNames));
        if (Array.Exists(itemNames, static name => !IsItemName(name)))
        {
            throw new ArgumentException("An item must be the name of a file or folder inside the folder.", nameof(itemNames));
        }

        if (itemNames.Length == 0)
        {
            var result = Open(directory);
            if (!result.IsSuccess)
            {
                throw new Win32Exception(result.ErrorCode);
            }

            return;
        }

        var fullPath = ShellPath.GetFullPath(directory);
        var api = Api;
        _ = ComApartment.Run(ApartmentState.STA, () => ShellItemSelection.Show(api, fullPath, itemNames));
    }

    /// <summary>Replaces the native functions for a test.</summary>
    /// <param name="api">The replacement.</param>
    /// <returns>A scope that restores the previous functions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideApiForTesting(IShellLaunchApi api) =>
        Scope.Create(Interlocked.Exchange(ref _api, api), static previous => Volatile.Write(ref _api, previous));

    /// <summary>Checks a name. A name of only dots and spaces is a folder itself, its parent, or nothing.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when the name can be the one of a file or folder.</returns>
    private static bool IsItemName(string? name) => name is not null && name.IndexOfAny(InvalidNameCharacters) < 0 && name.Trim('.', ' ').Length != 0;
}
