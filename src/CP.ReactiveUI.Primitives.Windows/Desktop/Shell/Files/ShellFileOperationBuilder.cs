// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>
/// Builds one operation that copies, moves, renames and deletes files and folders like Explorer does: with progress, the Recycle Bin, undo in
/// Explorer, and the usual dialogs.
/// </summary>
/// <remarks>
/// Each method that adds an action or changes a setting returns the same builder. All files and folders must exist when the operation starts,
/// so an action cannot use the result of an earlier one. A builder can run more than once, but do not use it from two threads at the same time.
/// </remarks>
[DebuggerDisplay("{_items.Count} actions, {_deleteMode}")]
public sealed class ShellFileOperationBuilder
{
    /// <summary>The options for an operation without any window.</summary>
    private const ShellFileOperationOptions Silent = ShellFileOperationOptions.HideProgress
        | ShellFileOperationOptions.NoConfirmation
        | ShellFileOperationOptions.NoErrorDialogs
        | ShellFileOperationOptions.NoConfirmCreateFolder
        | ShellFileOperationOptions.StopOnFirstError;

    /// <summary>The characters that separate folders.</summary>
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>The actions in their order.</summary>
    private readonly List<ShellFileOperationItem> _items = [];

    /// <summary>What a deletion does.</summary>
    private ShellDeleteMode _deleteMode;

    /// <summary>The dialogs and rules.</summary>
    private ShellFileOperationOptions _options = ShellFileOperationOptions.NoConfirmCreateFolder;

    /// <summary>The window that owns the dialogs.</summary>
    private IntPtr _ownerHandle;

    /// <summary>Copies a file or folder into a folder.</summary>
    /// <param name="sourcePath">The file or folder.</param>
    /// <param name="destinationDirectory">The existing folder that gets the copy.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty or consists only of white space.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Copy(string sourcePath, string destinationDirectory) =>
        AddTransfer(ShellFileAction.Copy, sourcePath, destinationDirectory, null);

    /// <summary>Copies a file or folder into a folder under a new name.</summary>
    /// <param name="sourcePath">The file or folder.</param>
    /// <param name="destinationDirectory">The existing folder that gets the copy.</param>
    /// <param name="newName">The name of the copy, without a folder.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty, or <paramref name="newName"/> contains a folder.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Copy(string sourcePath, string destinationDirectory, string newName) =>
        AddTransfer(ShellFileAction.Copy, sourcePath, destinationDirectory, ValidateName(newName));

    /// <summary>Moves a file or folder into a folder.</summary>
    /// <param name="sourcePath">The file or folder.</param>
    /// <param name="destinationDirectory">The existing folder that gets it.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty or consists only of white space.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Move(string sourcePath, string destinationDirectory) =>
        AddTransfer(ShellFileAction.Move, sourcePath, destinationDirectory, null);

    /// <summary>Moves a file or folder into a folder under a new name.</summary>
    /// <param name="sourcePath">The file or folder.</param>
    /// <param name="destinationDirectory">The existing folder that gets it.</param>
    /// <param name="newName">The new name, without a folder.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty, or <paramref name="newName"/> contains a folder.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Move(string sourcePath, string destinationDirectory, string newName) =>
        AddTransfer(ShellFileAction.Move, sourcePath, destinationDirectory, ValidateName(newName));

    /// <summary>Renames a file or folder.</summary>
    /// <param name="path">The file or folder.</param>
    /// <param name="newName">The new name, without a folder.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">An argument is empty, or <paramref name="newName"/> contains a folder.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Rename(string path, string newName) =>
        Add(new(ShellFileAction.Rename, GetFullPath(path, nameof(path)), null, ValidateName(newName)));

    /// <summary>Deletes a file or folder. The delete mode decides whether it goes to the Recycle Bin.</summary>
    /// <param name="path">The file or folder.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or consists only of white space.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationBuilder Delete(string path) => Add(new(ShellFileAction.Delete, GetFullPath(path, nameof(path)), null, null));

