// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Observes changes that the Windows shell reports, and tells the shell about changes of the application.</summary>
/// <remarks>
/// <para>
/// Explorer sends these changes: an inserted disc, a connected network drive, a shared folder, a new file association, or an item in a folder
/// that is not in the file system. For files and folders alone, a file system watcher is the better source, because the shell joins many
/// changes into one and can report them late.
/// </para>
/// <para>
/// Values arrive on the thread of the shared message window, so return quickly. The first observer of a returned stream registers, and the last
/// one ends the registration. The streams have no initial value and never complete.
/// </para>
/// <para>
/// The streams need Explorer in the session of the user. A service gets no changes. An elevated process normally gets none either, because
/// Windows does not let messages of Explorer, which is not elevated, reach its windows. When Explorer starts again, the streams register again.
/// </para>
/// </remarks>
public static class ShellChangeMonitor
{
    /// <summary>The start of the name of an item that is not in the file system.</summary>
    private const string IdentifierPrefix = "::";

    /// <summary>The start of the name of a standard folder of the shell.</summary>
    private const string ShellPrefix = "shell:";

    /// <summary>The changes that an application can report with one path.</summary>
    private const ShellChangeKinds ChangesWithPath = ShellChangeKinds.All & ~(ShellChangeKinds.ItemRenamed | ShellChangeKinds.FolderRenamed
        | ShellChangeKinds.ImageChanged | ShellChangeKinds.AssociationsChanged);

    /// <summary>The native functions.</summary>
    private static readonly WindowsShellChangeApi Api = new();

    /// <summary>The shared changes of file associations.</summary>
    private static readonly RestartableShare<RxVoid> AssociationChanges = new(
        Create(SharedMessageWindow.ObserveWindowMessages, Api, ShellChangeFilter.ForShell(ShellChangeKinds.AssociationsChanged)).Select(static _ => RxVoid.Default));

    /// <summary>Observes changes everywhere in the shell.</summary>
    /// <param name="kinds">
    /// The kinds of changes. Windows can send <see cref="ShellChangeKinds.FolderContentChanged"/> in place of many changes of files and folders.
    /// </param>
    /// <returns>The changes from now on. The stream ends with a <see cref="NativeWin32Exception"/> when Windows refuses the registration.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kinds"/> is empty or has an unknown value.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ShellChange> ObserveChanges(ShellChangeKinds kinds) => Observe(ShellChangeFilter.ForShell(Validate(kinds)));

    /// <summary>Observes changes of the items directly in a folder.</summary>
    /// <param name="path">
    /// The folder. It can also be the shell name of a folder that is not in the file system, which starts with <c>shell:</c> or <c>::</c>, for
    /// example <c>shell:AppsFolder</c>.
    /// </param>
    /// <param name="kinds">
    /// The kinds of changes. Windows can send <see cref="ShellChangeKinds.FolderContentChanged"/> in place of many changes of files and folders.
    /// </param>
    /// <returns>
    /// The changes from now on. The stream ends with a <see cref="NativeWin32Exception"/> when the folder does not exist or Windows refuses the
    /// registration.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kinds"/> is empty or has an unknown value.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ShellChange> ObserveFolder(string path, ShellChangeKinds kinds) =>
        Observe(ShellChangeFilter.ForFolder(GetFolderName(path), Validate(kinds)));

    /// <summary>Observes changes in a folder and all its subfolders.</summary>
    /// <param name="path">The folder, or the shell name of a folder that is not in the file system, as in <see cref="ObserveFolder"/>.</param>
    /// <param name="kinds">
    /// The kinds of changes. Windows can send <see cref="ShellChangeKinds.FolderContentChanged"/> in place of many changes of files and folders.
    /// </param>
    /// <returns>
    /// The changes from now on. The stream ends with a <see cref="NativeWin32Exception"/> when the folder does not exist or Windows refuses the
    /// registration.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kinds"/> is empty or has an unknown value.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ShellChange> ObserveFolderTree(string path, ShellChangeKinds kinds) =>
        Observe(ShellChangeFilter.ForFolderTree(GetFolderName(path), Validate(kinds)));

    /// <summary>Observes changes of file associations and URI schemes. The change says neither which one changed nor how.</summary>
    /// <returns>
    /// A notification for each change from now on. All callers share one registration. The stream ends with a <see cref="NativeWin32Exception"/>
    /// when Windows refuses the registration.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveAssociationChanges() => AssociationChanges;

    /// <summary>Tells the shell that the application changed an item, so that Explorer shows the change at once.</summary>
    /// <param name="kind">
    /// One kind of change. Renames, images and associations are not allowed here: use <see cref="NotifyRenamed(string, string)"/> or
    /// <see cref="NotifyAssociationsChanged"/>.
    /// </param>
    /// <param name="path">The path of the item. It can be deleted already.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not one kind of change of one item.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <remarks>Windows reports no failure, and it accepts at most 259 characters for a path here. The method works on every thread.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotifyChanged(ShellChangeKinds kind, string path) => NotifyChanged(Api, kind, path);

