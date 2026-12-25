// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>
/// The file types and URI schemes that an application opens for the current user. An instance never changes: each With method returns a changed
/// copy.
/// </summary>
/// <remarks>
/// <para>
/// The class writes to the registry of the current user, so it needs no administrator rights. It works on every thread. In a service or in a
/// process that runs as another user, it changes the settings of that account, which has no use.
/// </para>
/// <para>
/// The class never takes a file type or URI scheme from another application. Windows then lists the application under "Open with", and only the
/// user can make it the default, for example on the page that <see cref="OpenSettings"/> opens.
/// </para>
/// </remarks>
/// <example>
/// <c>ApplicationAssociations.ForCurrentUser("Contoso Editor", "Edits documents.", path).WithFileType(new(".contoso", "Contoso.Document.1", "Contoso Document")).Register();</c>
/// </example>
[DebuggerDisplay("{ApplicationName}, associations: {_handlers.Length}")]
public sealed class ApplicationAssociations
{
    /// <summary>The places in the registry.</summary>
    private readonly AssociationTarget _target;

    /// <summary>The description of the application.</summary>
    private readonly string _description;

    /// <summary>The full path of the program.</summary>
    private readonly string _executablePath;

    /// <summary>The file types and URI schemes.</summary>
    private readonly AssociationHandler[] _handlers;

    /// <summary>Initializes a new instance of the <see cref="ApplicationAssociations"/> class.</summary>
    /// <param name="target">The places in the registry.</param>
    /// <param name="applicationName">The name of the application.</param>
    /// <param name="description">The description of the application.</param>
    /// <param name="executablePath">The full path of the program.</param>
    /// <exception cref="ArgumentException">A value is empty or has a character that is not allowed.</exception>
    internal ApplicationAssociations(AssociationTarget target, string applicationName, string description, string executablePath)
    {
        ApplicationName = AssociationName.ValidateText(applicationName, nameof(applicationName));
        if (applicationName.AsSpan().IndexOf('\\') >= 0)
        {
            throw new ArgumentException("The name of an application has no backslash.", nameof(applicationName));
        }

        _target = target;
        _description = AssociationName.ValidateText(description, nameof(description));
        _ = AssociationName.ValidateText(executablePath, nameof(executablePath));
        if (!ShellPath.IsFullPath(executablePath) || executablePath.AsSpan().IndexOf('"') >= 0)
        {
            throw new ArgumentException("The path of the program is a full path without quotation marks.", nameof(executablePath));
        }

        _executablePath = ShellPath.GetFullPath(executablePath);
        _handlers = [];
    }

    /// <summary>Initializes a new instance of the <see cref="ApplicationAssociations"/> class with one more file type or URI scheme.</summary>
    /// <param name="previous">The previous instance.</param>
    /// <param name="handler">The file type or URI scheme, which replaces an earlier one with the same name.</param>
    private ApplicationAssociations(ApplicationAssociations previous, AssociationHandler handler)
    {
        ApplicationName = previous.ApplicationName;
        _target = previous._target;
        _description = previous._description;
        _executablePath = previous._executablePath;
        _handlers = [.. Array.FindAll(previous._handlers, other => !IsSame(other.Name, handler.Name)), handler];
    }

    /// <summary>Gets the name of the application.</summary>
    public string ApplicationName { get; }

    /// <summary>Describes an application without file types and URI schemes. This changes nothing.</summary>
    /// <param name="applicationName">
    /// The name that Windows shows in its list of applications, for example <c>Contoso Editor</c>. It must be unique: the application gets a
    /// registry key with this name, and <see cref="Register"/> replaces an entry with the same name in the list.
    /// </param>
    /// <param name="description">A sentence that tells what the application does.</param>
    /// <param name="executablePath">The full path of the program.</param>
    /// <returns>The description.</returns>
    /// <exception cref="ArgumentNullException">A value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A value is empty or contains a null character, the name has a backslash, or the path is no full path or has a quotation mark.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ApplicationAssociations ForCurrentUser(string applicationName, string description, string executablePath) =>
        new(AssociationTarget.Windows, applicationName, description, executablePath);

    /// <summary>Adds a file type. It replaces an earlier one with the same extension.</summary>
    /// <param name="fileType">The file type.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="fileType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The programmatic identifier is the name of a URI scheme of this application.</exception>
    public ApplicationAssociations WithFileType(FileTypeAssociation fileType)
    {
        Throw.IfNull(fileType, nameof(fileType));
        return Add(CreateHandler(fileType.Extension, fileType.ProgramId, fileType.Description, fileType.IconLocation, fileType.Arguments), nameof(fileType));
    }

    /// <summary>Adds a URI scheme. It replaces an earlier one with the same scheme.</summary>
    /// <param name="uriScheme">The URI scheme.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="uriScheme"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The scheme is the programmatic identifier of an association of this application.</exception>
    public ApplicationAssociations WithUriScheme(UriSchemeAssociation uriScheme)
    {
        Throw.IfNull(uriScheme, nameof(uriScheme));
        return Add(CreateHandler(uriScheme.Scheme, uriScheme.ProgramId, uriScheme.Description, uriScheme.IconLocation, uriScheme.Arguments), nameof(uriScheme));
    }

