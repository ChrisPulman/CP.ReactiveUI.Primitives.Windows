#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:package Svg.Skia@3.4.1
#:property PublishAot=false

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Draws the branding pack: SVG sources, PNG and ICO files for light and dark backgrounds.
// Run it from the repository root: dotnet run tools/generate-branding.cs -- <folder with the static Inter font files>
// The words become outlines, so the files need no font. Inter: https://github.com/rsms/inter (SIL Open Font License 1.1).
using System.Globalization;
using System.Text;
using SkiaSharp;
using Svg.Skia;

if (args is not [var fonts])
{
    Console.Error.WriteLine("Usage: dotnet run tools/generate-branding.cs -- <folder with the static Inter font files>");
    return 1;
}

var output = Path.GetFullPath(Path.Combine("assets", "branding"));
Directory.CreateDirectory(output);
Text text = new(fonts);

foreach (var theme in (Theme[])[Theme.Light, Theme.Dark])
{
    Save($"mark-{theme.Name}", Svg(512, 512, Art.Defs(theme), Art.Mark(theme)), 512, 128);
    Save($"logo-{theme.Name}", Svg(1180, 256, Art.Defs(theme), Art.Logo(theme, text)), 1180);
    Save($"hero-{theme.Name}", Svg(1280, 480, Art.Defs(theme), Art.Hero(theme, text, 1280, 480)), 2560);
    Save($"social-preview-{theme.Name}", Svg(1280, 640, Art.Defs(theme), Art.Hero(theme, text, 1280, 640)), 1280);
}

Save("mark-monochrome-black", Svg(512, 512, string.Empty, Art.Monochrome("#000000")), 512);
Save("mark-monochrome-white", Svg(512, 512, string.Empty, Art.Monochrome("#FFFFFF")), 512);
var icon = Svg(512, 512, Art.IconDefs, Art.Icon);
var small = Svg(64, 64, Art.IconDefs, Art.SmallIcon);
Save("icon", icon, 512, 256, 128, 64);
Save("icon-small", small, 32, 24, 16);
WriteIcon(Path.Combine(output, "icon.ico"), [(small, 16), (small, 20), (small, 24), (small, 32), (icon, 48), (icon, 64), (icon, 128), (icon, 256)]);
return 0;

static string Svg(int width, int height, string defs, string body) =>
    $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"CP.ReactiveUI.Primitives.Windows\">\n"
    + (defs.Length == 0 ? string.Empty : $"<defs>\n{defs.Trim()}\n</defs>\n") + body.Trim() + "\n</svg>\n";

void Save(string name, string svg, params int[] widths)
{
    File.WriteAllText(Path.Combine(output, name + ".svg"), svg);
    foreach (var width in widths)
    {
        var suffix = widths.Length == 1 ? string.Empty : $"-{width}";
        File.WriteAllBytes(Path.Combine(output, $"{name}{suffix}.png"), Render(svg, width));
    }
}

static byte[] Render(string svg, int width)
{
    using SKSvg document = new();
    var picture = document.FromSvg(svg) ?? throw new InvalidOperationException("The SVG has no content.");
    var scale = width / picture.CullRect.Width;
    using SKBitmap bitmap = new(new SKImageInfo(width, (int)Math.Round(picture.CullRect.Height * scale), SKColorType.Rgba8888, SKAlphaType.Premul));
    using SKCanvas canvas = new(bitmap);
    canvas.Clear(SKColors.Transparent);
    canvas.Scale(scale);
    canvas.DrawPicture(picture);
    canvas.Flush();
    using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    return data.ToArray();
}

static void WriteIcon(string path, (string Svg, int Size)[] images)
{
    const int DirectorySize = 6;
    const int EntrySize = 16;
    const int FullSize = 256;
    using BinaryWriter writer = new(File.Create(path));
    writer.Write((ushort)0);
    writer.Write((ushort)1);
    writer.Write((ushort)images.Length);
    var files = Array.ConvertAll(images, static image => Render(image.Svg, image.Size));
    var offset = DirectorySize + (EntrySize * images.Length);
    for (var i = 0; i < images.Length; i++)
    {
        var size = (byte)(images[i].Size % FullSize);
        writer.Write(size);
        writer.Write(size);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(files[i].Length);
        writer.Write(offset);
        offset += files[i].Length;
    }

    foreach (var file in files)
    {
        writer.Write(file);
    }
}

