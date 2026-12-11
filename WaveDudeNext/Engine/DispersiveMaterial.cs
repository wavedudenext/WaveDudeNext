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

using System.Numerics;

namespace WaveDudeNext.Engine;

/// <summary>
/// A dispersive glass as the user gives it (2026-12-03, Jeroen's design, replacing the two-point input of 2026-11-30): the
/// refractive index <see cref="Index"/> at the source level <see cref="Level"/> and the dispersion coefficient
/// <see cref="Coefficient"/>, the change of the index over 100 source levels there, positive for a normal dispersion (the index
/// rising with the frequency) and negative for an anomalous one; <see cref="Width"/> is the width of the absorption line an
/// anomalous one needs. The engines simulate it as one Lorentz line, ε(ω) = ε∞ + Δε·ω₀²/(ω₀² − ω² − iγω), in the time
/// domain: a polarisation P per cell with P″ + γP′ + ω₀²P = Δε·ω₀²·u and ∂²(ε∞u + P)/∂t² = ∇²u (<see cref="WaveSimulator"/>).
/// A normal dispersion is a lossless line above every source level, at <see cref="ResonanceLevel"/>; an anomalous one is a
/// damped line centred on the reference level, γ its width: a lossless material can only be normal, and inside an absorption
/// line is where a passive one is anomalous (a lossless line of negative strength would grow without bound), so an anomalous
/// glass absorbs about its reference level. Everything is reckoned in source levels, so the material does not depend on the
/// frequency scale unless that pushes the normal line's resonance down (<see cref="MaxResonance"/>). The index stays within
/// <see cref="MinIndex"/> and <see cref="MaxIndex"/> at every source level (<see cref="CoefficientBounds"/>). Immutable; any thread.
/// </summary>
/// <param name="Index">The refractive index at <paramref name="Level"/> (the part's index, the one painted into the red channel).</param>
/// <param name="Level">The source level at which <paramref name="Index"/> holds, 1 to 255.</param>
/// <param name="Coefficient">The change of the index over 100 source levels at <paramref name="Level"/>: positive normal, negative anomalous, 0 none.</param>
/// <param name="Width">The width of an anomalous glass's absorption line in source levels (its full width at half maximum); unused for a normal one.</param>
public sealed record DispersiveMaterial(double Index, double Level, double Coefficient, double Width)
{
	/// <summary>
	/// The source level of a normal glass's resonance ω₀ (2026-11-30, mine): above the highest level a source can have (255), so
	/// no source drives the resonance itself and the index rises over the whole band, steeply towards its top.
	/// </summary>
	public const double ResonanceLevel = 330.0;

	/// <summary>
	/// The highest resonance in radians per step (2026-11-30): the leapfrog of the polarisation is stable for ω₀·Δt below 2, and
	/// a frequency scale above about 2.8 would put <see cref="ResonanceLevel"/> beyond that; the resonance is held here then and
	/// the fit made for it. An anomalous line beyond it is no dispersion.
	/// </summary>
	public const double MaxResonance = 1.8;

	/// <summary>The lowest index the material may have at any source level, red 100.</summary>
	public const double MinIndex = 1.0;

	/// <summary>The highest index the material may have at any source level, red 255.</summary>
	public const double MaxIndex = 2.55;

	/// <summary>The lowest source level the bounds look at.</summary>
	public const double LowestLevel = 1.0;

	/// <summary>The highest source level the bounds look at, the highest a source can have.</summary>
	public const double HighestLevel = 255.0;

	/// <summary>The source levels the bounds look at, in steps of a quarter level.</summary>
	private const double SampleStep = 0.25;

	/// <summary>Radians per step of one source level at <paramref name="frequencyScale"/>, the sources' own rule.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public static double RadiansPerLevel(double frequencyScale) => 0.5 * frequencyScale / 255.0;

	/// <summary>The resonance ω₀ of a normal glass in radians per step for a <paramref name="frequencyScale"/> (<see cref="EngineOptions.SourceFrequencyScale"/>): <see cref="ResonanceLevel"/> as a source level, at most <see cref="MaxResonance"/>.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public static double Resonance(double frequencyScale) => Math.Min(ResonanceLevel * RadiansPerLevel(frequencyScale), MaxResonance);