    /// <summary>Selects what <see cref="Delete"/> does. A new builder uses <see cref="ShellDeleteMode.RecycleOnly"/>.</summary>
    /// <param name="mode">The mode for all deletions of this operation.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> is not a defined value.</exception>
    public ShellFileOperationBuilder WithDeleteMode(ShellDeleteMode mode)
    {
        if (mode is not (ShellDeleteMode.RecycleOnly or ShellDeleteMode.RecycleIfPossible or ShellDeleteMode.Permanent))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "The value is not defined.");
        }

        _deleteMode = mode;
        return this;
    }

    /// <summary>
    /// Selects the dialogs and rules, and replaces the previous ones. A new builder uses <see cref="ShellFileOperationOptions.NoConfirmCreateFolder"/>.
    /// In a process without a user, for example a service, Windows shows no dialog and answers every question with Yes, so files in the
    /// destination are replaced.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <returns>This builder.</returns>
    public ShellFileOperationBuilder WithOptions(ShellFileOperationOptions options)
    {
        _options = options;
        return this;
    }

    /// <summary>
    /// Shows no window at all and stops at the first error. Files in the destination are replaced without a question. The other options stay.
    /// </summary>
    /// <returns>This builder.</returns>
    public ShellFileOperationBuilder WithoutUserInterface()
    {
        _options |= Silent;
        return this;
    }

    /// <summary>Sets the window that owns the dialogs.</summary>
    /// <param name="ownerHandle">The window, or zero.</param>
    /// <returns>This builder.</returns>
    public ShellFileOperationBuilder WithOwner(IntPtr ownerHandle)
    {
        _ownerHandle = ownerHandle;
        return this;
    }

    /// <summary>
    /// Runs the operation and waits for the end. On a user interface thread the dialogs belong to this thread, and its windows still work.
    /// On another thread the operation runs on a temporary thread.
    /// </summary>
    /// <returns>The outcome. A failure of a single file is in <see cref="ShellFileOperationResult.Items"/> and does not cause an exception.</returns>
    /// <exception cref="InvalidOperationException">The builder has no action.</exception>
    /// <exception cref="NativeWin32Exception">The operation cannot start, for example because a file is missing. Nothing was changed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ShellFileOperationResult Execute() => Execute(new ShellFileOperationEngine());

    /// <summary>
    /// Runs the operation once for each subscription and reports its progress. The end of the subscription cancels it. Finished items stay, and
    /// Windows can still complete the file that it is copying. Later changes of this builder have no effect on the returned stream.
    /// </summary>
    /// <returns>
    /// A stream that reports on a thread of its own: the start, the progress and each item, and then the outcome, after which it completes. A slow
    /// observer slows the operation down. A failure of a single file is in the outcome. The stream ends with a <see cref="NativeWin32Exception"/>
    /// only when the operation cannot start, for example because a file is missing. Then nothing was changed.
    /// </returns>
    /// <exception cref="InvalidOperationException">The builder has no action.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<ShellFileOperationProgress> Observe() =>
        Observe(new ShellFileOperationEngine(), static operation => ComApartment.Start(operation, "File operation"));

    /// <summary>Runs the operation with a replaceable engine.</summary>
    /// <param name="engine">Runs the operation.</param>
    /// <returns>The outcome.</returns>
    /// <exception cref="InvalidOperationException">The builder has no action.</exception>
    internal ShellFileOperationResult Execute(IShellFileOperationEngine engine)
    {
        var request = CreateRequest();
        return ComApartment.Run(ApartmentState.STA, () => engine.Run(request, null));
    }

    /// <summary>Observes the operation with a replaceable engine.</summary>
    /// <param name="engine">Runs the operation.</param>
    /// <param name="startThread">Starts a thread for one subscription.</param>
    /// <returns>The reports.</returns>
    /// <exception cref="InvalidOperationException">The builder has no action.</exception>
    internal IObservable<ShellFileOperationProgress> Observe(IShellFileOperationEngine engine, Action<Action> startThread)
    {
        var request = CreateRequest();
        return ReactiveSignal.Create<ShellFileOperationProgress>(observer =>
        {
            var subscription = new ShellFileOperationSubscription(request, engine, observer);
            startThread(subscription.Run);
            return subscription;
        });
    }

    /// <summary>Copies the settings.</summary>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">The builder has no action.</exception>
    internal ShellFileOperationRequest CreateRequest() => _items.Count != 0
        ? new([.. _items], _deleteMode, _options, (HWND)_ownerHandle)
        : throw new InvalidOperationException("Add at least one action to the operation.");

    /// <summary>Checks a path and makes it complete.</summary>
    /// <param name="path">The path.</param>
    /// <param name="parameterName">The name of the argument.</param>
    /// <returns>The full path.</returns>
    private static string GetFullPath(string path, string parameterName)
    {
        Throw.IfNullOrWhiteSpace(path, parameterName);
        return Path.GetFullPath(path);
    }

    /// <summary>Checks a new name.</summary>
    /// <param name="newName">The name.</param>
    /// <returns>The same name.</returns>
    /// <exception cref="ArgumentException">The name is empty or contains a folder.</exception>
    private static string ValidateName(string newName)
    {
        Throw.IfNullOrWhiteSpace(newName, nameof(newName));
        return newName.IndexOfAny(Separators) < 0
            ? newName
            : throw new ArgumentException("The new name must not contain a folder.", nameof(newName));
    }

    /// <summary>Adds an action with a destination.</summary>
    /// <param name="action">The action.</param>
    /// <param name="sourcePath">The file or folder.</param>
    /// <param name="destinationDirectory">The destination folder.</param>
    /// <param name="newName">The new name, or null.</param>
    /// <returns>This builder.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ShellFileOperationBuilder AddTransfer(ShellFileAction action, string sourcePath, string destinationDirectory, string? newName) =>
        Add(new(action, GetFullPath(sourcePath, nameof(sourcePath)), GetFullPath(destinationDirectory, nameof(destinationDirectory)), newName));

    /// <summary>Adds an action.</summary>
    /// <param name="item">The action.</param>
    /// <returns>This builder.</returns>
    private ShellFileOperationBuilder Add(ShellFileOperationItem item)
    {
        _items.Add(item);
        return this;
    }
}