/// <summary>The colours for one kind of background.</summary>
internal sealed record Theme(string Name, string FrameFrom, string FrameTo, string Marble, string Ink, string Muted, string PanelFrom, string PanelTo, string PanelEdge, string Card, string CardEdge, string Lane)
{
    /// <summary>The event that stands out in each drawing.</summary>
    internal const string Accent = "#FF5C72";

    /// <summary>Colours for a light background.</summary>
    internal static readonly Theme Light = new("light", "#1D4ED8", "#0EA5E9", "#0B2A6B", "#0B1B3F", "#4A5D85", "#F8FBFF", "#DDEBFF", "#C6DAF7", "#FFFFFF", "#BFD4F5", "#A9C3EA");

    /// <summary>Colours for a dark background.</summary>
    internal static readonly Theme Dark = new("dark", "#5B9BFF", "#4FD8FF", "#EAF4FF", "#F2F7FF", "#A9BCE0", "#0A1228", "#12275A", "#24407F", "#0D1A3A", "#2B4A8F", "#3A5CA6");
}

/// <summary>Turns words into outlines.</summary>
internal sealed class Text(string folder)
{
    /// <summary>The loaded font files.</summary>
    private readonly Dictionary<string, SKTypeface> _faces = [];

    /// <summary>Draws words and returns the path element and the width.</summary>
    internal (string Element, float Width) Draw(string words, string face, float size, float x, float baseline, string fill, float spacing = 0)
    {
        if (!_faces.TryGetValue(face, out var typeface))
        {
            var file = Directory.EnumerateFiles(folder, face + ".*").First();
            typeface = _faces[face] = SKTypeface.FromFile(file) ?? throw new InvalidOperationException($"{file} is not a font.");
        }

        using SKFont font = new(typeface, size) { Subpixel = true, Hinting = SKFontHinting.None };
        using SKPath path = new();
        var left = x;
        foreach (var letter in words)
        {
            var glyph = font.GetGlyph(letter);
            using var outline = font.GetGlyphPath(glyph);
            if (outline is not null)
            {
                path.AddPath(outline, left, baseline);
            }

            left += font.MeasureText([glyph]) + spacing;
        }

        return ($"<path fill=\"{fill}\" d=\"{Art.Shorten(path.ToSvgPathData())}\"/>\n", left - x - spacing);
    }
}

/// <summary>The drawings.</summary>
internal static class Art
{
    /// <summary>The upper part of the window. The frame is open where the stream passes.</summary>
    private const string FrameTop = "M104 232V156A44 44 0 0 1 148 112H364A44 44 0 0 1 408 156V232";

    /// <summary>The lower part of the window.</summary>
    private const string FrameBottom = "M104 320V356A44 44 0 0 0 148 400H364A44 44 0 0 0 408 356V320";

    /// <summary>The line below the title bar.</summary>
    private const string TitleLine = "M104 184H408";

    /// <summary>The caption buttons: minimize, maximize and close.</summary>
    private const string Caption = "M276 150H296M318 140H338V160H318ZM358 140L378 160M378 140L358 160";

    /// <summary>The stream of events.</summary>
    private const string Stream = "M40 300C96 300 112 246 170 246S214 350 256 350S284 246 342 246S416 300 472 300";

    /// <summary>The definitions of the package icon.</summary>
    internal const string IconDefs = """
        <linearGradient id="tile" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#0B1F57"/><stop offset="0.55" stop-color="#1D4ED8"/><stop offset="1" stop-color="#22B5F2"/></linearGradient>
        """;

