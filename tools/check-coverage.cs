// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Merges the Cobertura reports of every test run, prints the uncovered lines and branches, and fails below the minimum
// or when a published package is missing from the reports.
// Usage: dotnet run tools/check-coverage.cs -- <reports folder> [minimum percentage, 100 by default]
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args.Length is 0 or > 2)
{
    Console.Error.WriteLine("Usage: dotnet run tools/check-coverage.cs -- <reports folder> [minimum percentage]");
    return 2;
}

var minimum = args.Length > 1 ? double.Parse(args[1], CultureInfo.InvariantCulture) : 100D;
var reports = Directory.GetFiles(args[0], "*.cobertura.xml", SearchOption.AllDirectories);
if (reports.Length == 0)
{
    Console.Error.WriteLine($"No *.cobertura.xml report was found in {Path.GetFullPath(args[0])}.");
    return 2;
}

// A line counts as covered when any run reached it, because each framework compiles a different part of the sources.
var packages = new SortedDictionary<string, SortedDictionary<string, SortedDictionary<int, Line>>>(StringComparer.Ordinal);
foreach (var package in reports.SelectMany(static report => XDocument.Load(report).Descendants("package")))
{
    var files = GetOrAdd(packages, Text(package, "name"));
    foreach (var type in package.Descendants("class"))
    {
        var lines = GetOrAdd(files, RelativePath(Text(type, "filename")));
        foreach (var element in type.Elements("lines").Elements("line"))
        {
            var number = int.Parse(Text(element, "number"), CultureInfo.InvariantCulture);
            var line = Line.Parse(element);
            lines[number] = lines.TryGetValue(number, out var known) ? known.Merge(line) : line;
        }
    }
}

string[] published =
[
    "CP.ReactiveUI.Primitives.Windows",
    "CP.ReactiveUI.Primitives.Windows.Core",
    "CP.ReactiveUI.Primitives.Windows.Integrations",
    "CP.ReactiveUI.Primitives.Windows.Reactive",
];
var missing = published.Where(name => !packages.ContainsKey(name)).ToArray();
if (missing.Length > 0)
{
    Console.Error.WriteLine($"The reports have no coverage for {string.Join(", ", missing)}.");
    return 1;
}

var summary = new StringBuilder("| Package | Lines | Branches |\n|---|---|---|\n");
var passed = true;
foreach (var (package, files) in packages)
{
    var all = files.Values.SelectMany(static lines => lines.Values).ToArray();
    var covered = all.Count(static line => line.IsHit);
    var branches = all.Sum(static line => line.Branches);
    var coveredBranches = all.Sum(static line => line.CoveredBranches);
    var (lineRate, branchRate) = (Rate(covered, all.Length), Rate(coveredBranches, branches));
    passed &= lineRate >= minimum && branchRate >= minimum;
    Console.WriteLine($"{package}: lines {covered}/{all.Length} ({Percent(lineRate)}), branches {coveredBranches}/{branches} ({Percent(branchRate)})");
    summary.Append(CultureInfo.InvariantCulture, $"| {package} | {Percent(lineRate)} ({covered}/{all.Length}) | {Percent(branchRate)} ({coveredBranches}/{branches}) |\n");
    foreach (var (file, lines) in files)
    {
        var missed = Ranges(lines.Where(static line => !line.Value.IsHit).Select(static line => line.Key));
        var partial = lines
            .Where(static line => line.Value.IsHit && line.Value.CoveredBranches < line.Value.Branches)
            .Select(static line => $"{line.Key} ({line.Value.CoveredBranches}/{line.Value.Branches})")
            .ToArray();
        if (missed.Count + partial.Length > 0)
        {
            Console.WriteLine($"  {file}: lines [{string.Join(", ", missed)}], branches [{string.Join(", ", partial)}]");
        }
    }
}

if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summaryPath)
{
    File.AppendAllText(summaryPath, summary.ToString());
}

Console.WriteLine(passed ? $"Coverage is at least {Percent(minimum)}." : $"Coverage is below {Percent(minimum)}.");
return passed ? 0 : 1;

static T GetOrAdd<T>(SortedDictionary<string, T> items, string key)
    where T : new()
{
    if (!items.TryGetValue(key, out var item))
    {
        items[key] = item = new();
    }

    return item;
}

static string Text(XElement element, string name) =>
    element.Attribute(name)?.Value ?? throw new InvalidDataException($"A <{element.Name}> element has no {name} attribute.");

static string RelativePath(string path)
{
    var normalized = path.Replace('\\', '/');
    var source = normalized.LastIndexOf("/src/", StringComparison.Ordinal);
    return source < 0 ? normalized : normalized[(source + 1)..];
}

static double Rate(int covered, int total) => total == 0 ? 100D : 100D * covered / total;

// Rounds down, so that 99.999% is never shown as 100%.
static string Percent(double rate) => (Math.Floor(rate * 100D) / 100D).ToString("0.00", CultureInfo.InvariantCulture) + "%";

static List<string> Ranges(IEnumerable<int> numbers)
{
    List<string> ranges = [];
    var (first, last) = (0, 0);
    foreach (var number in numbers.Append(int.MaxValue))
    {
        if (first != 0 && number == last + 1)
        {
            last = number;
            continue;
        }

        if (first != 0)
        {
            ranges.Add(first == last ? $"{first}" : $"{first}-{last}");
        }

        (first, last) = (number, number);
    }

    return ranges;
}

/// <summary>The merged coverage of one source line.</summary>
/// <param name="IsHit">Whether a test reached the line.</param>
/// <param name="CoveredBranches">The number of branches taken.</param>
/// <param name="Branches">The number of branches.</param>
internal readonly partial record struct Line(bool IsHit, int CoveredBranches, int Branches)
{
    /// <summary>Reads a Cobertura line element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The coverage of the line.</returns>
    public static Line Parse(XElement element)
    {
        var condition = ConditionPattern().Match(element.Attribute("condition-coverage")?.Value ?? string.Empty);
        return new(
            element.Attribute("hits")?.Value is not (null or "0"),
            condition.Success ? int.Parse(condition.Groups[1].ValueSpan, CultureInfo.InvariantCulture) : 0,
            condition.Success ? int.Parse(condition.Groups[2].ValueSpan, CultureInfo.InvariantCulture) : 0);
    }

    /// <summary>Combines the coverage of two runs.</summary>
    /// <param name="other">The other run.</param>
    /// <returns>The combined coverage.</returns>
    public Line Merge(Line other) =>
        new(IsHit || other.IsHit, Math.Max(CoveredBranches, other.CoveredBranches), Math.Max(Branches, other.Branches));

    /// <summary>Matches the taken and total branch counts, such as <c>50% (1/2)</c>.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"\((\d+)/(\d+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex ConditionPattern();
}
