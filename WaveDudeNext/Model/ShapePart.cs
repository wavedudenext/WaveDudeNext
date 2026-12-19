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

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using WaveDudeNext.Engine;

namespace WaveDudeNext.Model;

/// <summary>The order of a shape part's nonlinear response (<see cref="ShapePart.Nonlinearity"/>).</summary>
public enum Nonlinearity
{
	/// <summary>A linear medium, as every part before.</summary>
	None,
	/// <summary>χ⁽²⁾: a polarisation χ·u², which makes the second harmonic and sum and difference frequencies.</summary>
	SecondOrder,
	/// <summary>χ⁽³⁾: a polarisation χ·u³, an index rising with the intensity (the Kerr effect: self-focusing, self-phase modulation).</summary>
	ThirdOrder,
}

/// <summary>
/// A part that is a plain shape of glass or mirror: the shared material (<see cref="Mirror"/>, <see cref="RefractiveIndex"/>,
/// the coating of <see cref="CoatedPart"/>, <see cref="Absorption"/> over <see cref="AbsorptionRamp"/>) over an outline each subclass
/// generates (<see cref="Vertices"/>): a regular <see cref="PolygonPart"/>, a <see cref="RectanglePart"/>, an
/// <see cref="EllipsePart"/>, a <see cref="TrianglePart"/>, a free <see cref="OutlinePart"/> (one class each, chosen when
/// the part is added: the user's point, 2026-10-18, against a shape mode inside one class).
/// </summary>
public abstract class ShapePart : CoatedPart, IDispersive, IGainMedium
{
	/// <summary>Default <see cref="RefractiveIndex"/>.</summary>
	public const double DefaultIndex = 1.5;

	private bool _mirror;
	private double _refractiveIndex = DefaultIndex;
	private int _absorption;
	private int _absorptionRamp = DefaultAbsorptionRamp;

	/// <summary>Whether the part is a mirror (red 0, a wall no wave gets through) instead of glass; the index, the coating and the absorption are ignored then.</summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Material")]
	[Description("Make the part a mirror instead of glass. The refractive index, the coating and the absorption are ignored then.")]
	public bool Mirror
	{
		get => _mirror;
		set
		{
			if (SetProperty(ref _mirror, value))
			{
				OnPropertyChanged(nameof(IsDispersive));
				OnPropertyChanged(nameof(IsActiveMedium));
			}
		}
	}

	/// <summary>Refractive index of the glass, 1.00 to 2.55 in steps of 0.01; not used by a mirror.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultIndex)]
	[Range(MinIndex, MaxIndex)]
	[Category("Material")]
	[DisplayName("Refractive index")]
	[Description("Refractive index of the glass, 1.00 to 2.55 in steps of 0.01.")]
	public double RefractiveIndex
	{
		get => _refractiveIndex;
		set
		{
			if (SetProperty(ref _refractiveIndex, value))
			{
				RaiseDispersionBounds();
			}
		}
	}

	/// <summary>
	/// How strongly the part absorbs, 0 (not at all) to 255, painted into the scene's blue channel (the engines damp a
	/// cell's velocity by 1 − blue / 255 each step) where it rises over <see cref="AbsorptionRamp"/>; a mirror ignores it.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, MaxAbsorption)]
	[Category("Material")]
	[Description("How strongly the part absorbs waves, 0 (not at all) to 255, as the scene image's blue channel. It rises from nothing at the outline over the absorption ramp, so a wave enters the part instead of being reflected. A mirror ignores it.")]
	public int Absorption
	{
		get => _absorption;
		set => SetProperty(ref _absorption, value);
	}

	/// <summary>Depth in pixels over which the absorption rises from 0 at the outline to <see cref="Absorption"/>; at most half the part's thickness takes effect.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultAbsorptionRamp)]
	[Range(1, MaxAbsorptionRamp)]
	[Category("Material")]
	[DisplayName("Absorption ramp")]
	[Description("Depth in pixels over which the absorption rises from nothing at the outline to its full value; the longer, the less of a wave is reflected. A part thinner than twice the ramp reaches its full absorption in its middle.")]
	public int AbsorptionRamp
	{
		get => _absorptionRamp;
		set => SetProperty(ref _absorptionRamp, value);
	}

	/// <summary>Default <see cref="NonlinearCoefficient"/>.</summary>
	public const double DefaultNonlinearCoefficient = 0.2;

