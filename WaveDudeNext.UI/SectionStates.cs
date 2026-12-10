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

namespace WaveDudeNext.UI;

/// <summary>
/// Whether each folding section of the source, part and probe forms is open (2026-12-01, Jeroen's request), by the section's
/// title key (<c>SectionMaterial</c>, <c>SectionShape</c>): a section closed on one object is closed on every object whose form
/// has a section of that title, until it is opened again. Every section is open until it is closed, except those in
/// <see cref="ClosedAtStart"/>, and all return to that when a project is opened or made (<see cref="Reset"/>, called by
/// <see cref="ProjectDocument"/>). Not kept between sessions.
/// The folding headers that came before (a part's Description and Size and position, a probe's Position) keep their own
/// states in <see cref="Settings"/>. UI thread only.
/// </summary>
public static class SectionStates
{
	/// <summary>The sections closed at the start and for every project opened or made: the parts' Material (2026-12-08, Jeroen's request).</summary>
	public static readonly IReadOnlyList<string> ClosedAtStart = ["SectionMaterial"];

	private static readonly HashSet<string> Closed = new(ClosedAtStart, StringComparer.Ordinal);

	/// <summary>Raised with the section's key when it is opened or closed, and with null when every section returns to its state at the start.</summary>
	public static event Action<string?>? Changed;

	/// <summary>Whether the section of this title key is open.</summary>
	public static bool IsOpen(string key) => !Closed.Contains(key);

	/// <summary>Opens or closes the section of this title key on every form.</summary>
	public static void Set(string key, bool open)
	{
		if (open ? Closed.Remove(key) : Closed.Add(key))
		{
			Changed?.Invoke(key);
		}
	}

	/// <summary>Opens every section but those of <see cref="ClosedAtStart"/>, which it closes, as for a new project.</summary>
	public static void Reset()
	{
		if (!Closed.SetEquals(ClosedAtStart))
		{
			Closed.Clear();
			Closed.UnionWith(ClosedAtStart);
			Changed?.Invoke(null);
		}
	}
}
