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

    /// <summary>The path of the command below a file class.</summary>
    private const string CommandKey = VerbsKey + @"\open\command";

    /// <summary>The path of the list of file types below an extension.</summary>
    private const string OpenWithKey = @"\OpenWithProgids";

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
        if (isRemoved)
        {
            AssociationKeys.DeleteTree(CapabilitiesKey);
            AssociationKeys.DeleteEmpty(_applicationKey);
            AssociationKeys.DeleteValue(target.RegisteredApplications, applicationName);
        }

        target.NotifyChanged();
    }

    /// <summary>Checks whether two commands start the same program. Windows does not distinguish the case of paths.</summary>
    /// <param name="command">The command in the registry, or null.</param>
    /// <param name="other">The other command, or null.</param>
    /// <returns><see langword="true"/> when both exist and are equal.</returns>
    private static bool IsSame(string? command, string? other) => command is not null && string.Equals(command, other, StringComparison.OrdinalIgnoreCase);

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
            values[(path, "URL Protocol")] = string.Empty;
        }

        values[($@"{path}\DefaultIcon", DefaultValue)] = handler.Icon;
    }

    /// <summary>Checks whether an extension has no default yet, or the one of this application.</summary>
    /// <param name="handler">The file type.</param>
    /// <param name="key">The key of the extension.</param>
    /// <returns><see langword="true"/> when the application can set the default.</returns>
    private static bool IsExtensionAvailable(AssociationHandler handler, string key)
    {
        var current = AssociationKeys.ReadText(key, DefaultValue) ?? AssociationKeys.Read(Registry.LocalMachine, $@"{MachineClasses}\{handler.Name}", DefaultValue) as string;
        return string.IsNullOrEmpty(current) || string.Equals(current, handler.ProgramId, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Gets the key of a file class, extension or URI scheme.</summary>
    /// <param name="name">The programmatic identifier, extension or scheme.</param>
    /// <returns>The path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string GetClassKey(string name) => $@"{target.Classes}\{name}";

    /// <summary>Gets the values that the application needs now. Defaults of other applications are not among them.</summary>
    /// <returns>The content by path and name. A null content means that only the name counts.</returns>
    private Dictionary<(string Path, string Name), string?> GetValues()
    {
        var values = new Dictionary<(string Path, string Name), string?>();
        foreach (var handler in handlers)
        {
            AddClass(values, GetClassKey(handler.ProgramId), handler);
            var key = GetClassKey(handler.Name);
            if (AssociationName.IsExtension(handler.Name))
            {
                values[(key + OpenWithKey, handler.ProgramId)] = null;
                values[($@"{CapabilitiesKey}\FileAssociations", handler.Name)] = handler.ProgramId;
                if (IsExtensionAvailable(handler, key))
                {
                    values[(key, DefaultValue)] = handler.ProgramId;
                }

                continue;
            }

            values[($@"{CapabilitiesKey}\UrlAssociations", handler.Name)] = handler.ProgramId;
            if (IsSchemeAvailable(handler, key))
            {
                AddClass(values, key, handler);
            }
        }

        values[(CapabilitiesKey, "ApplicationName")] = applicationName;
        values[(CapabilitiesKey, "ApplicationDescription")] = description;
        values[(target.RegisteredApplications, applicationName)] = CapabilitiesKey;
        return values;
    }

    /// <summary>
    /// Checks whether no application has a URI scheme, or this one has it. A key without verbs opens nothing, so it belongs to no application.
    /// After the program moved, the scheme still has the command that is registered for the programmatic identifier.
    /// </summary>
    /// <param name="handler">The URI scheme.</param>
    /// <param name="key">The key of the URI scheme.</param>
    /// <returns><see langword="true"/> when the application can write the scheme.</returns>
    private bool IsSchemeAvailable(AssociationHandler handler, string key)
    {
        if (!AssociationKeys.Exists(key + VerbsKey))
        {
            return !AssociationKeys.Exists(Registry.LocalMachine, $@"{MachineClasses}\{handler.Name}");
        }

        var command = AssociationKeys.ReadText(key + CommandKey, DefaultValue);
        return IsSame(command, handler.Command) || IsSame(command, AssociationKeys.ReadText(GetClassKey(handler.ProgramId) + CommandKey, DefaultValue));
    }

    /// <summary>Removes the values of a file type or URI scheme.</summary>
    /// <param name="handler">The file type or URI scheme.</param>
    /// <returns><see langword="false"/> when it is registered with another command, so that nothing was removed.</returns>
    private bool Remove(AssociationHandler handler)
    {
        var programKey = GetClassKey(handler.ProgramId);
        if (AssociationKeys.ReadText(programKey + CommandKey, DefaultValue) is { } command)
        {
            if (!IsSame(command, handler.Command))
            {
                return false;
            }

            AssociationKeys.DeleteTree(programKey);
        }

        var key = GetClassKey(handler.Name);
        if (!AssociationName.IsExtension(handler.Name))
        {
            if (IsSame(AssociationKeys.ReadText(key + CommandKey, DefaultValue), handler.Command))
            {
                AssociationKeys.DeleteTree(key);
            }

            return true;
        }

        AssociationKeys.DeleteValue(key + OpenWithKey, handler.ProgramId);
        if (string.Equals(AssociationKeys.ReadText(key, DefaultValue), handler.ProgramId, StringComparison.OrdinalIgnoreCase))
        {
            AssociationKeys.DeleteValue(key, DefaultValue);
        }

        AssociationKeys.DeleteEmpty(key);
        return true;
    }
}