	/// <summary>
	/// Largest <see cref="NonlinearCoefficient"/> of a χ⁽²⁾ part (2026-11-30, Jeroen's request for a compromise, measured on his
	/// third-harmonic test setup, a 3 × 3 array at frequency 50 through a GRIN lens into a 522 × 76 crystal, 2500 steps): at 1
	/// the fundamental is mostly converted already (2f 270 % of 1f), up to 5 the CPU and GPU fields stay within 1e-2 of each
	/// other, from 10 on they part by a full amplitude, the over-driven cascade amplifying the last bits of their arithmetic.
	/// </summary>
	public const double MaxSecondOrderCoefficient = 5.0;

	/// <summary>
	/// Largest <see cref="NonlinearCoefficient"/> of a χ⁽³⁾ part (2026-11-30, measured as <see cref="MaxSecondOrderCoefficient"/>):
	/// 5 to 20 give a clean third harmonic, 44 to 50 % of the fundamental, the engines within 3e-4; at 50 the third harmonic
	/// falls back to 19 % and the engines part by 0.24. The engines' step solves the cubic to float precision up to 50 (six Newton
	/// iterations, four left 1.7e-3 there). The bound of a part without a nonlinearity too, so its value stays as typed.
	/// </summary>
	public const double MaxThirdOrderCoefficient = 20.0;

	private Nonlinearity _nonlinearity;
	private double _nonlinearCoefficient = DefaultNonlinearCoefficient;

	/// <summary>
	/// The order of the glass's nonlinear response (2026-11-18, ported to 0.1.5 on 2026-11-30): none, χ⁽²⁾ (a polarisation
	/// χ·u², second harmonic and sum and difference frequencies) or χ⁽³⁾ (χ·u³, the Kerr effect). Painted into the scene's
	/// nonlinear maps at the pixels whose centre lies inside the outline (<see cref="Parts.PartPainter"/>); a mirror ignores it.
	/// Every engine simulates it (<see cref="Engine.WaveSimulator"/>'s <c>NonlinearNext</c>).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(Nonlinearity.None)]
	[Category("Material")]
	[Description("The glass's nonlinear response: none, second order (χ²: second harmonic, sum and difference frequencies) or third order (χ³: the Kerr effect, an index that rises with the intensity).")]
	public Nonlinearity Nonlinearity
	{
		get => _nonlinearity;
		set
		{
			if (SetProperty(ref _nonlinearity, value))
			{
				// the coefficient follows the order's bound at once, so a χ⁽³⁾ part turned χ⁽²⁾ is never driven past it
				OnPropertyChanged(nameof(MaxNonlinearCoefficient));
				if (NonlinearCoefficient > MaxNonlinearCoefficient)
				{
					NonlinearCoefficient = MaxNonlinearCoefficient;
				}
			}
		}
	}

	/// <summary>
	/// The strength χ of the nonlinear response in the field's units, 0 to <see cref="MaxNonlinearCoefficient"/> (5 for χ⁽²⁾,
	/// 20 for χ⁽³⁾; a bound that depends on the order, so no <c>[Range]</c>): the polarisation χ·u² or χ·u³ added to n²·u. A
	/// source of amplitude 1 makes a field of a few tenths, so a value of 0.1 to 1 shows an effect. The χ⁽²⁾ term saturates at
	/// strong fields (the engine's <c>NonlinearNext</c>), the stronger the coefficient, the earlier, so the glass never turns
	/// faster than the grid allows.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DefaultNonlinearCoefficient)]
	[Category("Material")]
	[DisplayName("Nonlinear coefficient")]
	[Description("The strength of the nonlinear response, 0 to 5 for second order and 0 to 20 for third order: the polarisation χ·u² or χ·u³ added to the glass's n²·u, u being the field. The effect grows with the field, so with the sources' amplitude too. The χ² response saturates at strong fields, the sooner the higher the coefficient.")]
	public double NonlinearCoefficient
	{
		get => _nonlinearCoefficient;
		set => SetProperty(ref _nonlinearCoefficient, value);
	}

	/// <summary>The largest <see cref="NonlinearCoefficient"/> for the part's <see cref="Nonlinearity"/>: <see cref="MaxSecondOrderCoefficient"/> for χ⁽²⁾, else <see cref="MaxThirdOrderCoefficient"/>.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double MaxNonlinearCoefficient => Nonlinearity == Nonlinearity.SecondOrder ? MaxSecondOrderCoefficient : MaxThirdOrderCoefficient;

	/// <summary>Whether the part paints into the nonlinear maps: glass with a nonlinearity and a coefficient above 0.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsNonlinear => !Mirror && Nonlinearity != Nonlinearity.None && NonlinearCoefficient > 0.0;

