// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Reads how an assembly declares its native functions, without calling them.</summary>
internal static class NativeImportMetadata
{
    /// <summary>The attribute data that enables the last-error code of a generated import.</summary>
    private const string SetLastErrorEnabled = "SetLastError\u0001";

    /// <summary>Reads the names of the native functions that an assembly imports.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The function names.</returns>
    internal static List<string> ReadEntryPoints(Assembly assembly)
    {
        using PEReader image = new(File.OpenRead(assembly.Location));
        var metadata = image.GetMetadataReader();
        List<string> entryPoints = new();
        foreach (var handle in metadata.MethodDefinitions)
        {
            var import = metadata.GetMethodDefinition(handle).GetImport();
            if (!import.Name.IsNil)
            {
                entryPoints.Add(metadata.GetString(import.Name));
            }
        }

        return entryPoints;
    }

    /// <summary>Reads the names of the methods whose generated import keeps the last-error code.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The method names.</returns>
    internal static List<string> ReadMethodsThatKeepTheLastError(Assembly assembly)
    {
        using PEReader image = new(File.OpenRead(assembly.Location));
        var metadata = image.GetMetadataReader();
        List<string> methods = new();
        foreach (var handle in metadata.MethodDefinitions)
        {
            var method = metadata.GetMethodDefinition(handle);
            foreach (var attribute in method.GetCustomAttributes())
            {
                var data = metadata.GetBlobBytes(metadata.GetCustomAttribute(attribute).Value);
                if (Encoding.UTF8.GetString(data).Contains(SetLastErrorEnabled, StringComparison.Ordinal))
                {
                    methods.Add(metadata.GetString(method.Name));
                }
            }
        }

        return methods;
    }
}
#endif