    /// <summary>Checks whether all associations are registered with the current values, for example the current path of the program.</summary>
    /// <returns>
    /// <see langword="true"/> when <see cref="Register"/> would change nothing. This does not mean that the application is the default one: read
    /// <see cref="FileAssociations.GetAssociation"/> for that.
    /// </returns>
    /// <exception cref="NativeWin32Exception">The registry cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsRegistered() => Access(static registration => registration.IsComplete());

    /// <summary>
    /// Registers the associations and tells the shell about it. The application becomes the default one only for extensions and URI schemes that
    /// no application has. A second call repairs the values, for example after the program moved or after a call that failed.
    /// </summary>
    /// <exception cref="NativeWin32Exception">The registry cannot be changed. Values that were written before the failure stay.</exception>
    /// <remarks>
    /// An extension belongs to another application when it has a default program, or an entry of another application in its list
    /// <c>OpenWithProgids</c>. A URI scheme belongs to another application when its registry key has values but not the command of this application.
    /// Registrations for all users count too.
    /// </remarks>
    public void Register() => _ = Access(static registration =>
    {
        registration.Write();
        return true;
    });

    /// <summary>
    /// Removes the values that <see cref="Register"/> wrote and tells the shell about it. An association that is registered with another path or
    /// other arguments stays, because it belongs to another copy of the application. So call <see cref="Register"/> first when the program moved. A
    /// URI scheme that another application also registered keeps its name and its value <c>URL Protocol</c>, which that application needs.
    /// </summary>
    /// <exception cref="NativeWin32Exception">The registry cannot be changed. Values that were removed before the failure do not come back.</exception>
    public void Unregister() => _ = Access(static registration =>
    {
        registration.Remove();
        return true;
    });

    /// <summary>
    /// Opens the settings page on which the user chooses the default applications. Windows 11 with an update of 2023 or later opens the page of
    /// this application. Call <see cref="Register"/> before. Other versions open the general page.
    /// </summary>
    /// <exception cref="NativeWin32Exception">Windows cannot open the page. Windows 8.1 and older versions do not have it.</exception>
    public void OpenSettings()
    {
        var result = new ShellLaunchBuilder($"ms-settings:defaultapps?registeredAppUser={Uri.EscapeDataString(ApplicationName)}").Start();
        if (!result.IsSuccess)
        {
            throw new NativeWin32Exception(result.ErrorCode, result.Message);
        }
    }

    /// <summary>Creates the registration in the registry with the current associations.</summary>
    /// <returns>The registration.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal AssociationRegistration CreateRegistration() => new(_target, ApplicationName, _description, _handlers);

    /// <summary>Checks whether two names are the same registry key.</summary>
    /// <param name="name">The name.</param>
    /// <param name="other">The other name.</param>
    /// <returns><see langword="true"/> when they are equal without regard to the case.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsSame(string name, string other) => string.Equals(name, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>Adds a file type or URI scheme.</summary>
    /// <param name="handler">The file type or URI scheme.</param>
    /// <param name="parameterName">The name of the parameter that has it.</param>
    /// <returns>A changed copy.</returns>
    /// <exception cref="ArgumentException">A URI scheme and a programmatic identifier have the same name.</exception>
    private ApplicationAssociations Add(AssociationHandler handler, string parameterName)
    {
        // The library checks who has a URI scheme, but not who has the key of an identifier.
        var changed = new ApplicationAssociations(this, handler);
        return Array.Exists(changed._handlers, other => IsSame(other.Name, handler.ProgramId) || IsSame(handler.Name, other.ProgramId))
            ? throw new ArgumentException("A programmatic identifier has the name of a URI scheme. Both would be the same registry key.", parameterName)
            : changed;
    }

    /// <summary>Completes the values of a file type or URI scheme.</summary>
    /// <param name="name">The extension or scheme.</param>
    /// <param name="programId">The programmatic identifier.</param>
    /// <param name="description">The name that Windows shows.</param>
    /// <param name="icon">The location of the icon, or null for the first icon of the program.</param>
    /// <param name="arguments">The arguments of the program.</param>
    /// <returns>The values.</returns>
    private AssociationHandler CreateHandler(string name, string programId, string description, string? icon, IReadOnlyList<string> arguments) =>
        new(name, programId, description, icon ?? $"{_executablePath},0", CommandLineArguments.Join([_executablePath, .. arguments], alwaysQuote: true));

    /// <summary>Runs an operation. .NET reports the errors of the registry with several exceptions.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The result of the operation.</returns>
    /// <exception cref="NativeWin32Exception">The operation failed.</exception>
    private bool Access(Func<AssociationRegistration, bool> operation)
    {
        try
        {
            return operation(CreateRegistration());
        }
        catch (Exception exception)
        {
            throw new NativeWin32Exception(NativeError.ToErrorCode(exception), exception.Message);
        }
    }
}