	private bool _dispersive;
	private int _referenceLevel = DispersionSettings.DefaultReferenceLevel;
	private double _dispersionCoefficient = DispersionSettings.DefaultCoefficient;
	private double _lineWidth = DispersionSettings.DefaultLineWidth;

	/// <summary>
	/// Whether the glass is dispersive (2026-11-30): its index changes with the source level, <see cref="RefractiveIndex"/> at
	/// <see cref="ReferenceLevel"/> and changing by <see cref="DispersionCoefficient"/> over 100 levels there (2026-12-03),
	/// simulated by every engine as a Lorentz line (<see cref="DispersiveMaterial"/>). Painted at the pixels whose centre lies
	/// inside the part (<see cref="Parts.PartPainter"/>); a mirror ignores it.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Material")]
	[Description("Make the glass dispersive: its refractive index changes with a wave's frequency, as a glass's does with the colour of light. The refractive index holds at the reference level and changes there by the dispersion coefficient over 100 levels. A mirror ignores it.")]
	public bool Dispersive
	{
		get => _dispersive;
		set
		{
			if (SetProperty(ref _dispersive, value))
			{
				OnPropertyChanged(nameof(IsDispersive));
			}
		}
	}

	/// <summary>The source level at which <see cref="RefractiveIndex"/> holds when the glass is <see cref="Dispersive"/>, 1 to 255.</summary>
	[XmlAttribute]
	[DefaultValue(DispersionSettings.DefaultReferenceLevel)]
	[Range(DispersionSettings.MinLevel, DispersionSettings.MaxLevel)]
	[Category("Material")]
	[DisplayName("Reference level")]
	[Description("The source frequency level at which the refractive index above holds, 1 to 255.")]
	public int ReferenceLevel
	{
		get => _referenceLevel;
		set
		{
			if (SetProperty(ref _referenceLevel, value))
			{
				RaiseDispersionBounds();
			}
		}
	}

	/// <summary>
	/// How the index changes with the source level at <see cref="ReferenceLevel"/> when the glass is <see cref="Dispersive"/>
	/// (2026-12-03, Jeroen's design): the change over 100 levels, positive for a normal dispersion (the index rising with the
	/// frequency, lossless), negative for an anomalous one (falling, with an absorption line about the reference level of
	/// <see cref="LineWidth"/>). Held so the index stays within 1.00 and 2.55 at every level (<see cref="MinDispersionCoefficient"/>,
	/// <see cref="MaxDispersionCoefficient"/>, bounds that depend on the other settings, within ±<see cref="DispersionSettings.MaxCoefficient"/>;
	/// no <c>[Range]</c>, a dependent bound being named in library_check's list instead).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DispersionSettings.DefaultCoefficient)]
	[Category("Material")]
	[DisplayName("Dispersion coefficient")]
	[Description("How much the refractive index changes over 100 source levels at the reference level: positive, it rises with the frequency (normal dispersion); negative, it falls (anomalous dispersion), which only happens inside an absorption line, so the glass then absorbs about the reference level. The box keeps the index between 1.00 and 2.55 at every level.")]
	public double DispersionCoefficient
	{
		get => _dispersionCoefficient;
		set
		{
			if (SetProperty(ref _dispersionCoefficient, value))
			{
				RaiseDispersionReadouts();
			}
		}
	}

	/// <summary>The width in source levels of the absorption line an anomalous dispersion (a negative <see cref="DispersionCoefficient"/>) is centred on the reference level with (2026-12-03, Jeroen's choice: a setting).</summary>
	[XmlAttribute]
	[DefaultValue(DispersionSettings.DefaultLineWidth)]
	[Range(DispersionSettings.MinLineWidth, DispersionSettings.MaxLineWidth)]
	[Category("Material")]
	[DisplayName("Line width")]
	[Description("For a negative dispersion coefficient: the width in source levels of the absorption line about the reference level. A narrow line absorbs less but is anomalous over fewer levels.")]
	public double LineWidth
	{
		get => _lineWidth;
		set
		{
			if (SetProperty(ref _lineWidth, value))
			{
				RaiseDispersionBounds();
			}
		}
	}

	/// <summary>The most negative <see cref="DispersionCoefficient"/> the other settings allow (<see cref="DispersiveMaterial.CoefficientBounds"/>).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double MinDispersionCoefficient => DispersionSettings.NormalizeCoefficient(-1e9, RefractiveIndex, ReferenceLevel, LineWidth);

