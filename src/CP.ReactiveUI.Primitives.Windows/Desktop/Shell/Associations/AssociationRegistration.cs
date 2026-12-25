// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Associations;
#endif

/// <summary>Writes, compares and removes the registry values of one application.</summary>
/// <param name="target">The places in the registry.</param>
/// <param name="applicationName">The name of the application.</param>
/// <param name="description">The description of the application.</param>
/// <param name="handlers">The file types and URI schemes.</param>
internal sealed class AssociationRegistration(AssociationTarget target, string applicationName, string description, AssociationHandler[] handlers)
{
    /// <summary>The path of the file classes of all users, below <c>HKEY_LOCAL_MACHINE</c>.</summary>
    private const string MachineClasses = @"Software\Classes";

    /// <summary>The path of the verbs below a file class.</summary>
    private const string VerbsKey = @"\shell";

    /// <summary>The path of the verb that this application registers, below a file class.</summary>
    private const string OpenKey = VerbsKey + @"\open";

    /// <summary>The path of the command below a file class.</summary>
    private const string CommandKey = OpenKey + @"\command";

    /// <summary>The path of the icon below a file class.</summary>
    private const string IconKey = @"\DefaultIcon";

    /// <summary>The path of the list of file types below an extension.</summary>
    private const string OpenWithKey = @"\OpenWithProgids";

    /// <summary>The path of the list of extensions below the description of an application.</summary>
    private const string ExtensionsKey = @"\FileAssociations";

    /// <summary>The path of the list of URI schemes below the description of an application.</summary>
    private const string SchemesKey = @"\UrlAssociations";

    /// <summary>The name of the value that marks a key as a URI scheme.</summary>
    private const string ProtocolValue = "URL Protocol";

    /// <summary>The name of the default value of a key.</summary>
    private const string DefaultValue = "";

    /// <summary>The key of the application.</summary>
    private readonly string _applicationKey = $@"{target.Applications}\{applicationName}";

    /// <summary>Gets the key that describes what the application can open.</summary>
    private string CapabilitiesKey => $@"{_applicationKey}\Capabilities";

    /// <summary>Writes all values.</summary>
    internal void Write()
    {
        foreach (var value in GetValues())
        {
            AssociationKeys.Write(value.Key.Path, value.Key.Name, value.Value);
        }

        target.NotifyChanged();
    }