    /// <summary>The package icon: the mark on a tile that suits light and dark backgrounds.</summary>
    internal const string Icon = $"""
        <rect x="8" y="8" width="496" height="496" rx="112" fill="url(#tile)"/>
        <g fill="none" stroke="#FFFFFF" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"><path d="{FrameTop}"/><path d="{FrameBottom}"/><path stroke-width="18" stroke-opacity="0.75" d="{TitleLine}"/></g>
        <path d="{Caption}" fill="none" stroke="#FFFFFF" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>
        <path d="{Stream}" fill="none" stroke="#8FE3FF" stroke-width="20" stroke-linecap="round"/>
        <circle cx="170" cy="246" r="30" fill="#FFFFFF"/><circle cx="256" cy="350" r="30" fill="#FFFFFF"/><circle cx="342" cy="246" r="32" fill="{Theme.Accent}" stroke="#FFFFFF" stroke-width="9"/>
        """;

    /// <summary>The package icon with fewer details, for 32 pixels and less.</summary>
    internal const string SmallIcon = $"""
        <rect width="64" height="64" rx="14" fill="url(#tile)"/>
        <g fill="none" stroke="#FFFFFF" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"><path d="M14 26V20A6 6 0 0 1 20 14H44A6 6 0 0 1 50 20V24"/><path d="M14 42V44A6 6 0 0 0 20 50H44A6 6 0 0 0 50 44V44"/></g>
        <path d="M6 34C14 34 16 26 23 26S32 40 41 36" fill="none" stroke="#8FE3FF" stroke-width="4" stroke-linecap="round"/>
        <circle cx="44" cy="34" r="8" fill="{Theme.Accent}" stroke="#FFFFFF" stroke-width="3"/>
        """;

    /// <summary>Gets the gradients of a theme.</summary>
    internal static string Defs(Theme theme) => $"""
        <linearGradient id="frame" gradientUnits="userSpaceOnUse" x1="104" y1="112" x2="408" y2="400"><stop offset="0" stop-color="{theme.FrameFrom}"/><stop offset="1" stop-color="{theme.FrameTo}"/></linearGradient>
        <linearGradient id="panel" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{theme.PanelFrom}"/><stop offset="1" stop-color="{theme.PanelTo}"/></linearGradient>
        """;

    /// <summary>Gets the mark on a transparent background.</summary>
    internal static string Mark(Theme theme) => $"""
        <g fill="none" stroke="url(#frame)" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"><path d="{FrameTop}"/><path d="{FrameBottom}"/><path stroke-width="18" d="{TitleLine}"/></g>
        <path d="{Caption}" fill="none" stroke="url(#frame)" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>
        <path d="{Stream}" fill="none" stroke="{theme.FrameTo}" stroke-width="20" stroke-linecap="round"/>
        <circle cx="170" cy="246" r="30" fill="{theme.Marble}"/><circle cx="256" cy="350" r="30" fill="{theme.Marble}"/><circle cx="342" cy="246" r="33" fill="{Theme.Accent}"/>
        """;

    /// <summary>Gets the mark in one colour.</summary>
    internal static string Monochrome(string colour) => $"""
        <g fill="none" stroke="{colour}" stroke-linecap="round" stroke-linejoin="round"><path stroke-width="26" d="{FrameTop}"/><path stroke-width="26" d="{FrameBottom}"/><path stroke-width="18" d="{TitleLine}"/><path stroke-width="20" d="{Stream}"/><path stroke-width="9" d="{Caption}"/></g>
        <g fill="{colour}"><circle cx="170" cy="246" r="30"/><circle cx="256" cy="350" r="30"/><circle cx="342" cy="246" r="33"/></g>
        """;

    /// <summary>Gets the mark with the name.</summary>
    internal static string Logo(Theme theme, Text text) =>
        $"<g transform=\"translate(-8 -8) scale(0.53)\">\n{Mark(theme)}\n</g>\n"
        + text.Draw("CP.ReactiveUI.Primitives", "Inter-Medium", 50, 282, 98, theme.Muted, -0.6f).Element
        + text.Draw("Windows", "InterDisplay-Bold", 128, 276, 206, theme.Ink, -2.4f).Element;

