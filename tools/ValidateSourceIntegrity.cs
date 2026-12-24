// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

/// <summary>Fails the build when a source or configuration file is empty or contains merge-conflict markers.</summary>
public sealed class ValidateSourceIntegrity : Task
{
    /// <summary>The file extensions that are checked.</summary>
    private static readonly string[] CheckedExtensions = [".cs", ".csproj", ".props", ".targets", ".sln", ".slnx"];

    /// <summary>The directory names that never contain repository sources.</summary>
    private static readonly string[] ExcludedDirectories =
        [".git", ".codex-diagnostics", ".codex-recovery", ".codex-tools", "artifacts", "TestResults", "bin", "obj"];

    /// <summary>The line prefixes that identify an unresolved merge conflict.</summary>
    private static readonly string[] ConflictMarkers = ["<<<<<<< ", "=======", ">>>>>>> "];

    /// <summary>Gets or sets the repository root directory.</summary>
    [Required]
    public string RepositoryRoot { get; set; }

    /// <summary>Checks every tracked source and configuration file below the repository root.</summary>
    /// <returns>True when no invalid file was found.</returns>
    public override bool Execute()
    {
        Validate(new DirectoryInfo(RepositoryRoot));
        return !Log.HasLoggedErrors;
    }

    /// <summary>Checks one directory and its included subdirectories.</summary>
    /// <param name="directory">The directory to check.</param>
    private void Validate(DirectoryInfo directory)
    {
        foreach (var file in directory.EnumerateFiles())
        {
            if (Array.IndexOf(CheckedExtensions, file.Extension.ToLowerInvariant()) >= 0)
            {
                Validate(file);
            }
        }

        foreach (var child in directory.EnumerateDirectories())
        {
            if (!Array.Exists(ExcludedDirectories, name => string.Equals(name, child.Name, StringComparison.OrdinalIgnoreCase)))
            {
                Validate(child);
            }
        }
    }

    /// <summary>Checks one file.</summary>
    /// <param name="file">The file to check.</param>
    private void Validate(FileInfo file)
    {
        if (file.Length == 0)
        {
            LogError(file, 0, "Zero-byte source or configuration file detected.");
            return;
        }

        var lineNumber = 0;
        foreach (var line in File.ReadLines(file.FullName))
        {
            lineNumber++;
            if (Array.Exists(ConflictMarkers, marker => line.StartsWith(marker, StringComparison.Ordinal)))
            {
                LogError(file, lineNumber, "Merge-conflict marker detected.");
                return;
            }
        }
    }

    /// <summary>Reports a build error at a file location.</summary>
    /// <param name="file">The invalid file.</param>
    /// <param name="lineNumber">The one-based line number, or zero for the whole file.</param>
    /// <param name="message">The error message.</param>
    private void LogError(FileInfo file, int lineNumber, string message) =>
        Log.LogError("SourceIntegrity", "CPSI0001", null, file.FullName, lineNumber, 0, 0, 0, message);
}