    /// <summary>Checks whether all values are in the registry.</summary>
    /// <returns><see langword="true"/> when <see cref="Write"/> would change nothing.</returns>
    internal bool IsComplete()
    {
        foreach (var value in GetValues())
        {
            if (!AssociationKeys.HasValue(value.Key.Path, value.Key.Name, value.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Removes the values that belong to this application.</summary>
    internal void Remove()
    {
        var isRemoved = true;
        foreach (var handler in handlers)
        {
            isRemoved &= Remove(handler);
        }

        // Another copy of the application still uses the list when one of its file types stays.
        if (isRemoved && IsOwnDescription())
        {
            AssociationKeys.DeleteTree(CapabilitiesKey);
            AssociationKeys.DeleteEmpty(_applicationKey);
            if (IsSame(AssociationKeys.ReadText(target.RegisteredApplications, applicationName), CapabilitiesKey))
            {
                AssociationKeys.DeleteValue(target.RegisteredApplications, applicationName);
            }
        }

        target.NotifyChanged();
    }

    /// <summary>
    /// Gets the values that the application needs, in the order in which they are written. Defaults of other applications are not among them.
    /// </summary>
    /// <returns>The content by path and name. A null content means that only the name counts.</returns>
    /// <remarks>
    /// All URI schemes come before the programmatic identifiers. When the program moved and the repair stops, the identifiers still have the earlier
    /// command, by which the next repair finds the schemes that are left.
    /// </remarks>
    internal Dictionary<(string Path, string Name), string?> GetValues()
    {
        var values = new Dictionary<(string Path, string Name), string?>();
        foreach (var handler in handlers)
        {
            var key = GetClassKey(handler.Name);
            if (!AssociationName.IsExtension(handler.Name) && IsSchemeAvailable(handler, key))
            {
                AddClass(values, key, handler);
            }
        }

        foreach (var handler in handlers)
        {
            AddClass(values, GetClassKey(handler.ProgramId), handler);
            values[(GetListKey(handler), handler.Name)] = handler.ProgramId;
            if (AssociationName.IsExtension(handler.Name))
            {
                AddExtension(values, GetClassKey(handler.Name), handler);
            }
        }

        values[(CapabilitiesKey, "ApplicationName")] = applicationName;
        values[(CapabilitiesKey, "ApplicationDescription")] = description;
        values[(target.RegisteredApplications, applicationName)] = CapabilitiesKey;
        return values;
    }

    /// <summary>Checks whether two commands or identifiers are the same. Windows does not distinguish the case of paths and keys.</summary>
    /// <param name="text">The text in the registry, or null.</param>
    /// <param name="other">The other text, or null.</param>
    /// <returns><see langword="true"/> when both exist and are equal.</returns>
    private static bool IsSame(string? text, string? other) => text is not null && string.Equals(text, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Adds the values of a file class. The command comes first, because the removal knows the key by it, also when a later value cannot be written.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <param name="path">The key of the file class.</param>
    /// <param name="handler">The file type or URI scheme.</param>
    private static void AddClass(Dictionary<(string Path, string Name), string?> values, string path, AssociationHandler handler)
    {
        var isScheme = !AssociationName.IsExtension(handler.Name);
        values[(path + CommandKey, DefaultValue)] = handler.Command;
        values[(path, DefaultValue)] = isScheme ? $"URL:{handler.Description}" : handler.Description;
        if (isScheme)
        {
            values[(path, ProtocolValue)] = string.Empty;
        }

        values[(path + IconKey, DefaultValue)] = handler.Icon;
    }

    /// <summary>
    /// Adds the values of an extension. The application becomes the default one only when no application has the extension, for the current user or for
    /// all users. The default of this application needs no second write.
    /// </summary>
    /// <param name="values">The values.</param>
    /// <param name="key">The key of the extension.</param>
    /// <param name="handler">The file type.</param>
    private static void AddExtension(Dictionary<(string Path, string Name), string?> values, string key, AssociationHandler handler)
    {
        values[(key + OpenWithKey, handler.ProgramId)] = null;
        if (IsExtensionAvailable(Registry.CurrentUser, key, handler.ProgramId)
            && IsExtensionAvailable(Registry.LocalMachine, $@"{MachineClasses}\{handler.Name}", handler.ProgramId))
        {
            values[(key, DefaultValue)] = handler.ProgramId;
        }
    }

    /// <summary>
    /// Checks whether an extension has no default and no other application in its list. Many applications only add themselves to the list, and Windows
    /// then opens the files with them.
    /// </summary>
    /// <param name="hive">The root.</param>
    /// <param name="key">The key of the extension.</param>
    /// <param name="programId">The programmatic identifier of this application.</param>
    /// <returns><see langword="true"/> when the extension belongs to no application here.</returns>
    private static bool IsExtensionAvailable(RegistryKey hive, string key, string programId) =>
        AssociationKeys.Read(hive, key, DefaultValue) is null or ""
        && Array.TrueForAll(AssociationKeys.GetValueNames(hive, key + OpenWithKey), name => name.Length == 0 || IsSame(name, programId));

    /// <summary>
    /// Deletes a file class or URI scheme. The command goes after the other values, because the next call knows the key by it when this one stops.
    /// </summary>
    /// <param name="key">The key.</param>
    private static void DeleteClass(string key)
    {
        AssociationKeys.DeleteValue(key, DefaultValue);
        AssociationKeys.DeleteValue(key, ProtocolValue);
        AssociationKeys.DeleteTree(key);
    }

    /// <summary>Gets the key of a file class, extension or URI scheme.</summary>
    /// <param name="name">The programmatic identifier, extension or scheme.</param>
    /// <returns>The path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string GetClassKey(string name) => $@"{target.Classes}\{name}";

    /// <summary>Gets the key with the list of the extensions or of the URI schemes of this application.</summary>
    /// <param name="handler">The file type or URI scheme.</param>
    /// <returns>The path.</returns>
    private string GetListKey(AssociationHandler handler) => CapabilitiesKey + (AssociationName.IsExtension(handler.Name) ? ExtensionsKey : SchemesKey);

    /// <summary>
    /// Checks whether no application has a URI scheme, or this one has it. A scheme with values but without a command also belongs to an application,
    /// which has its command below another key. After the program moved, the scheme still has the command that is registered for the programmatic
    /// identifier.
    /// </summary>
    /// <param name="handler">The URI scheme.</param>
    /// <param name="key">The key of the URI scheme.</param>
    /// <returns><see langword="true"/> when the application can write the scheme.</returns>
    private bool IsSchemeAvailable(AssociationHandler handler, string key)
    {
        if (!AssociationKeys.HasContent(key))
        {
            return !AssociationKeys.Exists(Registry.LocalMachine, $@"{MachineClasses}\{handler.Name}");
        }

        var command = AssociationKeys.ReadText(key + CommandKey, DefaultValue);
        return IsSame(command, handler.Command) || IsSame(command, AssociationKeys.ReadText(GetClassKey(handler.ProgramId) + CommandKey, DefaultValue));
    }

    /// <summary>
    /// Checks whether the description of the application in the registry is its own one. Another application with the same name has other programmatic
    /// identifiers in its lists.
    /// </summary>
    /// <returns><see langword="true"/> when a list has an entry of this application, or when there are no entries.</returns>
    private bool IsOwnDescription() =>
        Array.Exists(handlers, handler => IsSame(AssociationKeys.ReadText(GetListKey(handler), handler.Name), handler.ProgramId))
        || (!AssociationKeys.HasContent(CapabilitiesKey + ExtensionsKey) && !AssociationKeys.HasContent(CapabilitiesKey + SchemesKey));

    /// <summary>Checks whether another application of the current user registered that it opens a URI scheme.</summary>
    /// <param name="scheme">The scheme.</param>
    /// <returns><see langword="true"/> when another application needs the key of the scheme.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsUsedByOther(string scheme) => Array.Exists(
        AssociationKeys.GetValueNames(Registry.CurrentUser, target.RegisteredApplications),
        name => !IsSame(name, applicationName)
            && AssociationKeys.ReadText(target.RegisteredApplications, name) is { } path
            && AssociationKeys.ReadText(path + SchemesKey, scheme) is not null);

    /// <summary>Removes the values of a file type or URI scheme.</summary>
    /// <param name="handler">The file type or URI scheme.</param>
    /// <returns><see langword="false"/> when it is registered with another command, so that nothing was removed.</returns>
    private bool Remove(AssociationHandler handler)
    {
        var programKey = GetClassKey(handler.ProgramId);
        var command = AssociationKeys.ReadText(programKey + CommandKey, DefaultValue);
        if (command is not null && !IsSame(command, handler.Command))
        {
            return false;
        }

        // A registration that stopped before its first value leaves empty keys.
        if (command is not null || !AssociationKeys.HasContent(programKey))
        {
            DeleteClass(programKey);
        }

        var key = GetClassKey(handler.Name);
        if (!AssociationName.IsExtension(handler.Name))
        {
            RemoveScheme(key, handler);
            return true;
        }

        AssociationKeys.DeleteValue(key + OpenWithKey, handler.ProgramId);
        if (IsSame(AssociationKeys.ReadText(key, DefaultValue), handler.ProgramId))
        {
            AssociationKeys.DeleteValue(key, DefaultValue);
        }

        AssociationKeys.DeleteEmpty(key);
        return true;
    }

    /// <summary>
    /// Removes a URI scheme that has the command of this application. The name and the value <c>URL Protocol</c> stay when another application also
    /// opens the scheme, because Windows does not start any application without them.
    /// </summary>
    /// <param name="key">The key of the URI scheme.</param>
    /// <param name="handler">The URI scheme.</param>
    private void RemoveScheme(string key, AssociationHandler handler)
    {
        if (!IsSame(AssociationKeys.ReadText(key + CommandKey, DefaultValue), handler.Command) && AssociationKeys.HasContent(key))
        {
            return;
        }

        if (!IsUsedByOther(handler.Name))
        {
            DeleteClass(key);
            return;
        }

        if (AssociationKeys.HasValue(key + IconKey, DefaultValue, handler.Icon))
        {
            AssociationKeys.DeleteValue(key + IconKey, DefaultValue);
        }

        AssociationKeys.DeleteTree(key + OpenKey);
        AssociationKeys.DeleteEmpty(key + VerbsKey);
    }
}
