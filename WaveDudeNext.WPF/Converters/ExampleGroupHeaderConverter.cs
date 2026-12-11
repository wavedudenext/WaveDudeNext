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

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using WaveDudeNext.UI;

namespace WaveDudeNext.WPF.Converters;

/// <summary>
/// An examples' submenu's text (2026-12-06, Jeroen's request): the subject's number as the access key and its name from the
/// string table, "_2. Lenses and imaging" (<see cref="ExampleGroup.HeaderOf"/>). Takes the group and, as a second input, the
/// current language, so the text is read again at a language switch.
/// </summary>
public sealed class ExampleGroupHeaderConverter : IMultiValueConverter
{
	/// <inheritdoc/>
	public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) =>
		values.Length > 0 && values[0] is ExampleGroup group
			? group.HeaderOf(Application.Current?.TryFindResource($"Enum.{nameof(ExampleCategory)}.{group.Category}") as string ?? group.Category.ToString())
			: null;

	/// <inheritdoc/>
	public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}