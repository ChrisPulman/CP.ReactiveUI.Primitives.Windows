// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Usage: dotnet run tools/export-wiki.cs -- <wiki checkout>
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

internal static partial class Program
{
    private const string Repository = "https://github.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows";
    private const string Wiki = Repository + "/wiki";
    private const string Assets = "https://raw.githubusercontent.com/ChrisPulman/CP.ReactiveUI.Primitives.Windows/main/assets/";

    private static int Main(string[] args)
    {
        if (args is not [var destination] || string.IsNullOrWhiteSpace(destination) || destination is "--help" or "-h")
        {
            Console.Error.WriteLine("Usage: dotnet run tools/export-wiki.cs -- <wiki checkout>");
            return args is ["--help" or "-h"] ? 0 : 1;
        }

        try
        {
            var pages = ReadPages();
            pages.Add("_Sidebar", BuildSidebar(pages));
            pages.Add("_Footer", $"[Package guide]({Wiki}) · [API reference]({Wiki}/API-reference) · [Repository]({Repository})");
            ValidateLinks(pages);

            Directory.CreateDirectory(destination);
            foreach (var (name, content) in pages)
            {
                File.WriteAllText(Path.Combine(destination, name + ".md"), content.TrimEnd() + "\n");
            }

            Console.WriteLine($"Exported {pages.Count} Markdown files to {destination}");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static Dictionary<string, string> ReadPages([CallerFilePath] string file = "")
    {
        var root = Path.GetFullPath("..", Path.GetDirectoryName(file)!);
        var readme = File.ReadAllText(Path.Combine(root, "README.md")).ReplaceLineEndings("\n");
        var pages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Home"] = readme.Replace("=\"assets/", "=\"" + Assets)
                .Replace($"[User guide]({Wiki})", $"[Getting started]({Wiki}/Getting-started)"),
        };

        var guides = new DirectoryInfo(Path.Combine(root, "docs")).GetFiles("*.md");
        var names = guides.ToDictionary(guide => guide.Name, guide => PageName(guide.Name), StringComparer.OrdinalIgnoreCase);
        foreach (var guide in guides)
        {
            // Individual type references stay in the repository to keep wiki search focused on guides.
            var content = File.ReadAllText(guide.FullName).ReplaceLineEndings("\n")
                .Replace("=\"../assets/", "=\"" + Assets)
                .Replace("href=\"../README.md\"", $"href=\"{Wiki}\"")
                .Replace("](api/", $"]({Repository}/blob/main/docs/api/");
            pages.Add(names[guide.Name], GuideLink().Replace(content, match =>
            {
                var target = match.Groups[1].Value;
                return names.TryGetValue(target, out var name)
                    ? $"]({Wiki}/{name}"
                    : throw new InvalidDataException($"{guide.Name} links to unknown guide {target}");
            }));
        }

        return pages;
    }

    private static string PageName(string file) => file switch
    {
        "README.md" => "Feature-guide",
        "api-reference-generated.md" => "API-reference",
        _ => char.ToUpperInvariant(file[0]) + Path.GetFileNameWithoutExtension(file)[1..],
    };

    private static string BuildSidebar(Dictionary<string, string> pages)
    {
        (string Label, string[] Names)[] sections =
        [
            ("Start here", ["Getting-started", "Observables", "Upgrading", "API-reference"]),
            ("Desktop and input", ["Appearance-and-windows", "Window-recipes", "Messages-and-clipboard", "Input", "Input-recipes"]),
            ("Shell and taskbar", ["Files-and-shell", "Shell-recipes", "Notifications-and-app-bars", "Taskbar-and-jump-lists", "Desktop-recipes"]),
            ("Application and system", ["Application-lifecycle", "Power-and-recovery", "Processes", "Audio-and-networks", "Windows-system-monitoring", "System-and-security", "System-recipes"]),
            ("Native APIs", ["Core", "Integrations"]),
        ];

        var lines = new List<string> { $"[Home]({Wiki}) · [Feature guide]({Wiki}/Feature-guide)" };
        foreach (var (label, names) in sections)
        {
            lines.AddRange(["", $"**{label}**", ""]);
            foreach (var name in names)
            {
                var title = Title().Match(pages.GetValueOrDefault(name, "")).Groups[1].Value;
                if (title.Length == 0)
                {
                    throw new InvalidDataException($"Missing page or title for {name}");
                }

                lines.Add($"- [{title}]({Wiki}/{name})");
            }
        }

        return string.Join('\n', lines);
    }

    private static void ValidateLinks(Dictionary<string, string> pages)
    {
        var anchors = pages.ToDictionary(page => page.Key, page =>
            Heading().Matches(page.Value).Select(match =>
                Punctuation().Replace(match.Groups[1].Value.Trim(), "").Replace(' ', '-'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        foreach (var (name, content) in pages)
        {
            foreach (Match link in WikiLink().Matches(content))
            {
                var target = link.Groups[1].Success ? link.Groups[1].Value : name;
                var anchor = link.Groups[2].Value;
                if (!anchors.TryGetValue(target, out var headings))
                {
                    errors.Add($"{name} links to missing page {target}");
                }
                else if (anchor.Length > 0 && !headings.Contains(anchor))
                {
                    errors.Add($"{name} links to missing heading {target}#{anchor}");
                }
            }
        }

        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
    }

    [GeneratedRegex(@"\]\(([A-Za-z0-9-]+\.md)(?=[)#])")]
    private static partial Regex GuideLink();

    [GeneratedRegex(@"^# (.+)$", RegexOptions.Multiline)]
    private static partial Regex Title();

    [GeneratedRegex(@"^#+ (.+)$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"[^\w -]")]
    private static partial Regex Punctuation();

    [GeneratedRegex(@"\]\((?:https://github\.com/ChrisPulman/CP\.ReactiveUI\.Primitives\.Windows/wiki/([\w-]+))?(?:#([\w-]+))?\)")]
    private static partial Regex WikiLink();
}
