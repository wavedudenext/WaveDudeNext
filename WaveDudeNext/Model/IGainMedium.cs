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
/// A part that can be an active medium (2026-11-30 as a gain medium; since 2026-12-02 the active medium, its first stage: an
/// emission line with a pump and an upper-state lifetime). Only the geometric shapes (polygon, rectangle, ellipse, triangle,
/// outline) can be one (2026-12-02, Jeroen's choice). <see cref="Parts.PartPainter"/> marks the pixels whose centre lies inside
/// the part with its medium, and the engines simulate it (<see cref="GainMaterial"/>). UI thread, as every part.
/// </summary>
public interface IGainMedium
{
	/// <summary>Whether the part paints an active medium: a kind that can be one, glass, not a mirror, with the active medium switched on.</summary>
	bool IsActiveMedium { get; }

	/// <summary>The medium's settings.</summary>
	GainMaterial Gain { get; }
}

/// <summary>Where an active medium's emission line ends (2026-12-02, Jeroen's choice: per part).</summary>
public enum LevelScheme
{
	/// <summary>On a lower level that empties at once: the inversion is the upper level's share, 0 to 1, and an unpumped medium is transparent (Nd:YAG, most dyes).</summary>
	FourLevel,

	/// <summary>On the ground state: the inversion runs from −1 to 1, an unpumped medium absorbs, and it inverts only once the pump outpaces the decay (ruby).</summary>
	ThreeLevel,
}

/// <summary>
/// A set of active-medium settings for a common kind of medium (stage 4, 2026-12-02, the plan's list). Choosing one in the form
/// sets every setting of the medium but the emission centre, the absorption band placed relative to it; the form shows the preset
/// the settings match, else <see cref="Custom"/>. Not stored: a file holds the settings.
/// </summary>
public enum ActiveMediumPreset
{
	/// <summary>Settings of no preset; choosing it changes nothing.</summary>
	Custom,

	/// <summary>A pumped four-level laser medium: the new part's defaults.</summary>
	GainMedium,

	/// <summary>An unpumped dye that absorbs above its emission line and glows after it was lit.</summary>
	Fluorescent,

	/// <summary>An absorber at the emission line that bleaches under a little light and recovers quickly, turning the light into heat: a passive Q-switch.</summary>
	SaturableAbsorber,

	/// <summary>A fluorescent dye that also bleaches into a dark state under light and recovers slowly.</summary>
	BleachingFluorophore,
}

