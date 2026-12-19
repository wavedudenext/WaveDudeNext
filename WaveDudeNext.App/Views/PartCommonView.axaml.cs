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
using Avalonia.Data;
using WaveDudeNext.UI;

namespace WaveDudeNext.App.Views;

/// <summary>
/// The part of every optical part's editor that is the same for each kind: the Size and position section (centre and
/// angle, then the kind's own size rows, <see cref="SizeContent"/>), the description of the kind under a toggle, then
/// name and enabled (<see cref="WaveDudeNext.Model.OpticalPart"/>). Open or closed is one state for every kind for each,
/// <see cref="Settings.PartPlacementExpanded"/> and <see cref="Settings.PartDescriptionExpanded"/>, bound here in code (a
/// compiled binding needs the type of its source, and the settings object is a static).
/// </summary>
public partial class PartCommonView : UserControl
{
	/// <summary>Defines the <see cref="SizeContent"/> property.</summary>
	public static readonly StyledProperty<object?> SizeContentProperty = AvaloniaProperty.Register<PartCommonView, object?>(nameof(SizeContent));

	/// <summary>The kind's size rows, shown in the Size and position section under the centre and the angle; null for a kind without any.</summary>
	public object? SizeContent
	{
		get => GetValue(SizeContentProperty);
		set => SetValue(SizeContentProperty, value);
	}

	/// <summary>Creates the view and binds the two toggles to their shared states.</summary>
	public PartCommonView()
	{
		InitializeComponent();
		placementToggle.Bind(ToggleButton.IsCheckedProperty, CompiledBinding.Create((Settings s) => s.PartPlacementExpanded, Settings.Default, mode: BindingMode.TwoWay));
		placement.Bind(IsVisibleProperty, CompiledBinding.Create((Settings s) => s.PartPlacementExpanded, Settings.Default));
		descriptionToggle.Bind(ToggleButton.IsCheckedProperty, CompiledBinding.Create((Settings s) => s.PartDescriptionExpanded, Settings.Default, mode: BindingMode.TwoWay));
		description.Bind(IsVisibleProperty, CompiledBinding.Create((Settings s) => s.PartDescriptionExpanded, Settings.Default));
	}
}