	/// <summary>The largest <see cref="DispersionCoefficient"/> the other settings allow (<see cref="DispersiveMaterial.CoefficientBounds"/>).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double MaxDispersionCoefficient => DispersionSettings.NormalizeCoefficient(1e9, RefractiveIndex, ReferenceLevel, LineWidth);

	/// <summary>Whether the glass is an anomalous dispersion, so the line's width means something to it.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsAnomalousDispersion => DispersionCoefficient < 0.0;

	/// <summary>The share of a wave's amplitude an anomalous glass takes per wavelength at its reference level (<see cref="DispersiveMaterial.LossPerWavelength"/>); 0 for a normal one.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double DispersionLoss => Dispersion.LossPerWavelength;

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsDispersive => !Mirror && Dispersive;

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public DispersiveMaterial Dispersion => new(RefractiveIndex, ReferenceLevel, DispersionCoefficient, LineWidth);

	/// <summary>Tells a form that the coefficient's bounds and the readouts may have moved.</summary>
	private void RaiseDispersionBounds()
	{
		OnPropertyChanged(nameof(MinDispersionCoefficient));
		OnPropertyChanged(nameof(MaxDispersionCoefficient));
		RaiseDispersionReadouts();
	}

	/// <summary>Tells a form that the readouts of the dispersion may have moved.</summary>
	private void RaiseDispersionReadouts()
	{
		OnPropertyChanged(nameof(IsAnomalousDispersion));
		OnPropertyChanged(nameof(DispersionLoss));
	}

	private bool _activeMedium;
	private int _emissionCentre = GainSettings.DefaultCentre;
	private double _emissionBandwidth = GainSettings.DefaultBandwidth;
	private double _emissionGain = GainSettings.DefaultSmallSignalGain;
	private double _saturationIntensity = GainSettings.DefaultSaturation;
	private double _pumpRate = GainSettings.DefaultPumpRate;
	private double _lifetime = GainSettings.DefaultLifetime;
	private LevelScheme _levelScheme = LevelScheme.FourLevel;
	private double _spontaneousEmission = GainSettings.DefaultNoise;
	private int _absorptionCentre = GainSettings.DefaultAbsorptionCentre;
	private double _absorptionBandwidth = GainSettings.DefaultAbsorptionBandwidth;
	private double _absorptionDepth = GainSettings.DefaultAbsorptionDepth;
	private double _absorptionSaturation = GainSettings.DefaultAbsorptionSaturation;
	private double _quantumEfficiency = GainSettings.DefaultQuantumEfficiency;
	private double _bleachYield = GainSettings.DefaultBleachYield;
	private double _darkLifetime = GainSettings.DefaultDarkLifetime;

	/// <summary>
	/// Whether the glass is an active medium (2026-11-30 as a laser gain medium, Jeroen's request, a Maxwell–Bloch model; the active
	/// medium since 2026-12-02): a pump raises its emitters to an upper level, from which they decay with <see cref="Lifetime"/>; the
	/// inversion amplifies waves within a band about <see cref="EmissionCentre"/>, a strong wave drains it (saturation), and its
	/// spontaneous emission lets it lase between two reflectors (<see cref="GainMaterial"/>). Painted at the pixels whose centre
	/// lies inside the part; only the geometric shapes can be one (<see cref="CanBeActiveMedium"/>); a mirror ignores it.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Material")]
	[DisplayName("Active medium")]
	[Description("Make the glass an active medium: a pump raises its emitters to an upper level, from which they decay over their lifetime. Where more are up than down, waves of frequencies near the emission line are amplified until they drain the medium (saturation), and its spontaneous emission lets it lase between two reflectors. A mirror part is a full wall, so for a beam to leave the cavity make one end a partial reflector, for example a Bragg reflector with few layers. A mirror ignores it.")]
	public bool ActiveMedium
	{
		get => _activeMedium;
		set
		{
			if (SetProperty(ref _activeMedium, value))
			{
				OnPropertyChanged(nameof(IsActiveMedium));
			}
		}
	}

	/// <summary>The source level at the centre of the emission line, 1 to 255.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultCentre)]
	[Range(GainSettings.MinCentre, GainSettings.MaxCentre)]
	[Category("Material")]
	[DisplayName("Emission centre")]
	[Description("The source frequency level at the middle of the emission line, the band the medium amplifies, 1 to 255.")]
	public int EmissionCentre
	{
		get => _emissionCentre;
		set => SetMedium(ref _emissionCentre, value);
	}

