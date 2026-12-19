// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Alexander Graef <alex@graef.cc>
//
// This file is part of WaveDude Next, a 2D wave simulator.
//
// Based on the work of
//   Jeroen Vleggaar (Huygens Optics), author of Wave Dude 2D, Copyright (C) 2026
//     <https://www.youtube.com/@HuygensOptics>, <https://www.huygensoptics.com>
//   0x23 (Diffraction Limited), author of WaveSimulator2D
//     <https://www.youtube.com/@DiffractionLimited>, <https://github.com/0x23/WaveSimulator2D>
//
// WaveDude Next is free software: you can redistribute it and/or modify it under
// the terms of the GNU General Public License as published by the Free Software
// Foundation, either version 3 of the License, or (at your option) any later
// version. It is distributed WITHOUT ANY WARRANTY. See the LICENSE.md file or
// <https://www.gnu.org/licenses/>.

using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;

namespace WaveDudeNext.UI;

/// <summary>
/// One shipped example: the embedded resource, the file it came from, its number, its title ("Example07_Random_emitter_lattice.wdproj"
/// is number 7, "Random emitter lattice") and the project's description.
/// </summary>
/// <param name="Resource">The manifest resource name, "Examples/" and the file name.</param>
/// <param name="FileName">The project file's name, suggested when the example is saved.</param>
/// <param name="Number">The two-digit number leading the file name, the examples' order.</param>
/// <param name="Title">The file name after the number, underscores as spaces.</param>
/// <param name="Description">The project's description (its Description element, the author's notes), the menu entry's tooltip
/// (2026-11-10, the user's request); null when the file has none, so no tooltip is shown.</param>
/// <param name="Category">The subject the example is listed under (<see cref="Examples.CategoryOf"/>).</param>
public sealed record ExampleEntry(string Resource, string FileName, int Number, string Title, string? Description, ExampleCategory Category)
{
	/// <summary>The number of the subject the example is listed under, from 1 in the menu's order (<see cref="ExampleGroup.Number"/>).</summary>
	public int GroupNumber { get; init; }

	/// <summary>The example's place within its subject, from 1.</summary>
	public int Index { get; init; }

	/// <summary>The menu entry's text: the subject's number and the example's within it, then the title, "2.1 Beam expansion" (2026-12-06, Jeroen's request).</summary>
	public string Header => $"{GroupNumber}.{Index} {Title}";

	/// <summary>
	/// The file name an opened example suggests, in the title, Save As and the names of exports: "Example", the menu's number
	/// and the title, "Example 5.3 Wave in 2 boxes.wdproj" (2026-12-11, Jeroen's report: the title had kept the file's own
	/// number, which the menu's numbering by subject replaced).
	/// </summary>
	public string SuggestedFileName => $"Example {GroupNumber}.{Index} {Title}{Path.GetExtension(FileName)}";

	/// <summary>The menu entry's automation id, "MenuExample" and the two-digit number.</summary>
	public string AutomationId => $"MenuExample{Number:00}";
}

/// <summary>The subjects the examples are listed under in File > Examples (2026-12-03, Jeroen's request), in the menu's order; the texts are the string tables' <c>Enum.ExampleCategory.&lt;Member&gt;</c>.</summary>
public enum ExampleCategory
{
	/// <summary>Sources &amp; coherence.</summary>
	SourcesAndCoherence,

	/// <summary>Lenses &amp; imaging.</summary>
	LensesAndImaging,

	/// <summary>Gratings &amp; filters.</summary>
	GratingsAndFilters,

	/// <summary>Meta surfaces &amp; diffusers.</summary>
	MetaSurfacesAndDiffusers,

	/// <summary>Guides &amp; logic.</summary>
	GuidesAndLogic,

	/// <summary>Detectors &amp; statistics.</summary>
	DetectorsAndStatistics,

	/// <summary>Lasers &amp; active media.</summary>
	LasersAndActiveMedia,
}

/// <summary>One subject of File > Examples: its examples in file order.</summary>
/// <param name="Category">The subject.</param>
/// <param name="Examples">Its examples, in file order.</param>
/// <param name="Number">The subject's number in the menu, from 1 (2026-12-06, Jeroen's request): "2. Lenses and imaging", the digit its access key.</param>
public sealed record ExampleGroup(ExampleCategory Category, IReadOnlyList<ExampleEntry> Examples, int Number)
{
	/// <summary>The submenu's text with <paramref name="label"/>, the subject's name in the language shown: its number as the access key, "_2. Lenses and imaging".</summary>
	public string HeaderOf(string label) => $"_{Number}. {label}";

	/// <summary>The submenu's automation id, "MenuExamples" and the category's name.</summary>
	public string AutomationId => $"MenuExamples{Category}";
}

/// <summary>
/// The examples shipped inside the application (2026-10-29, the user's request): the project files of the repository's
/// Examples folder, embedded as resources named "Examples/&lt;file&gt;" (the project file), listed under File > Examples
/// by subject (<see cref="Groups"/>, 2026-12-03) and in file order within one, a two-digit number leading each name, and opened as unsaved projects that suggest their file name
/// when saved. Read once on first use; any thread.
/// </summary>
public static class Examples
{
	/// <summary>The resource names' prefix.</summary>
	public const string ResourcePrefix = "Examples/";