    /// <summary>Tells the shell that the application renamed or moved a file or folder, so that Explorer shows the new name at once.</summary>
    /// <param name="previousPath">The path before the change.</param>
    /// <param name="newPath">The path after the change.</param>
    /// <exception cref="ArgumentNullException">A path is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A path is empty, has only white space, or contains a null character.</exception>
    /// <remarks>
    /// Windows reports no failure, and it accepts at most 259 characters for a path here. The method works on every thread. Call it after the
    /// change.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotifyRenamed(string previousPath, string newPath) => NotifyRenamed(Api, previousPath, newPath);

    /// <summary>
    /// Tells the shell that the application changed file associations or URI schemes. Explorer then reads the icons and the applications of all
    /// file types again.
    /// </summary>
    /// <remarks>Windows reports no failure. The method works on every thread.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotifyAssociationsChanged() => Api.Notify(SHCNE_ID.SHCNE_ASSOCCHANGED, SHCNF_FLAGS.SHCNF_IDLIST, null, null);

    /// <summary>Tells the shell about one change with replaceable native functions.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="kind">The kind of change.</param>
    /// <param name="path">The path.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind is not one kind of change of one item.</exception>
    internal static void NotifyChanged(IShellChangeApi api, ShellChangeKinds kind, string path)
    {
        if (kind == ShellChangeKinds.None || (kind & (kind - 1)) != ShellChangeKinds.None || (kind & ~ChangesWithPath) != ShellChangeKinds.None)
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The value must be one kind of change of one item.");
        }

        Throw.IfNullOrWhiteSpace(path, nameof(path));
        api.Notify((SHCNE_ID)kind, SHCNF_FLAGS.SHCNF_PATHW, ShellPath.GetFullPath(path), null);
    }

    /// <summary>Tells the shell about a new name with replaceable native functions.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="previousPath">The path before the change.</param>
    /// <param name="newPath">The path after the change.</param>
    internal static void NotifyRenamed(IShellChangeApi api, string previousPath, string newPath)
    {
        Throw.IfNullOrWhiteSpace(previousPath, nameof(previousPath));
        Throw.IfNullOrWhiteSpace(newPath, nameof(newPath));
        ShellPath.ThrowIfCut(previousPath, nameof(previousPath));
        ShellPath.ThrowIfCut(newPath, nameof(newPath));
        var target = ShellPath.GetFullPath(newPath);
        var change = Directory.Exists(target) ? SHCNE_ID.SHCNE_RENAMEFOLDER : SHCNE_ID.SHCNE_RENAMEITEM;
        api.Notify(change, SHCNF_FLAGS.SHCNF_PATHW, ShellPath.GetFullPath(previousPath), target);
    }

    /// <summary>Creates a stream with replaceable parts. Each observer has its own registration.</summary>
    /// <param name="listen">Observes the messages of a window. It calls the first argument for a new window and the second one before the window ends.</param>
    /// <param name="api">The native functions.</param>
    /// <param name="filter">The requested changes.</param>
    /// <returns>The changes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<ShellChange> Create(
        Func<Action<long>, Action<long>, IObservable<WindowMessage>> listen,
        IShellChangeApi api,
        ShellChangeFilter filter) => ReactiveSignal.Create<ShellChange>(observer =>
        {
            ShellChangeRegistration registration;
            try
            {
                registration = new(api, filter);
            }
            catch (Win32Exception exception)
            {
                observer.OnError(exception);
                return Scope.Empty;
            }

            var messages = listen(registration.Attach, _ => registration.Detach())
                .Subscribe(message => registration.Receive(message, observer), observer.OnError, observer.OnCompleted);
            return Scope.Create((messages, registration), static state =>
            {
                state.messages.Dispose();
                state.registration.Dispose();
            });
        });

    /// <summary>Creates the shared stream of a filter.</summary>
    /// <param name="filter">The requested changes.</param>
    /// <returns>The changes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static RestartableShare<ShellChange> Observe(ShellChangeFilter filter) => new(Create(SharedMessageWindow.ObserveWindowMessages, Api, filter));

    /// <summary>Checks the requested changes.</summary>
    /// <param name="kinds">The kinds of changes.</param>
    /// <returns>The same value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The value is empty or has an unknown bit.</exception>
    private static ShellChangeKinds Validate(ShellChangeKinds kinds) =>
        kinds != ShellChangeKinds.None && (kinds & ~ShellChangeKinds.All) == ShellChangeKinds.None
            ? kinds
            : throw new ArgumentOutOfRangeException(nameof(kinds), kinds, "The value must have at least one kind of change and no unknown value.");

    /// <summary>Gets the full path of a folder, or keeps the name of a folder that is not in the file system.</summary>
    /// <param name="path">The path or name.</param>
    /// <returns>The full path or the name.</returns>
    private static string GetFolderName(string path)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        ShellPath.ThrowIfCut(path, nameof(path));
        return path.StartsWith(IdentifierPrefix, StringComparison.Ordinal) || path.StartsWith(ShellPrefix, StringComparison.OrdinalIgnoreCase)
            ? path
            : ShellPath.GetFullPath(path);
    }
}