    /// <summary>Gets the hero picture: the name, a promise, and streams that leave a window.</summary>
    internal static string Hero(Theme theme, Text text, int width, int height)
    {
        var middle = height / 2f;
        StringBuilder svg = new();
        svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"1\" y=\"1\" width=\"{width - 2}\" height=\"{height - 2}\" rx=\"28\" fill=\"url(#panel)\" stroke=\"{theme.PanelEdge}\" stroke-width=\"2\"/>\n");
        svg.Append(CultureInfo.InvariantCulture, $"<g transform=\"translate(46 {middle - 214}) scale(0.44)\">\n{Mark(theme)}\n</g>\n");
        svg.Append(text.Draw("CP.ReactiveUI.Primitives", "Inter-Medium", 30, 66, middle + 40, theme.Muted, -0.3f).Element);
        svg.Append(text.Draw("Windows", "InterDisplay-Bold", 92, 61, middle + 124, theme.Ink, -1.8f).Element);
        svg.Append(text.Draw("Windows events as observables.", "Inter-Regular", 25, 66, middle + 172, theme.Muted, -0.2f).Element);
        Lanes(svg, theme, text, middle);
        return svg.ToString();
    }

    /// <summary>Rounds the numbers of a path to two decimals.</summary>
    internal static string Shorten(string path)
    {
        StringBuilder result = new(path.Length);
        for (var i = 0; i < path.Length;)
        {
            var start = i;
            while (i < path.Length && (char.IsAsciiDigit(path[i]) || path[i] is '.' or '-' or 'e' or 'E'))
            {
                i++;
            }

            if (i == start)
            {
                result.Append(path[i++]);
                continue;
            }

            result.Append(Math.Round(double.Parse(path.AsSpan(start, i - start), CultureInfo.InvariantCulture), 2).ToString(CultureInfo.InvariantCulture));
        }

        return result.ToString();
    }

    /// <summary>Draws a window with one stream for each kind of event.</summary>
    private static void Lanes(StringBuilder svg, Theme theme, Text text, float middle)
    {
        const int Left = 640;
        const int CardWidth = 470;
        const int CardHeight = 372;
        const int LaneStart = 836;
        const int LaneEnd = 1226;
        const int LaneStep = 52;
        var top = middle - (CardHeight / 2f);
        svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"{Left}\" y=\"{top}\" width=\"{CardWidth}\" height=\"{CardHeight}\" rx=\"22\" fill=\"{theme.Card}\" stroke=\"{theme.CardEdge}\" stroke-width=\"2\"/>\n");
        svg.Append(CultureInfo.InvariantCulture, $"<path d=\"M{Left} {top + 46}H{Left + CardWidth}\" stroke=\"{theme.CardEdge}\" stroke-width=\"2\"/>\n");
        svg.Append(CultureInfo.InvariantCulture, $"<path transform=\"translate({Left + CardWidth - 104} {top + 23})\" d=\"M0 0H12M34 -6H46V6H34ZM68 -6L80 6M80 -6L68 6\" fill=\"none\" stroke=\"{theme.Muted}\" stroke-width=\"2.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>\n");
        (string Name, int[] Events, int Marked)[] lanes =
        [
            ("Clipboard", [880, 1010, 1160], 1),
            ("Devices", [930, 1070], 0),
            ("Theme", [900, 980, 1150], 2),
            ("Power", [1020, 1160], 0),
            ("Input", [870, 910, 950, 1040, 1150], 3),
            ("Windows", [940, 1060, 1180], 1),
        ];
        for (var i = 0; i < lanes.Length; i++)
        {
            var (name, events, marked) = lanes[i];
            var y = top + 78 + (LaneStep * i);
            svg.Append(text.Draw(name, "Inter-SemiBold", 22, Left + 30, y + 8, theme.Ink, -0.1f).Element);
            svg.Append(CultureInfo.InvariantCulture, $"<path d=\"M{LaneStart} {y}H{LaneEnd}M{LaneEnd - 9} {y - 7}L{LaneEnd} {y}L{LaneEnd - 9} {y + 7}\" fill=\"none\" stroke=\"{theme.Lane}\" stroke-width=\"3\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>\n");
            for (var j = 0; j < events.Length; j++)
            {
                var fill = j == marked ? Theme.Accent : j % 2 == 0 ? theme.FrameFrom : theme.FrameTo;
                svg.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{events[j]}\" cy=\"{y}\" r=\"12\" fill=\"{fill}\"/>");
            }

            svg.Append('\n');
        }
    }
}
