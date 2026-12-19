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

using WaveDudeNext.Engine;

namespace WaveDudeNext.Model;

/// <summary>
/// A part whose glass can be dispersive (2026-11-30): a shape part and a lens, the parts with the shared glass material. Its
/// index is the one at a reference source level, and a dispersion coefficient says how it changes with the level there,
/// positive normal and negative anomalous (2026-12-03; <see cref="DispersiveMaterial"/>); <see cref="Parts.PartPainter"/>
/// marks the pixels whose centre lies inside the part with the material, and every engine simulates it as a Lorentz line.
/// UI thread, as every part.
/// </summary>
public interface IDispersive
{
	/// <summary>Whether the part paints a dispersive material: glass, not a mirror, with dispersion switched on.</summary>
	bool IsDispersive { get; }

	/// <summary>The material: the part's index at its reference level, the coefficient and an anomalous line's width.</summary>
	DispersiveMaterial Dispersion { get; }
}

/// <summary>The defaults and the clamps of the dispersion settings <see cref="ShapePart"/> and <see cref="LensPart"/> share.</summary>
public static class DispersionSettings
{
	/// <summary>Default reference level (2026-12-03, mine; 20 before): where the part's refractive index holds, in the middle of the levels sources use (16 px at the default frequency scale).</summary>
	public const int DefaultReferenceLevel = 100;

	/// <summary>The reference level a file before version 6 meant where it named none.</summary>
	public const int Version5ReferenceLevel = 20;

	/// <summary>The lowest reference level.</summary>
	public const int MinLevel = 1;

	/// <summary>The highest reference level, the highest a source can have.</summary>
	public const int MaxLevel = 255;

	/// <summary>Default coefficient (2026-12-03, mine): the index 0.05 higher 100 levels up, about three times a real glass's spread over the visible, so the effect shows within a few hundred pixels.</summary>
	public const double DefaultCoefficient = 0.05;

	/// <summary>The most negative coefficient the box takes; the index's bounds usually hold it closer to 0 (<see cref="DispersiveMaterial.CoefficientBounds"/>).</summary>
	public const double MinCoefficient = -5.0;

	/// <summary>The largest coefficient the box takes; the index's bounds usually hold it lower.</summary>
	public const double MaxCoefficient = 5.0;

	/// <summary>Default width of an anomalous glass's absorption line in source levels (2026-12-03, Jeroen's choice).</summary>
	public const double DefaultLineWidth = 20.0;

	/// <summary>The narrowest line.</summary>
	public const double MinLineWidth = 1.0;

	/// <summary>The widest line.</summary>
	public const double MaxLineWidth = 100.0;

	/// <summary>
	/// The coefficient held to what the index, the reference level and the line's width allow
	/// (<see cref="DispersiveMaterial.CoefficientBounds"/>), in steps of 0.0001 (a normal glass's slope is small at a low reference
	/// level, 0.0101 for the curve that was the default before version 6); a non-finite one becomes 0.
	/// </summary>
	/// <param name="coefficient">The coefficient to hold.</param>
	/// <param name="index">The index at the reference level.</param>
	/// <param name="level">The reference level.</param>
	/// <param name="width">The anomalous line's width.</param>
	public static double NormalizeCoefficient(double coefficient, double index, int level, double width)
	{
		(double min, double max) = DispersiveMaterial.CoefficientBounds(index, level, width);
		// rounded inwards, so the rounding never leaves the bounds
		min = Math.Max(MinCoefficient, Math.Ceiling(min * 10000.0 - 1e-9) / 10000.0);
		max = Math.Min(MaxCoefficient, Math.Floor(max * 10000.0 + 1e-9) / 10000.0);
		return double.IsFinite(coefficient) ? Math.Clamp(Math.Round(coefficient, 4), Math.Min(min, 0.0), Math.Max(max, 0.0)) : 0.0;
	}

	/// <summary>The coefficient of a glass without dispersion, held to ±<see cref="MaxCoefficient"/> alone, in steps of 0.0001; a non-finite one becomes the default.</summary>
	/// <param name="coefficient">The coefficient to hold.</param>
	public static double NormalizeCoefficient(double coefficient) =>
		double.IsFinite(coefficient) ? Math.Clamp(Math.Round(coefficient, 4), MinCoefficient, MaxCoefficient) : DefaultCoefficient;

	/// <summary>
	/// The coefficient of the dispersion a file before version 6 gave by two points (<paramref name="index"/> at
	/// <paramref name="level"/>, <paramref name="secondIndex"/> at <paramref name="secondLevel"/>): the old fit of a lossless line
	/// at <see cref="DispersiveMaterial.ResonanceLevel"/> through both, Δε = (n₂² − n₁²)/(F₂ − F₁) held to 0 … (n₁² − 1)/F₁, and
	/// its slope at the reference level over 100 levels, which the new fit turns back into the same line.
	/// </summary>
	/// <param name="index">The index at the reference level.</param>
	/// <param name="level">The reference level.</param>
	/// <param name="secondIndex">The second point's index.</param>
	/// <param name="secondLevel">The second point's level.</param>
	public static double CoefficientOfTwoPoints(double index, double level, double secondIndex, double secondLevel)
	{
		double resonance = DispersiveMaterial.ResonanceLevel;
		double f1 = DispersiveMaterial.Factor(level, resonance);
		double f2 = DispersiveMaterial.Factor(secondLevel, resonance);
		double strength = f2 != f1 ? (secondIndex * secondIndex - index * index) / (f2 - f1) : 0.0;
		strength = Math.Clamp(double.IsFinite(strength) ? strength : 0.0, 0.0, Math.Max(0.0, index * index - 1.0) / f1);
		double slope = 2.0 * level / (resonance * resonance) * f1 * f1;
		return 100.0 * strength * slope / (2.0 * index);
	}

	/// <summary>The line's width held to <see cref="MinLineWidth"/> … <see cref="MaxLineWidth"/>, in steps of 0.1; a non-finite one becomes the default.</summary>
	/// <param name="width">The width to hold.</param>
	public static double NormalizeLineWidth(double width) =>
		double.IsFinite(width) ? Math.Clamp(Math.Round(width, 1), MinLineWidth, MaxLineWidth) : DefaultLineWidth;
}