	/// <summary>The normal glass's resonance as a source level for <paramref name="frequencyScale"/>: <see cref="ResonanceLevel"/>, or lower where <see cref="MaxResonance"/> holds it.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public static double ResonanceLevelAt(double frequencyScale) =>
		frequencyScale > 0.0 ? Resonance(frequencyScale) / RadiansPerLevel(frequencyScale) : ResonanceLevel;

	/// <summary>The lossless Lorentz factor ω₀²/(ω₀² − ω²) of a source <paramref name="level"/> below the resonance <paramref name="resonanceLevel"/>: 1 at level 0, rising without bound towards the resonance.</summary>
	/// <param name="level">The source level.</param>
	/// <param name="resonanceLevel">The resonance as a source level.</param>
	public static double Factor(double level, double resonanceLevel)
	{
		double ratio = level / resonanceLevel;
		return 1.0 / (1.0 - ratio * ratio);
	}

	/// <summary>The slope of <see cref="Factor"/> over the source level: 2L/R²·F².</summary>
	private static double FactorSlope(double level, double resonanceLevel)
	{
		double factor = Factor(level, resonanceLevel);
		return 2.0 * level / (resonanceLevel * resonanceLevel) * factor * factor;
	}

	/// <summary>The damped Lorentz factor L₀²/(L₀² − L² − iWL) of an anomalous glass's line at a source <paramref name="level"/>: i·L₀/W at its centre.</summary>
	private static Complex LineFactor(double level, double centre, double width) =>
		centre * centre / new Complex(centre * centre - level * level, -width * level);

	/// <summary>The number of floats a line takes in <see cref="StepConstants"/>.</summary>
	public const int ConstantCount = 3;

	/// <summary>
	/// The constants of one sub-step of <paramref name="subSteps"/> (Δt = 1/subSteps) for each line, as every engine takes them,
	/// in single precision (2026-12-03): the central differences of P″ + γP′ + ω₀²P = ω₀²·Δε·u solved for P's next value,
	/// P⁺ = (A·P − B·P⁻) + C·(Δε·u − P), with h = γΔt/2, A = 2/(1 + h), B = (1 − h)/(1 + h) and C = ω₀²Δt²/(1 + h); a lossless
	/// line has A 2 and B 1. <see cref="ConstantCount"/> floats a line, in the order of the lines.
	/// </summary>
	/// <param name="lines">The scene's lines (<see cref="SceneData.DispersionLines"/>).</param>
	/// <param name="subSteps">The engine's sub-steps a step.</param>
	public static float[] StepConstants((double Resonance, double Damping)[] lines, int subSteps)
	{
		double dt = 1.0 / Math.Max(1, subSteps);
		float[] constants = new float[lines.Length * ConstantCount];
		for (int m = 0; m < lines.Length; m++)
		{
			double h = lines[m].Damping * dt / 2.0;
			constants[m * ConstantCount] = (float)(2.0 / (1.0 + h));
			constants[m * ConstantCount + 1] = (float)((1.0 - h) / (1.0 + h));
			constants[m * ConstantCount + 2] = (float)(lines[m].Resonance * lines[m].Resonance * dt * dt / (1.0 + h));
		}
		return constants;
	}

	/// <summary>The log's mention of dispersive cells, every engine alike: ", dispersive cells (2 lines: 1.294 rad/step lossless, 0.392 rad/step width 0.078)", or nothing.</summary>
	/// <param name="lines">The scene's lines; none for a scene without dispersive cells.</param>
	public static string Text((double Resonance, double Damping)[] lines) =>
		lines.Length == 0 ? "" : ", dispersive cells (" + lines.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + (lines.Length == 1 ? " line: " : " lines: ")
			+ string.Join(", ", lines.Select(line => line.Resonance.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " rad/step"
				+ (line.Damping > 0.0 ? " width " + line.Damping.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : " lossless"))) + ")";

	/// <summary>Whether the material is an anomalous dispersion: a coefficient below 0.</summary>
	public bool IsAnomalous => Coefficient < 0.0;

