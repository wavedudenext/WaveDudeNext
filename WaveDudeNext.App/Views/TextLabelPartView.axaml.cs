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

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using WaveDudeNext.App.Rendering;
using WaveDudeNext.UI;

namespace WaveDudeNext.App.Views;

/// <summary>
/// Editor for a <see cref="Model.TextLabelPart"/>: the text, Enabled, In the export and the group, the centre and angle, and
/// the font. The description and the placement open and close with every part form's (<see cref="Settings"/>), bound in code
/// as <see cref="PartCommonView"/> binds them; the font's choices are the installed families.
/// </summary>
public partial class TextLabelPartView : UserControl
{
	/// <summary>Creates the view, binds the two toggles to their shared states and lists the installed fonts.</summary>
	public TextLabelPartView()
	{
		InitializeComponent();
		placementToggle.Bind(ToggleButton.IsCheckedProperty, CompiledBinding.Create((Settings s) => s.PartPlacementExpanded, Settings.Default, mode: BindingMode.TwoWay));
		placement.Bind(IsVisibleProperty, CompiledBinding.Create((Settings s) => s.PartPlacementExpanded, Settings.Default));
		descriptionToggle.Bind(ToggleButton.IsCheckedProperty, CompiledBinding.Create((Settings s) => s.PartDescriptionExpanded, Settings.Default, mode: BindingMode.TwoWay));
		description.Bind(IsVisibleProperty, CompiledBinding.Create((Settings s) => s.PartDescriptionExpanded, Settings.Default));
		fontFamily.ItemsSource = TextLabelText.InstalledFamilies;
	}
}
