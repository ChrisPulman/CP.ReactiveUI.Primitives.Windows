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

/// <summary>Reads and changes values of the current user in the registry.</summary>
internal static class AssociationKeys
{
    /// <summary>Checks whether a key exists.</summary>
    /// <param name="path">The path below <c>HKEY_CURRENT_USER</c>.</param>
    /// <returns><see langword="true"/> when the key exists.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Exists(string path) => Exists(Registry.CurrentUser, path);

    /// <summary>Checks whether a key exists.</summary>
    /// <param name="hive">The root.</param>
    /// <param name="path">The path below the root.</param>
    /// <returns><see langword="true"/> when the key exists.</returns>
    internal static bool Exists(RegistryKey hive, string path)
    {
        using var key = hive.OpenSubKey(path);
        return key is not null;
    }

    /// <summary>Checks whether a key of the current user has a value, also in a key below it.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="false"/> when the key does not exist, or when there are only empty keys.</returns>
    internal static bool HasContent(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return HasContent(key);
    }

    /// <summary>Gets the names of the values in a key.</summary>
    /// <param name="hive">The root.</param>
    /// <param name="path">The path below the root.</param>
    /// <returns>The names, of which none exist without the key.</returns>
    internal static string[] GetValueNames(RegistryKey hive, string path)
    {
        using var key = hive.OpenSubKey(path);
        return key?.GetValueNames() ?? [];
    }

    /// <summary>Reads a value.</summary>
    /// <param name="hive">The root.</param>
    /// <param name="path">The path below the root.</param>
    /// <param name="name">The name of the value, or an empty text for the default value.</param>
    /// <returns>The value, or null when it does not exist.</returns>
    internal static object? Read(RegistryKey hive, string path, string name)
    {
        using var key = hive.OpenSubKey(path);
        return key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
    }

    /// <summary>Reads a text of the current user.</summary>
    /// <param name="path">The path.</param>
    /// <param name="name">The name of the value, or an empty text for the default value.</param>
    /// <returns>The text, or null when there is no text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string? ReadText(string path, string name) => Read(Registry.CurrentUser, path, name) as string;

    /// <summary>Checks whether a value of the current user has the expected content.</summary>
    /// <param name="path">The path.</param>
    /// <param name="name">The name of the value, or an empty text for the default value.</param>
    /// <param name="text">The expected text, or null when only the name counts.</param>
    /// <returns><see langword="true"/> when the value is as expected.</returns>
    internal static bool HasValue(string path, string name, string? text)
    {
        var value = Read(Registry.CurrentUser, path, name);
        return text is null ? value is not null : text == value as string;
    }

    /// <summary>Writes a value of the current user.</summary>
    /// <param name="path">The path. A missing key is created.</param>
    /// <param name="name">The name of the value, or an empty text for the default value.</param>
    /// <param name="text">The text, or null for a value without content.</param>
    internal static void Write(string path, string name, string? text)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        if (text is null)
        {
            key.SetValue(name, Array.Empty<byte>(), RegistryValueKind.None);
            return;
        }

        key.SetValue(name, text, RegistryValueKind.String);
    }

    /// <summary>
    /// Deletes a key of the current user with everything below it. The method of .NET does nothing and reports nothing when this process may not
    /// change a key, so each key is opened before.
    /// </summary>
    /// <param name="path">The path.</param>
    internal static void DeleteTree(string path)
    {
        string[] names;
        using (var key = Registry.CurrentUser.OpenSubKey(path, writable: true))
        {
            names = key?.GetSubKeyNames() ?? [];
        }

        foreach (var name in names)
        {
            DeleteTree($@"{path}\{name}");
        }

        // DeleteSubKey has a wrong exception for a key that another program creates below this one at this moment.
        Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
    }

    /// <summary>Deletes a value of the current user, and then its key when nothing else is in it.</summary>
    /// <param name="path">The path.</param>
    /// <param name="name">The name of the value, or an empty text for the default value.</param>
    internal static void DeleteValue(string path, string name)
    {
        using (var key = Registry.CurrentUser.OpenSubKey(path, writable: true))
        {
            key?.DeleteValue(name, throwOnMissingValue: false);
        }

        DeleteEmpty(path);
    }

    /// <summary>Deletes a key of the current user that has no values and no subkeys.</summary>
    /// <param name="path">The path.</param>
    internal static void DeleteEmpty(string path)
    {
        bool isEmpty;
        using (var key = Registry.CurrentUser.OpenSubKey(path))
        {
            isEmpty = key is { ValueCount: 0, SubKeyCount: 0 };
        }

        if (isEmpty)
        {
            Registry.CurrentUser.DeleteSubKey(path, throwOnMissingSubKey: false);
        }
    }

    /// <summary>Checks whether a key has a value, also in a key below it.</summary>
    /// <param name="key">The key, or null when it does not exist.</param>
    /// <returns><see langword="true"/> when there is a value.</returns>
    private static bool HasContent(RegistryKey? key)
    {
        if (key is null)
        {
            return false;
        }

        if (key.ValueCount > 0)
        {
            return true;
        }

        foreach (var name in key.GetSubKeyNames())
        {
            using var child = key.OpenSubKey(name);
            if (HasContent(child))
            {
                return true;
            }
        }

        return false;
    }
}