	/// <summary>The width of the emission line at half its height, in source levels.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultBandwidth)]
	[Range(GainSettings.MinBandwidth, GainSettings.MaxBandwidth)]
	[Category("Material")]
	[DisplayName("Emission bandwidth")]
	[Description("The width of the emission line in source levels, where the gain has fallen to half its value at the centre.")]
	public double EmissionBandwidth
	{
		get => _emissionBandwidth;
		set => SetMedium(ref _emissionBandwidth, value);
	}

	/// <summary>The amplitude's growth over 100 px at the line's centre in a fully inverted medium, 1 for none.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultSmallSignalGain)]
	[Range(GainSettings.MinSmallSignalGain, GainSettings.MaxSmallSignalGain)]
	[Category("Material")]
	[DisplayName("Gain at full inversion")]
	[Description("By how much a weak wave at the line's centre would grow over 100 px of a fully inverted medium: 2 doubles its amplitude, 1 amplifies nothing. The medium's actual gain follows from its inversion, which the pump and the lifetime set.")]
	public double EmissionGain
	{
		get => _emissionGain;
		set
		{
			if (SetProperty(ref _emissionGain, value))
			{
				OnPropertyChanged(nameof(SteadyGain));
				OnPropertyChanged(nameof(Preset));
			}
		}
	}

	/// <summary>The mean square field (the intensity picture's value at an intensity scale of 1) at which a steady wave halves the inversion.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultSaturation)]
	[Range(GainSettings.MinSaturation, GainSettings.MaxSaturation)]
	[Category("Material")]
	[DisplayName("Saturation level")]
	[Description("The intensity, as the intensity picture shows it at an intensity scale of 1, at which a steady wave halves the inversion and so the gain. A stronger wave drains the medium further, which limits the power a laser builds up.")]
	public double SaturationIntensity
	{
		get => _saturationIntensity;
		set => SetMedium(ref _saturationIntensity, value);
	}

	/// <summary>The pump's rate in 1/steps: the share of the emitters on the ground it raises to the upper level a step.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultPumpRate)]
	[Range(GainSettings.MinPumpRate, GainSettings.MaxPumpRate)]
	[Category("Material")]
	[DisplayName("Pump rate")]
	[Description("The share of the emitters on the ground the pump raises to the upper level a step. Against the lifetime it sets the inversion: a four-level medium inverts with any pump, a three-level one only once the pump times the lifetime exceeds 1. After a wave has drained it, the medium recovers at the pump rate plus one over the lifetime.")]
	public double PumpRate
	{
		get => _pumpRate;
		set
		{
			if (SetProperty(ref _pumpRate, value))
			{
				RaiseSteadyState();
			}
		}
	}

	/// <summary>The upper level's lifetime in steps (2026-12-02).</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultLifetime)]
	[Range(GainSettings.MinLifetime, GainSettings.MaxLifetime)]
	[Category("Material")]
	[DisplayName("Lifetime")]
	[Description("How long, in steps, an emitter stays on the upper level before it decays by itself. A long lifetime stores the pump's energy: a slow medium makes a laser pulse and ring before it settles.")]
	public double Lifetime
	{
		get => _lifetime;
		set
		{
			if (SetProperty(ref _lifetime, value))
			{
				RaiseSteadyState();
			}
		}
	}

	/// <summary>Where the emission line ends: on a lower level that empties at once (four-level), or on the ground (three-level) (2026-12-02).</summary>
	[XmlAttribute]
	[DefaultValue(LevelScheme.FourLevel)]
	[Category("Material")]
	[DisplayName("Level scheme")]
	[Description("Where the emission line ends. Four-level: on a lower level that empties at once, so the unpumped medium is transparent and any pump inverts it. Three-level: on the ground, so the unpumped medium absorbs at the line and inverts only once the pump times the lifetime exceeds 1.")]
	public LevelScheme LevelScheme
	{
		get => _levelScheme;
		set
		{
			if (SetProperty(ref _levelScheme, value))
			{
				RaiseSteadyState();
			}
		}
	}

	/// <summary>The strength of the spontaneous emission, 0 for a pure amplifier.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultNoise)]
	[Range(GainSettings.MinNoise, GainSettings.MaxNoise)]
	[Category("Material")]
	[DisplayName("Spontaneous emission")]
	[Description("The strength of the medium's spontaneous emission, a weak random wave from the emitters on the upper level, from which a laser starts. 0 makes a pure amplifier, which only amplifies waves that enter it. The noise follows the project's random seed.")]
	public double SpontaneousEmission
	{
		get => _spontaneousEmission;
		set => SetMedium(ref _spontaneousEmission, value);
	}

