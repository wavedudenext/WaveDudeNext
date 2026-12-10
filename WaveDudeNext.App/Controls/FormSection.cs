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
//   Mark <mark@pab-ai.com>, co-author of the AvaloniaUI port
//
// WaveDude Next is free software: you can redistribute it and/or modify it under
// the terms of the GNU General Public License as published by the Free Software
// Foundation, either version 3 of the License, or (at your option) any later
// version. It is distributed WITHOUT ANY WARRANTY. See the LICENSE.md file or
// <https://www.gnu.org/licenses/>.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using WaveDudeNext.UI;

namespace WaveDudeNext.App.Controls;

/// <summary>
/// A folding section of a source, part or probe form (2026-12-01, Jeroen's request; the WPF head's <c>FormSection</c>): the
/// attached <c>Key</c>, the section's title key, on the header's toggle button opens and closes the section, and on the panel
/// holding the section's rows shows or hides it, both following <see cref="SectionStates"/>, so a section of one title is open
/// or closed on every object's form alike. Each control listens to the states only while it is in the visual tree. UI thread.
/// </summary>
public sealed class FormSection : AvaloniaObject
{
	/// <summary>Defines the attached <c>Key</c> property.</summary>
	public static readonly AttachedProperty<string?> KeyProperty =
		AvaloniaProperty.RegisterAttached<FormSection, Control, string?>("Key");

	static FormSection()
	{
		KeyProperty.Changed.AddClassHandler<Control>(OnKeyChanged);
	}

	/// <summary>The section's title key of <paramref name="control"/>.</summary>
	public static string? GetKey(Control control) => control.GetValue(KeyProperty);

	/// <summary>Makes <paramref name="control"/> the header toggle (a toggle button) or the rows of the section titled <paramref name="value"/>.</summary>
	public static void SetKey(Control control, string? value) => control.SetValue(KeyProperty, value);

	private static void OnKeyChanged(Control control, AvaloniaPropertyChangedEventArgs e)
	{
		if (e.OldValue != null)
		{
			return;
		}
		Action<string?> changed = key =>
		{
			if (key == null || key == GetKey(control))
			{
				Apply(control);
			}
		};
		control.AttachedToVisualTree += (_, _) =>
		{
			Apply(control);
			SectionStates.Changed += changed;
		};
		control.DetachedFromVisualTree += (_, _) => SectionStates.Changed -= changed;
		if (control is ToggleButton toggle)
		{
			toggle.IsCheckedChanged += (_, _) =>
			{
				if (GetKey(toggle) is { } key && toggle.IsChecked is bool open)
				{
					SectionStates.Set(key, open);
				}
			};
		}
		Apply(control);
	}

	private static void Apply(Control control)
	{
		if (GetKey(control) is not { } key)
		{
			return;
		}
		bool open = SectionStates.IsOpen(key);
		if (control is ToggleButton toggle)
		{
			toggle.IsChecked = open;
		}
		else
		{
			control.IsVisible = open;
		}
	}
}