	/// <summary>
	/// The line the engines simulate for <paramref name="frequencyScale"/>: its resonance ω₀ and damping γ in radians per step,
	/// the resonance for a normal glass (γ 0), the reference level and the width for an anomalous one; null for a glass without
	/// dispersion (a coefficient of 0, a reference level at or above a normal resonance the frequency scale lowered, an
	/// anomalous line beyond <see cref="MaxResonance"/>).
	/// </summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public (double Resonance, double Damping)? Line(double frequencyScale)
	{
		if (Coefficient == 0.0 || !(frequencyScale > 0.0) || !(Level > 0.0))
		{
			return null;
		}
		double perLevel = RadiansPerLevel(frequencyScale);
		if (!IsAnomalous)
		{
			return Level < ResonanceLevelAt(frequencyScale) ? (Resonance(frequencyScale), 0.0) : null;
		}
		double centre = Level * perLevel;
		return centre < MaxResonance && Width > 0.0 ? (centre, Width * perLevel) : null;
	}

	/// <summary>
	/// The Lorentz constants for <paramref name="frequencyScale"/>: ε∞, Δε and the line's real factor at the reference level
	/// (<see cref="Factor"/> there for a normal glass, 0 at an anomalous line's centre), so that ε∞ + Δε·factor = n², the index at
	/// the reference level. A normal glass: Δε = 2n·(dn/dL)/F′ from the coefficient, held so ε∞ stays at 1 or more; an anomalous
	/// one: ε∞ = n² and Δε the strength whose real index falls by the coefficient over 100 levels at the line's centre
	/// (<see cref="AnomalousStrength"/>). (n², 0, 0) for a glass without dispersion (<see cref="Line"/>).
	/// </summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public (double EpsilonInfinity, double Strength, double ReferenceFactor) Fit(double frequencyScale)
	{
		double n2 = Index * Index;
		if (Line(frequencyScale) == null)
		{
			return (n2, 0.0, 0.0);
		}
		if (IsAnomalous)
		{
			return (n2, AnomalousStrength(Index, Level, Width, -Coefficient), 0.0);
		}
		double resonance = ResonanceLevelAt(frequencyScale);
		double factor = Factor(Level, resonance);
		double strength = 2.0 * Index * (Coefficient / 100.0) / FactorSlope(Level, resonance);
		strength = Math.Clamp(double.IsFinite(strength) ? strength : 0.0, 0.0, Math.Max(0.0, n2 - 1.0) / factor);
		return (n2 - strength * factor, strength, factor);
	}

	/// <summary>The index the material has at a source <paramref name="level"/> for <paramref name="frequencyScale"/>: √(ε∞ + Δε·F) for a normal glass, the real part of √ε for an anomalous one; for the readouts and the checks.</summary>
	/// <param name="level">The source level.</param>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double IndexAt(double level, double frequencyScale = 2.0)
	{
		(double infinity, double strength, _) = Fit(frequencyScale);
		if (strength == 0.0)
		{
			return Math.Sqrt(infinity);
		}
		return IsAnomalous
			? Complex.Sqrt(infinity + strength * LineFactor(level, Level, Width)).Real
			: Math.Sqrt(infinity + strength * Factor(level, ResonanceLevelAt(frequencyScale)));
	}

	/// <summary>
	/// The share of a wave's amplitude an anomalous glass takes per wavelength at its reference level, 1 − e^(−2πκ/n), κ = Δε·L₀/(2nW)
	/// the imaginary index at the line's centre; 0 for a normal glass, which is lossless. It does not depend on the stencil or the
	/// frequency scale.
	/// </summary>
	public double LossPerWavelength
	{
		get
		{
			if (!IsAnomalous || !(Width > 0.0) || !(Level > 0.0) || !(Index > 0.0))
			{
				return 0.0;
			}
			Complex index = Complex.Sqrt(Index * Index + AnomalousStrength(Index, Level, Width, -Coefficient) * LineFactor(Level, Level, Width));
			return 1.0 - Math.Exp(-2.0 * Math.PI * index.Imaginary / index.Real);
		}
	}

	/// <summary>
	/// The fall of an anomalous glass's real index over the source level at its line's centre, −d(Re n)/dL, for a strength
	/// <paramref name="strength"/>: Re(Δε·g′/(2√ε)) with g′ = −(2L₀ + iW)/W² and ε = n² + iΔε·L₀/W there; rises with the strength.
	/// </summary>
	private static double AnomalousFall(double index, double level, double width, double strength)
	{
		Complex root = Complex.Sqrt(new Complex(index * index, strength * level / width));
		Complex slope = strength * -new Complex(2.0 * level, width) / (width * width) / (2.0 * root);
		return -slope.Real;
	}

