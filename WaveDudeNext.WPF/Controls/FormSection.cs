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

using System.Windows;
using System.Windows.Controls.Primitives;
using WaveDudeNext.UI;

namespace WaveDudeNext.WPF.Controls;

/// <summary>
/// A folding section of a source, part or probe form (2026-12-01, Jeroen's request): the attached <c>Key</c>, the section's title
/// key, on the header's toggle button opens and closes the section, and on the panel holding the section's rows shows or hides it,
/// both following <see cref="SectionStates"/>, so a section of one title is open or closed on every object's form alike. Each
/// element listens to the states only while it is loaded. UI thread.
/// </summary>
public static class FormSection
{
	/// <summary>Identifies the attached <c>Key</c> property.</summary>
	public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
		"Key", typeof(string), typeof(FormSection), new PropertyMetadata(null, OnKeyChanged));

	/// <summary>The section's title key of <paramref name="element"/>.</summary>
	public static string? GetKey(DependencyObject element) => (string?)element.GetValue(KeyProperty);

	/// <summary>Makes <paramref name="element"/> the header toggle (a toggle button) or the rows of the section titled <paramref name="value"/>.</summary>
	public static void SetKey(DependencyObject element, string? value) => element.SetValue(KeyProperty, value);

	private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not FrameworkElement element || e.OldValue != null)
		{
			return;
		}
		Action<string?> changed = key =>
		{
			if (key == null || key == GetKey(element))
			{
				Apply(element);
			}
		};
		element.Loaded += (_, _) =>
		{
			Apply(element);
			SectionStates.Changed += changed;
		};
		element.Unloaded += (_, _) => SectionStates.Changed -= changed;
		if (element is ToggleButton toggle)
		{
			toggle.Checked += (_, _) => Write(toggle, true);
			toggle.Unchecked += (_, _) => Write(toggle, false);
		}
		Apply(element);
	}

	private static void Write(ToggleButton toggle, bool open)
	{
		if (GetKey(toggle) is { } key)
		{
			SectionStates.Set(key, open);
		}
	}

	private static void Apply(FrameworkElement element)
	{
		if (GetKey(element) is not { } key)
		{
			return;
		}
		bool open = SectionStates.IsOpen(key);
		if (element is ToggleButton toggle)
		{
			toggle.IsChecked = open;
		}
		else
		{
			element.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
		}
	}
}
