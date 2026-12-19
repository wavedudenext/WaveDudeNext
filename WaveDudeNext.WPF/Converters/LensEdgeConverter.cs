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
using System.Windows.Data;
using WaveDudeNext.Model;

namespace WaveDudeNext.WPF.Converters;

/// <summary>
/// The edge thickness of a lens part as text ("5.6 px"), computed on a throw-away part so the model's own rule
/// (<see cref="LensPart.FitRadii(int, int, double, double, int)"/>) decides. Inputs: the diameter, the centre thickness, R1, R2
/// the zone count and the zones' division (a Fresnel lens's; 1 and equal width for a lens), and the two surfaces' conic
/// constants (2026-12-02); re-evaluated on each edit.
/// </summary>
public sealed class LensEdgeConverter : IMultiValueConverter
{
	/// <inheritdoc/>
	public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
	{
		if (values.Length < 4 || values[0] is not int diameter || values[1] is not int thickness || values[2] is not double r1 || values[3] is not double r2)
		{
			return null;
		}
		int zones = values.Length > 4 && values[4] is int count ? count : 1;
		ZoneDivision division = values.Length > 5 && values[5] is ZoneDivision how ? how : ZoneDivision.EqualWidth;
		double conic1 = values.Length > 6 && values[6] is double k1 ? k1 : 0.0;
		double conic2 = values.Length > 7 && values[7] is double k2 ? k2 : 0.0;
		LensPart probe = zones > 1
			? new FresnelLensPart { Diameter = diameter, Thickness = thickness, R1 = r1, R2 = r2, Zones = zones, Division = division, Conic1 = conic1, Conic2 = conic2 }
			: new LensPart { Diameter = diameter, Thickness = thickness, R1 = r1, R2 = r2, Conic1 = conic1, Conic2 = conic2 };
		return string.Format(culture, "{0:0.#} px", probe.EdgeThickness);
	}

	/// <inheritdoc/>
	public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