	/// <summary>The source level at the centre of the absorption band (stage 2, 2026-12-02), 1 to 255.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultAbsorptionCentre)]
	[Range(GainSettings.MinCentre, GainSettings.MaxCentre)]
	[Category("Material")]
	[DisplayName("Absorption band centre")]
	[Description("The source frequency level at the middle of the absorption band, 1 to 255. Waves in the band are absorbed by the emitters on the ground, which their energy raises to the upper level: the light pumps the medium. A dye absorbs at higher frequencies than it emits.")]
	public int AbsorptionCentre
	{
		get => _absorptionCentre;
		set => SetMedium(ref _absorptionCentre, value);
	}

	/// <summary>The width of the absorption band at half its height, in source levels.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultAbsorptionBandwidth)]
	[Range(GainSettings.MinBandwidth, GainSettings.MaxBandwidth)]
	[Category("Material")]
	[DisplayName("Absorption bandwidth")]
	[Description("The width of the absorption band in source levels, where the absorption has fallen to half its value at the centre.")]
	public double AbsorptionBandwidth
	{
		get => _absorptionBandwidth;
		set => SetMedium(ref _absorptionBandwidth, value);
	}

	/// <summary>By how much the band divides a weak wave's amplitude over 100 px with every emitter on the ground; 1 for no band.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultAbsorptionDepth)]
	[Range(GainSettings.MinAbsorptionDepth, GainSettings.MaxAbsorptionDepth)]
	[Category("Material")]
	[DisplayName("Band absorption")]
	[Description("By how much a weak wave at the band's centre is weakened over 100 px with every emitter on the ground: 2 halves its amplitude, 1 is no absorption band. As a strong wave raises the emitters, the ground empties and the band bleaches; it recovers with the lifetime.")]
	public double AbsorptionDepth
	{
		get => _absorptionDepth;
		set => SetMedium(ref _absorptionDepth, value);
	}

	/// <summary>The mean square field at which a steady wave in the band halves its absorption by emptying the ground.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultAbsorptionSaturation)]
	[Range(GainSettings.MinSaturation, GainSettings.MaxSaturation)]
	[Category("Material")]
	[DisplayName("Bleaching level")]
	[Description("The intensity, as the intensity picture shows it at an intensity scale of 1, at which a steady wave in the absorption band raises enough emitters to halve the band's absorption: the medium bleaches. Low values make a saturable absorber, as for a Q-switch.")]
	public double AbsorptionSaturation
	{
		get => _absorptionSaturation;
		set => SetMedium(ref _absorptionSaturation, value);
	}

	/// <summary>The share of the upper level's decays that emit, 0 to 1.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultQuantumEfficiency)]
	[Range(0.0, 1.0)]
	[Category("Material")]
	[DisplayName("Quantum efficiency")]
	[Description("The share of the emitters' decays from the upper level that emit light at the emission line, 0 to 1: high for a fluorescent dye, which glows after it was lit; 0 for an absorber that turns the light into heat, as a saturable absorber or a bleaching dye.")]
	public double QuantumEfficiency
	{
		get => _quantumEfficiency;
		set => SetMedium(ref _quantumEfficiency, value);
	}

	/// <summary>The share of the upper level's decays that go to a dark state instead of the ground (stage 3, 2026-12-02), 0 to 1.</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultBleachYield)]
	[Range(0.0, 1.0)]
	[Category("Material")]
	[DisplayName("Bleaching yield")]
	[Description("The share of the emitters' decays from the upper level that go to a dark state instead of the ground, 0 to 1. A dark emitter neither absorbs nor emits until it returns to the ground over the dark-state lifetime: light that keeps raising the emitters piles them up there, and the band and the glow fade, which is reversible photobleaching. 0 is no dark state.")]
	public double BleachYield
	{
		get => _bleachYield;
		set
		{
			if (SetProperty(ref _bleachYield, value))
			{
				RaiseSteadyState();
			}
		}
	}

	/// <summary>The dark state's lifetime in steps (stage 3, 2026-12-02).</summary>
	[XmlAttribute]
	[DefaultValue(GainSettings.DefaultDarkLifetime)]
	[Range(GainSettings.MinLifetime, GainSettings.MaxLifetime)]
	[Category("Material")]
	[DisplayName("Dark-state lifetime")]
	[Description("How long, in steps, an emitter stays in the dark state before it returns to the ground: how slowly a bleached medium recovers.")]
	public double DarkLifetime
	{
		get => _darkLifetime;
		set
		{
			if (SetProperty(ref _darkLifetime, value))
			{
				RaiseSteadyState();
			}
		}
	}