	/// <summary>The strength Δε of an anomalous line whose real index falls by <paramref name="fall"/> over 100 levels at its centre (<see cref="AnomalousFall"/>, solved by bisection); 0 for no fall.</summary>
	/// <param name="index">The index at the line's centre.</param>
	/// <param name="level">The line's centre, the reference level.</param>
	/// <param name="width">The line's width in levels.</param>
	/// <param name="fall">The fall of the index over 100 levels, 0 or more.</param>
	public static double AnomalousStrength(double index, double level, double width, double fall)
	{
		double wanted = fall / 100.0;
		if (!(wanted > 0.0) || !(width > 0.0) || !(level > 0.0) || !(index > 0.0))
		{
			return 0.0;
		}
		double high = 1e-6;
		while (AnomalousFall(index, level, width, high) < wanted && high < 1e9)
		{
			high *= 2.0;
		}
		double low = 0.0;
		for (int i = 0; i < 80; i++)
		{
			double middle = 0.5 * (low + high);
			if (AnomalousFall(index, level, width, middle) < wanted)
			{
				low = middle;
			}
			else
			{
				high = middle;
			}
		}
		return 0.5 * (low + high);
	}

	/// <summary>Whether the material's index lies within <see cref="MinIndex"/> and <see cref="MaxIndex"/> at every source level from <see cref="LowestLevel"/> to <see cref="HighestLevel"/>, a quarter level apart, at the default frequency scale.</summary>
	private bool StaysInRange()
	{
		(double infinity, double strength, _) = Fit(2.0);
		for (double level = LowestLevel; level <= HighestLevel + 1e-9; level += SampleStep)
		{
			double index = strength == 0.0 ? Math.Sqrt(infinity)
				: IsAnomalous ? Complex.Sqrt(infinity + strength * LineFactor(level, Level, Width)).Real
				: Math.Sqrt(infinity + strength * Factor(level, ResonanceLevel));
			if (!(index >= MinIndex - 1e-9) || !(index <= MaxIndex + 1e-9))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// The coefficients a glass of <paramref name="index"/> at <paramref name="level"/> may have, so its index stays within
	/// <see cref="MinIndex"/> and <see cref="MaxIndex"/> at every source level, at the default frequency scale: the largest normal
	/// one is held by ε∞ of 1 or more and the index at level 255, the most negative anomalous one, for a line of
	/// <paramref name="width"/>, by the index beside the line (found by bisection over the coefficient).
	/// </summary>
	/// <param name="index">The index at the reference level.</param>
	/// <param name="level">The reference level.</param>
	/// <param name="width">The anomalous line's width in levels.</param>
	public static (double Min, double Max) CoefficientBounds(double index, double level, double width)
	{
		if (!(index >= MinIndex) || !(level > 0.0) || !(level < ResonanceLevel))
		{
			return (0.0, 0.0);
		}
		double n2 = index * index;
		double factor = Factor(level, ResonanceLevel);
		double strongest = Math.Max(0.0, n2 - 1.0) / factor;
		double topFactor = Factor(HighestLevel, ResonanceLevel);
		if (topFactor > factor)
		{
			strongest = Math.Min(strongest, Math.Max(0.0, MaxIndex * MaxIndex - n2) / (topFactor - factor));
		}
		double max = 100.0 * strongest * FactorSlope(level, ResonanceLevel) / (2.0 * index);
		double min = 0.0;
		if (width > 0.0 && new DispersiveMaterial(index, level, -1e-6, width).StaysInRange())
		{
			double low = 0.0, high = 1e-3;
			while (high < 1e4 && new DispersiveMaterial(index, level, -high, width).StaysInRange())
			{
				low = high;
				high *= 2.0;
			}
			for (int i = 0; i < 40 && high < 1e4; i++)
			{
				double middle = 0.5 * (low + high);
				if (new DispersiveMaterial(index, level, -middle, width).StaysInRange())
				{
					low = middle;
				}
				else
				{
					high = middle;
				}
			}
			min = -low;
		}
		return (min, Math.Max(0.0, max));
	}
}