/// <summary>
/// The settings of an <see cref="ActiveMediumPreset"/>: every active-medium setting but the emission centre; the absorption band's
/// centre is <see cref="AbsorptionOffset"/> levels from the emission centre.
/// </summary>
/// <param name="EmissionBandwidth">The emission line's width in levels.</param>
/// <param name="EmissionGain">The gain at full inversion per 100 px.</param>
/// <param name="Scheme">The level scheme.</param>
/// <param name="PumpRate">The pump rate in 1/steps.</param>
/// <param name="Lifetime">The upper level's lifetime in steps.</param>
/// <param name="Saturation">The emission's saturation level.</param>
/// <param name="Noise">The spontaneous emission.</param>
/// <param name="AbsorptionOffset">The absorption band's centre less the emission centre, in levels.</param>
/// <param name="AbsorptionBandwidth">The absorption band's width in levels.</param>
/// <param name="AbsorptionDepth">The band's absorption per 100 px.</param>
/// <param name="AbsorptionSaturation">The bleaching level.</param>
/// <param name="QuantumEfficiency">The quantum efficiency.</param>
/// <param name="BleachYield">The bleaching yield.</param>
/// <param name="DarkLifetime">The dark state's lifetime in steps.</param>
public sealed record MediumPreset(double EmissionBandwidth, double EmissionGain, LevelScheme Scheme, double PumpRate, double Lifetime, double Saturation, double Noise,
	int AbsorptionOffset, double AbsorptionBandwidth, double AbsorptionDepth, double AbsorptionSaturation, double QuantumEfficiency, double BleachYield, double DarkLifetime)
{
	/// <summary>
	/// The presets' settings (stage 4, 2026-12-02; the values mine, tried in <c>library_check</c> and the examples): the gain medium
	/// is the defaults; the fluorescent dye has no pump, a lifetime of 150 steps, the strongest spontaneous emission and a band 20
	/// levels above its line that weakens a wave fourfold over 100 px; the saturable absorber has its band on the line, a strong
	/// one (16 a 100 px), bleaches at a fifth of the gain medium's saturation, recovers within 300 steps and does not glow (the
	/// values that Q-switch the laser of Example 34); the bleaching fluorophore is the
	/// dye with half of its decays going dark for 5000 steps.
	/// </summary>
	/// <param name="preset">The preset; null for <see cref="ActiveMediumPreset.Custom"/> and an unknown value.</param>
	public static MediumPreset? Of(ActiveMediumPreset preset) => preset switch
	{
		ActiveMediumPreset.GainMedium => new(GainSettings.DefaultBandwidth, GainSettings.DefaultSmallSignalGain, LevelScheme.FourLevel, GainSettings.DefaultPumpRate,
			GainSettings.DefaultLifetime, GainSettings.DefaultSaturation, GainSettings.DefaultNoise, GainSettings.DefaultAbsorptionCentre - GainSettings.DefaultCentre,
			GainSettings.DefaultAbsorptionBandwidth, GainSettings.DefaultAbsorptionDepth, GainSettings.DefaultAbsorptionSaturation, GainSettings.DefaultQuantumEfficiency,
			GainSettings.DefaultBleachYield, GainSettings.DefaultDarkLifetime),
		ActiveMediumPreset.Fluorescent => Fluorescent,
		ActiveMediumPreset.SaturableAbsorber => new(10.0, 1.0, LevelScheme.FourLevel, 0.0, 300.0, GainSettings.DefaultSaturation, 0.0, 0, 10.0, 16.0, 0.002, 0.0,
			0.0, GainSettings.DefaultDarkLifetime),
		ActiveMediumPreset.BleachingFluorophore => Fluorescent with { BleachYield = 0.5, DarkLifetime = 5000.0 },
		_ => null,
	};

	// the dyes' spontaneous emission at its largest (2026-12-02, Jeroen's choice): at 1 the glow after a pulse was a millionth of
	// the pulse, at 1000 one to three percent, which a probe on a logarithmic axis shows
	private static readonly MediumPreset Fluorescent = new(10.0, 1.2, LevelScheme.FourLevel, 0.0, 150.0, GainSettings.DefaultSaturation, GainSettings.MaxNoise, 20, 10.0,
		4.0, 0.01, 1.0, 0.0, GainSettings.DefaultDarkLifetime);
}

/// <summary>
/// The defaults and the bounds of the active medium's settings (2026-11-30, the lifetime and the level scheme 2026-12-02). The
/// defaults are chosen so that a four-level part between two mirrors lases within a few thousand steps at a level near its
/// centre: the pump of 0.01 a step against a lifetime of 1000 steps holds the medium at an inversion of 0.91 without light,
/// which recovers at 0.011 a step (<c>library_check</c> measures the lasing).
/// </summary>
public static class GainSettings
{
	/// <summary>Default line centre: level 50, a wave of 32 px in vacuum and 21 px in the default glass at the default frequency scale.</summary>
	public const int DefaultCentre = 50;

	/// <summary>Default bandwidth: 10 levels at half maximum, a fifth of the centre, wide enough for several modes of a cavity of a few hundred pixels.</summary>
	public const double DefaultBandwidth = 10.0;

	/// <summary>Default gain at full inversion: the amplitude doubles over 100 px at the line's centre.</summary>
	public const double DefaultSmallSignalGain = 2.0;

	/// <summary>Default saturation: a mean square field of 0.01, an amplitude of about 0.14, a few tenths of what a source of amplitude 1 makes near it.</summary>
	public const double DefaultSaturation = 0.01;

	/// <summary>Default pump rate: 0.01 a step.</summary>
	public const double DefaultPumpRate = 0.01;

