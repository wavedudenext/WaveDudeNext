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

using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Data.Converters;
using WaveDudeNext.Model;
using WaveDudeNext.UI;

namespace WaveDudeNext.App.Converters;

/// <summary>A project's groups to what a member's Group box offers: "no group", then the groups (<see cref="GroupChoices"/>); nothing without a project (2026-12-08, the WPF head's converter).</summary>
public sealed class GroupChoicesConverter : IValueConverter
{
	/// <summary>The one instance the forms name (<c>{x:Static}</c>).</summary>
	public static GroupChoicesConverter Instance { get; } = new();

	/// <inheritdoc/>
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is ObservableCollection<ItemGroup> groups ? GroupChoices.For(groups) : null;

	/// <inheritdoc/>
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