	/// <summary>The inversion the medium settles at without light, where every run starts (<see cref="GainMaterial.SteadyInversion"/>), for the form's readout.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double SteadyInversion => Gain.SteadyInversion;

	/// <summary>The amplitude's growth over 100 px at the line's centre in the medium without light (<see cref="GainMaterial.SteadyGain"/>), for the form's readout: below 1 it absorbs.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double SteadyGain => Gain.SteadyGain;

	/// <summary>Tells a form that the readouts of the medium without light may have changed.</summary>
	private void RaiseSteadyState()
	{
		OnPropertyChanged(nameof(SteadyInversion));
		OnPropertyChanged(nameof(SteadyGain));
		OnPropertyChanged(nameof(Preset));
	}

	/// <summary>Sets an active-medium setting and tells a form that the matching <see cref="Preset"/> may have changed.</summary>
	private void SetMedium<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
	{
		if (SetProperty(ref field, value, name))
		{
			OnPropertyChanged(nameof(Preset));
		}
	}

	/// <summary>
	/// The preset the active-medium settings match, <see cref="ActiveMediumPreset.Custom"/> for none (stage 4, 2026-12-02); setting
	/// one sets every active-medium setting but <see cref="EmissionCentre"/>, the absorption band placed relative to it, and setting
	/// Custom changes nothing. Not stored.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public ActiveMediumPreset Preset
	{
		get
		{
			foreach (ActiveMediumPreset preset in Enum.GetValues<ActiveMediumPreset>())
			{
				if (MediumPreset.Of(preset) is { } p && p.EmissionBandwidth == EmissionBandwidth && p.EmissionGain == EmissionGain && p.Scheme == LevelScheme
					&& p.PumpRate == PumpRate && p.Lifetime == Lifetime && p.Saturation == SaturationIntensity && p.Noise == SpontaneousEmission
					&& PresetBandCentre(p) == AbsorptionCentre && p.AbsorptionBandwidth == AbsorptionBandwidth && p.AbsorptionDepth == AbsorptionDepth
					&& p.AbsorptionSaturation == AbsorptionSaturation && p.QuantumEfficiency == QuantumEfficiency && p.BleachYield == BleachYield && p.DarkLifetime == DarkLifetime)
				{
					return preset;
				}
			}
			return ActiveMediumPreset.Custom;
		}
		set
		{
			if (MediumPreset.Of(value) is not { } p)
			{
				// Custom changes nothing; a box that took it reads back the preset the settings still match
				OnPropertyChanged(nameof(Preset));
				return;
			}
			EmissionBandwidth = p.EmissionBandwidth;
			EmissionGain = p.EmissionGain;
			LevelScheme = p.Scheme;
			PumpRate = p.PumpRate;
			Lifetime = p.Lifetime;
			SaturationIntensity = p.Saturation;
			SpontaneousEmission = p.Noise;
			AbsorptionCentre = PresetBandCentre(p);
			AbsorptionBandwidth = p.AbsorptionBandwidth;
			AbsorptionDepth = p.AbsorptionDepth;
			AbsorptionSaturation = p.AbsorptionSaturation;
			QuantumEfficiency = p.QuantumEfficiency;
			BleachYield = p.BleachYield;
			DarkLifetime = p.DarkLifetime;
		}
	}

	/// <summary>A preset's absorption band centre for this part's emission centre, held to the levels there are.</summary>
	private int PresetBandCentre(MediumPreset preset) => Math.Clamp(EmissionCentre + preset.AbsorptionOffset, GainSettings.MinCentre, GainSettings.MaxCentre);

	/// <summary>
	/// Whether this kind can be an active medium at all: only the geometric shapes (polygon, rectangle, ellipse, triangle,
	/// outline; 2026-12-02, Jeroen's choice), which override it; every other kind's form shows no active-medium rows and its
	/// <see cref="ActiveMedium"/> <see cref="Normalize"/> clears.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public virtual bool CanBeActiveMedium => false;

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsActiveMedium => CanBeActiveMedium && !Mirror && ActiveMedium;

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public GainMaterial Gain => new(RefractiveIndex, EmissionCentre, EmissionBandwidth, EmissionGain, SaturationIntensity, PumpRate, SpontaneousEmission, Lifetime, LevelScheme == LevelScheme.ThreeLevel,
		AbsorptionCentre, AbsorptionBandwidth, AbsorptionDepth, AbsorptionSaturation, QuantumEfficiency, BleachYield, DarkLifetime);