	private static readonly Regex NamePattern = new(@"^Example(\d+)_(.+)\.wdproj$", RegexOptions.CultureInvariant);

	/// <summary>
	/// The first example of each subject (2026-12-03, Jeroen's sorting, mine where his names left a choice: the cavity and the
	/// dispersion of the stencil under the sources, the pulse splitter under the lenses, the two boxes and the tank under the
	/// guides, the meta lens with its photomultiplier and the Hanbury Brown–Twiss telescopes by what they show); the examples
	/// are numbered in the menu's order, so a subject runs from its first number to the next subject's. A new example takes the
	/// number after its subject's last, the later examples and this table moving up by one.
	/// </summary>
	private static readonly (int First, ExampleCategory Category)[] Categories =
	[
		(1, ExampleCategory.SourcesAndCoherence),
		(11, ExampleCategory.LensesAndImaging),
		(19, ExampleCategory.GratingsAndFilters),
		(23, ExampleCategory.MetaSurfacesAndDiffusers),
		(25, ExampleCategory.GuidesAndLogic),
		(31, ExampleCategory.DetectorsAndStatistics),
		(37, ExampleCategory.LasersAndActiveMedia),
	];

	/// <summary>The subject an example is listed under: the last whose first number is at most <paramref name="number"/>, the first subject below it.</summary>
	/// <param name="number">The example's number.</param>
	public static ExampleCategory CategoryOf(int number) => Categories.LastOrDefault(c => c.First <= number, Categories[0]).Category;

	// below the table, which static initialisers read in the order they are written
	/// <summary>The examples by subject, the subjects in <see cref="ExampleCategory"/>'s order, those without an example left out, each numbered with its examples: File > Examples.</summary>
	public static IReadOnlyList<ExampleGroup> Groups { get; } = Group(Load());

	/// <summary>Every shipped example in file order, numbered by subject.</summary>
	public static IReadOnlyList<ExampleEntry> All { get; } = [.. Groups.SelectMany(g => g.Examples)];

	private static List<ExampleGroup> Group(List<ExampleEntry> examples)
	{
		var groups = new List<ExampleGroup>();
		foreach (ExampleCategory category in Enum.GetValues<ExampleCategory>())
		{
			int number = groups.Count + 1;
			List<ExampleEntry> members = [.. examples.Where(e => e.Category == category).Select((e, i) => e with { GroupNumber = number, Index = i + 1 })];
			if (members.Count > 0)
			{
				groups.Add(new ExampleGroup(category, members, number));
			}
		}
		return groups;
	}

	/// <summary>Opens an example's project file; the caller disposes the stream.</summary>
	/// <exception cref="FileNotFoundException">No such resource.</exception>
	public static Stream Open(ExampleEntry example) =>
		typeof(Examples).Assembly.GetManifestResourceStream(example.Resource) ?? throw new FileNotFoundException("The example is not in the application.", example.Resource);

	private static List<ExampleEntry> Load()
	{
		var examples = new List<ExampleEntry>();
		foreach (string resource in typeof(Examples).Assembly.GetManifestResourceNames())
		{
			if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal))
			{
				continue;
			}
			string fileName = resource[ResourcePrefix.Length..];
			Match match = NamePattern.Match(fileName);
			// a file outside the pattern is listed last, under its own name
			int number = match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : int.MaxValue;
			string title = (match.Success ? match.Groups[2].Value : Path.GetFileNameWithoutExtension(fileName)).Replace('_', ' ');
			examples.Add(new ExampleEntry(resource, fileName, number, title, ReadDescription(resource), CategoryOf(number)));
		}
		examples.Sort((a, b) => a.Number != b.Number ? a.Number.CompareTo(b.Number) : string.CompareOrdinal(a.FileName, b.FileName));
		return examples;
	}

	/// <summary>
	/// The project's Description element of the embedded file, read with an XML reader rather than the serializer (the file
	/// is not loaded for its menu entry): the root's own child of that name, since a project scheme inside the file has a
	/// Description too; null for none, an empty one or a file that is no XML (which the open reports when it is chosen).
	/// </summary>
	private static string? ReadDescription(string resource)
	{
		try
		{
			using Stream stream = typeof(Examples).Assembly.GetManifestResourceStream(resource)!;
			using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, IgnoreComments = true, IgnoreWhitespace = true });
			if (!reader.ReadToFollowing("Project"))
			{
				return null;
			}
			int depth = reader.Depth + 1;
			while (reader.Read())
			{
				if (reader.NodeType != XmlNodeType.Element || reader.Depth != depth)
				{
					continue;
				}
				if (reader.Name == "Description")
				{
					string text = reader.ReadElementContentAsString().Trim();
					return text.Length > 0 ? text : null;
				}
				reader.Skip();
			}
			return null;
		}
		catch (XmlException)
		{
			return null;
		}
	}
}
