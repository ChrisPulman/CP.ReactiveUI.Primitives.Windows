// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

/// <summary>Writes the package readme: nuget.org shows Markdown images with absolute addresses, but no HTML.</summary>
public sealed class CreatePackageReadme : Task
{
    /// <summary>Finds a picture element.</summary>
    private static readonly Regex Picture = new(@"<picture>.*?<img alt=""(?<text>[^""]*)"" src=""(?<path>[^""]*)""[^>]*>\s*</picture>", RegexOptions.Singleline);

    /// <summary>Finds what nuget.org does not show.</summary>
    private static readonly Regex Unsupported = new(@"</?(picture|source|img|p|div|a)\b[^>]*>|!\[[^\]]*\]\((?!https://)[^)]*\)", RegexOptions.IgnoreCase);

    /// <summary>Gets or sets the readme of the repository.</summary>
    [Required]
    public string Source { get; set; }

    /// <summary>Gets or sets the readme to write.</summary>
    [Required]
    public string Destination { get; set; }

    /// <summary>Gets or sets the address of the repository files, with a slash at the end.</summary>
    [Required]
    public string FileAddress { get; set; }

    /// <summary>Replaces each picture element with its fallback image.</summary>
    /// <returns>True when nuget.org can show the whole readme.</returns>
    public override bool Execute()
    {
        var readme = Picture.Replace(File.ReadAllText(Source), match => "![" + match.Groups["text"].Value + "](" + FileAddress + match.Groups["path"].Value + ")");
        foreach (Match match in Unsupported.Matches(Regex.Replace(readme, @"^```.*?^```|`[^`\n]*`", string.Empty, RegexOptions.Singleline | RegexOptions.Multiline)))
        {
            Log.LogError("PackageReadme", "CPSI0002", null, Source, 0, 0, 0, 0, "nuget.org does not show this part of the readme: " + match.Value);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Destination));
        File.WriteAllText(Destination, readme, new UTF8Encoding(false));
        return !Log.HasLoggedErrors;
    }
}