	/// <summary>The outline's vertices relative to the centre, before rotation, in canvas pixels; fewer than three paint nothing. Out-of-range values are guarded, not written back.</summary>
	public abstract (double X, double Y)[] Vertices();

	/// <inheritdoc/>
	public override double AxisReach => Vertices().Select(v => Math.Abs(v.X)).DefaultIfEmpty(0.0).Max();

	/// <inheritdoc/>
	public override (double X, double Y)[] Outline() => Vertices();

	/// <inheritdoc/>
	public override void Normalize()
	{
		base.Normalize();
		RefractiveIndex = NormalizeIndex(RefractiveIndex);
		Absorption = Math.Clamp(Absorption, 0, MaxAbsorption);
		AbsorptionRamp = Math.Clamp(AbsorptionRamp, 1, MaxAbsorptionRamp);
		NonlinearCoefficient = double.IsFinite(NonlinearCoefficient) ? Math.Clamp(NonlinearCoefficient, 0.0, MaxNonlinearCoefficient) : DefaultNonlinearCoefficient;
		ReferenceLevel = Math.Clamp(ReferenceLevel, DispersionSettings.MinLevel, DispersionSettings.MaxLevel);
		LineWidth = DispersionSettings.NormalizeLineWidth(LineWidth);
		// held by the other settings only where it acts: a glass without dispersion keeps what it has, so an index of 1.00, which
		// allows no dispersion, does not write a coefficient of 0 into every file
		DispersionCoefficient = Dispersive
			? DispersionSettings.NormalizeCoefficient(DispersionCoefficient, RefractiveIndex, ReferenceLevel, LineWidth)
			: DispersionSettings.NormalizeCoefficient(DispersionCoefficient);
		if (!CanBeActiveMedium)
		{
			ActiveMedium = false;
		}
		EmissionCentre = Math.Clamp(EmissionCentre, GainSettings.MinCentre, GainSettings.MaxCentre);
		EmissionBandwidth = GainSettings.Clamp(EmissionBandwidth, GainSettings.MinBandwidth, GainSettings.MaxBandwidth, GainSettings.DefaultBandwidth);
		EmissionGain = GainSettings.Clamp(EmissionGain, GainSettings.MinSmallSignalGain, GainSettings.MaxSmallSignalGain, GainSettings.DefaultSmallSignalGain);
		SaturationIntensity = GainSettings.Clamp(SaturationIntensity, GainSettings.MinSaturation, GainSettings.MaxSaturation, GainSettings.DefaultSaturation);
		PumpRate = GainSettings.Clamp(PumpRate, GainSettings.MinPumpRate, GainSettings.MaxPumpRate, GainSettings.DefaultPumpRate);
		Lifetime = GainSettings.Clamp(Lifetime, GainSettings.MinLifetime, GainSettings.MaxLifetime, GainSettings.DefaultLifetime);
		LevelScheme = Enum.IsDefined(LevelScheme) ? LevelScheme : LevelScheme.FourLevel;
		SpontaneousEmission = GainSettings.Clamp(SpontaneousEmission, GainSettings.MinNoise, GainSettings.MaxNoise, GainSettings.DefaultNoise);
		AbsorptionCentre = Math.Clamp(AbsorptionCentre, GainSettings.MinCentre, GainSettings.MaxCentre);
		AbsorptionBandwidth = GainSettings.Clamp(AbsorptionBandwidth, GainSettings.MinBandwidth, GainSettings.MaxBandwidth, GainSettings.DefaultAbsorptionBandwidth);
		AbsorptionDepth = GainSettings.Clamp(AbsorptionDepth, GainSettings.MinAbsorptionDepth, GainSettings.MaxAbsorptionDepth, GainSettings.DefaultAbsorptionDepth);
		AbsorptionSaturation = GainSettings.Clamp(AbsorptionSaturation, GainSettings.MinSaturation, GainSettings.MaxSaturation, GainSettings.DefaultAbsorptionSaturation);
		QuantumEfficiency = GainSettings.Clamp(QuantumEfficiency, 0.0, 1.0, GainSettings.DefaultQuantumEfficiency);
		BleachYield = GainSettings.Clamp(BleachYield, 0.0, 1.0, GainSettings.DefaultBleachYield);
		DarkLifetime = GainSettings.Clamp(DarkLifetime, GainSettings.MinLifetime, GainSettings.MaxLifetime, GainSettings.DefaultDarkLifetime);
	}
}