	/// <summary>Default upper-state lifetime in steps: with the default pump an inversion of 0.91 in a four-level medium.</summary>
	public const double DefaultLifetime = 1000.0;

	/// <summary>The shortest lifetime, a step.</summary>
	public const double MinLifetime = 1.0;

	/// <summary>Default centre of the absorption band (stage 2, 2026-12-02): level 70, above the emission line's 50, as a dye absorbs bluer than it emits.</summary>
	public const int DefaultAbsorptionCentre = 70;

	/// <summary>Default width of the absorption band in levels.</summary>
	public const double DefaultAbsorptionBandwidth = 10.0;

	/// <summary>Default absorption per 100 px: 1, no band, so a medium is what stage 1 made it until a band is set.</summary>
	public const double DefaultAbsorptionDepth = 1.0;

	/// <summary>The least absorption per 100 px, 1: no band.</summary>
	public const double MinAbsorptionDepth = 1.0;

	/// <summary>The largest absorption per 100 px: the amplitude divided by 100 over 100 px.</summary>
	public const double MaxAbsorptionDepth = 100.0;

	/// <summary>Default saturation of the absorption band: a mean square field of 0.01, as the emission's.</summary>
	public const double DefaultAbsorptionSaturation = 0.01;

	/// <summary>Default quantum efficiency: 1, every decay emits.</summary>
	public const double DefaultQuantumEfficiency = 1.0;

	/// <summary>Default bleaching yield (stage 3, 2026-12-02): 0, no dark state.</summary>
	public const double DefaultBleachYield = 0.0;

	/// <summary>Default dark-state lifetime in steps: ten times the upper level's default, a slow recovery.</summary>
	public const double DefaultDarkLifetime = 10000.0;

	/// <summary>The longest lifetime: a billion steps, as good as no decay; a gain part of a file before version 5 gets it (<see cref="Project.Load(System.IO.Stream)"/>), so it stays the fully inverted medium it was.</summary>
	public const double MaxLifetime = 1e9;

	/// <summary>Default noise: 1, spontaneous emission of about <see cref="GainMaterial.NoiseUnit"/> of the field a step and cell, which seeds lasing.</summary>
	public const double DefaultNoise = 1.0;

	/// <summary>The lowest centre, the lowest source level.</summary>
	public const int MinCentre = 1;

	/// <summary>The highest centre, the highest source level.</summary>
	public const int MaxCentre = 255;

	/// <summary>The narrowest band in levels.</summary>
	public const double MinBandwidth = 0.5;

	/// <summary>The widest band in levels; the engines also hold the width to the centre.</summary>
	public const double MaxBandwidth = 100.0;

	/// <summary>The least gain at full inversion, 1: no gain, the medium then paints as plain glass.</summary>
	public const double MinSmallSignalGain = 1.0;

	/// <summary>The largest gain at full inversion per 100 px.</summary>
	public const double MaxSmallSignalGain = 100.0;

	/// <summary>The least saturation intensity.</summary>
	public const double MinSaturation = 1e-6;

	/// <summary>The largest saturation intensity.</summary>
	public const double MaxSaturation = 100.0;

	/// <summary>The least pump rate in 1/steps: none (2026-12-02; 1e-5 before, when the pump alone refilled the medium), which leaves the medium to its lifetime: a three-level one absorbs, a four-level one is transparent.</summary>
	public const double MinPumpRate = 0.0;

	/// <summary>The largest pump rate in 1/steps: the inversion refilled in a step.</summary>
	public const double MaxPumpRate = 1.0;

	/// <summary>The least noise, 0: a pure amplifier.</summary>
	public const double MinNoise = 0.0;

	/// <summary>The largest noise.</summary>
	public const double MaxNoise = 1000.0;

	/// <summary>A setting held to its bounds; a non-finite one becomes <paramref name="fallback"/>.</summary>
	/// <param name="value">The value to hold.</param>
	/// <param name="min">The least value.</param>
	/// <param name="max">The largest value.</param>
	/// <param name="fallback">The value for a non-finite one, the setting's default.</param>
	public static double Clamp(double value, double min, double max, double fallback) =>
		double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
