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

namespace WaveDudeNext.Engine;

/// <summary>
/// An active medium's emission as the user gives it (2026-11-30, Jeroen's choice of a Maxwell–Bloch model over a saturating
/// negative damping; since 2026-12-02 with a pump and an upper-state lifetime, stage 1 of the active medium): a Lorentz emission
/// line at <see cref="Level"/> with a full width at half maximum of <see cref="Bandwidth"/> levels, an amplitude gain of
/// <see cref="FullGain"/> per 100 px at the line's centre while the medium is fully inverted, a <see cref="Saturation"/>
/// intensity at which a steady wave halves the inversion, the pump's <see cref="PumpRate"/>, the upper level's
/// <see cref="Lifetime"/>, the level scheme (<see cref="ThreeLevel"/>) and spontaneous emission of strength <see cref="Noise"/>.
/// </summary>
/// <remarks>
/// The engines simulate it per cell in the time domain: a polarisation G = κ·g of the line, with g″ + γg′ + ω_a²g = −N·u, added to
/// the displacement as the dispersion's P is, ∂²(ε∞u + P + G)/∂t² = ∇²u, and the inversion N of the line, the upper level's share
/// less the lower level's: dN/dt = W·(1 − N) − (N − N_low)/τ + β·u·g′. The pump W raises emitters from the ground; the upper
/// level decays with the lifetime τ; a wave the medium amplifies (u·g′ below 0 on average) drains N, which is the saturation. In a
/// four-level medium the line's lower level empties at once, N is the upper share, 0 to 1, and N_low is 0: unpumped the medium is
/// transparent. In a three-level one the line ends on the ground, N = upper − ground runs from −1 to 1 and N_low is −1: unpumped
/// the medium absorbs, and it inverts only past the threshold W·τ = 1. Without light N settles at
/// N₀ = (W + N_low/τ)/(W + 1/τ) (<see cref="SteadyInversion"/>) and recovers at the rate R = W + 1/τ; a steady wave of mean square
/// I holds it at N₀/(1 + β·I/(γ·R)), so the inversion halves at I_s = γ·R/β. Near the line's centre the susceptibility is
/// iκN/(γω), so a wave grows by e^(κN/(2nγs)) a pixel (n the index, s the stencil's speed in vacuum, <see cref="GridSpeed"/>).
/// Spontaneous emission is a small random drive of g in each cell and sub-step, weighted with twice the upper level's share, its
/// numbers from a hash of the cell, the sub-step and the project's seed, the same in every engine (<see cref="Noise32"/>). The
/// relaxation is stepped exactly, N₀ + (N − N₀)·e^(−RΔt), so no pump or lifetime makes it unstable. Immutable; any thread.
/// </remarks>
/// <param name="Index">The part's refractive index, which the gain per pixel depends on.</param>
/// <param name="Level">The source level at the centre of the emission line, 1 to 255.</param>
/// <param name="Bandwidth">The line's full width at half maximum in source levels.</param>
/// <param name="FullGain">The amplitude's growth factor per 100 px at the line's centre in a fully inverted medium, 1 for none.</param>
/// <param name="Saturation">The mean square field (the intensity picture's value at an intensity scale of 1) at which a steady wave halves the inversion.</param>
/// <param name="PumpRate">The pump's rate W in 1/steps.</param>
/// <param name="Noise">The strength of the spontaneous emission, 0 for a pure amplifier; 1 makes noise of about <see cref="NoiseUnit"/> of the field.</param>
/// <param name="Lifetime">The upper level's lifetime τ in steps.</param>
/// <param name="ThreeLevel">Whether the line ends on the ground (three-level); else on a lower level that empties at once (four-level).</param>
/// <param name="AbsorptionLevel">The source level at the centre of the absorption band (stage 2, 2026-12-02).</param>
/// <param name="AbsorptionBandwidth">The absorption band's full width at half maximum in source levels.</param>
/// <param name="AbsorptionDepth">By how much the band divides a weak wave's amplitude over 100 px when every emitter is on the ground; 1 for no band.</param>
/// <param name="AbsorptionSaturation">The mean square field at which a steady wave in the band halves its absorption by emptying the ground.</param>
/// <param name="QuantumEfficiency">The share of the upper level's decays that emit, 0 to 1: the spontaneous emission's (fluorescence's) strength.</param>
/// <remarks>
/// Stage 2 (2026-12-02): an absorption band, a second polarisation A = κ_a·a with a″ + γ_a·a′ + ω_b²·a = g·u, g the ground's
/// share, which takes energy from waves in the band as a medium of inversion −g would; the energy taken raises emitters to the
/// upper level, de/dt += β_a·u·a′ (optical pumping), so a strong wave empties the ground and the band bleaches; with the pump and
/// the decay the ground recovers at R. A steady wave of mean square I in the band pumps at β_a·I/γ_a, so with β_a = γ_a·R/I_sa the
/// absorption of the medium without light halves at about I_sa. The spontaneous emission's drive is 2·√(η·e), e the upper level's
/// share: its power follows the excited population, and a medium of efficiency 0 does not glow.
/// Stage 3 (2026-12-02): a dark state, reversible bleaching. A share φ (<see cref="BleachYield"/>) of the upper level's decays goes
/// to a dark state instead of the ground, which neither absorbs nor emits, and returns to the ground with its own lifetime τ_d
/// (<see cref="DarkLifetime"/>): dd/dt = φ·e/τ − d/τ_d. So a medium lit long enough piles its emitters up in the dark state and
/// its band fades, recovering slowly once the light is gone. The engines step the upper share e and the dark share d, each exactly
/// for the other held over a sub-step, e towards W·(1 − d)/R and d towards φ·τ_d·e/τ; the line's inversion is
/// N = e + N_low·(1 − e − d), the ground's share 1 − e − d.
/// </remarks>
/// <param name="BleachYield">The share of the upper level's decays that go to the dark state, 0 to 1 (stage 3).</param>
/// <param name="DarkLifetime">The dark state's lifetime τ_d in steps.</param>
public sealed record GainMaterial(double Index, double Level, double Bandwidth, double FullGain, double Saturation, double PumpRate, double Noise, double Lifetime, bool ThreeLevel,
	double AbsorptionLevel = 70, double AbsorptionBandwidth = 10, double AbsorptionDepth = 1, double AbsorptionSaturation = 0.01, double QuantumEfficiency = 1,
	double BleachYield = 0, double DarkLifetime = 10000)
{
	/// <summary>The dark state's gain from the upper level, d_eq = <see cref="DarkFill"/>·e: φ·τ_d/τ.</summary>
	public double DarkFill => Math.Clamp(BleachYield, 0.0, 1.0) * Math.Max(DarkLifetime, 1.0) / Math.Max(Lifetime, 1.0);

	/// <summary>The upper level's share without light: W/R held back by what the dark state takes, (W/R)/(1 + (W/R)·φ·τ_d/τ).</summary>
	public double SteadyExcited => Math.Max(PumpRate, 0.0) / RecoveryRate / (1.0 + Math.Max(PumpRate, 0.0) / RecoveryRate * DarkFill);

	/// <summary>The dark state's share without light, φ·τ_d/τ times the upper level's.</summary>
	public double SteadyDark => DarkFill * SteadyExcited;

	/// <summary>Whether the medium has an absorption band: a depth above 1.</summary>
	public bool HasAbsorption => AbsorptionDepth > 1.0;

	/// <summary>Whether the medium does anything at all: it amplifies (a gain above 1) or absorbs (a band); a medium of neither paints as plain glass.</summary>
	public bool IsActive => FullGain > 1.0 || HasAbsorption;

	/// <summary>The absorption band's centre ω_b in radians per step for a <paramref name="frequencyScale"/>, at most <see cref="MaxCentre"/>.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double AbsorptionCentre(double frequencyScale) => Math.Min(AbsorptionLevel / 255.0 * 0.5 * frequencyScale, MaxCentre);

	/// <summary>The absorption band's width γ_a in radians per step, at most its centre.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double AbsorptionWidth(double frequencyScale) => Math.Min(AbsorptionBandwidth / 255.0 * 0.5 * frequencyScale, AbsorptionCentre(frequencyScale));

	/// <summary>The absorption band's coupling κ_a: 2nγ_a·s·ln(depth)/100, held as the emission line's is (<see cref="HoldCoupling"/>).</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	/// <param name="speed">The stencil's speed in vacuum (<see cref="GridSpeed"/>).</param>
	public double AbsorptionCoupling(double frequencyScale, double speed) =>
		HoldCoupling(2.0 * Math.Max(Index, 1.0) * AbsorptionWidth(frequencyScale) * speed * Math.Log(Math.Max(AbsorptionDepth, 1.0)) / 100.0, AbsorptionCentre(frequencyScale));

	/// <summary>
	/// A line's coupling held to what is stable: at most <see cref="MaxCouplingShare"/> of ω², and at most a tenth of 4 − ω², so a
	/// cell the line absorbs in keeps the stencil's speed limit at the grid's highest frequency, where the line's push lowers the
	/// permittivity by κ·4/(4 − ω²) (2026-12-02, the lesson of the dispersive glass; it bites only above about 1.2 rad a step).
	/// </summary>
	private static double HoldCoupling(double coupling, double centre) =>
		Math.Clamp(double.IsFinite(coupling) ? coupling : 0.0, 0.0, Math.Min(MaxCouplingShare * centre * centre, 0.1 * (4.0 - centre * centre)));

	/// <summary>The absorbed energy's lift of the upper level's share per unit of u·a′: γ_a·R/I_sa.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double AbsorptionDrain(double frequencyScale) =>
		AbsorptionSaturation > 0.0 ? AbsorptionWidth(frequencyScale) * RecoveryRate / AbsorptionSaturation : 0.0;

	/// <summary>The inversion's least value, N_low: −1 for a three-level medium (all on the ground), 0 for a four-level one.</summary>
	public double LowerInversion => ThreeLevel ? -1.0 : 0.0;

	/// <summary>The rate R = W + 1/τ at which the inversion recovers after a wave has drained it, in 1/steps.</summary>
	public double RecoveryRate => Math.Max(PumpRate, 0.0) + 1.0 / Math.Max(Lifetime, 1.0);

	/// <summary>
	/// The inversion N₀ the medium settles at without light, where every run starts: e + N_low·(1 − e − d) of the steady shares,
	/// (W + N_low/τ)/(W + 1/τ) without a dark state.
	/// </summary>
	public double SteadyInversion => SteadyExcited + LowerInversion * (1.0 - SteadyExcited - SteadyDark);

	/// <summary>The amplitude's growth over 100 px at the line's centre in the medium without light, <see cref="FullGain"/> to the power N₀; below 1 a three-level medium under its threshold absorbs.</summary>
	public double SteadyGain => Math.Pow(Math.Max(FullGain, 1.0), SteadyInversion);

	/// <summary>
	/// The highest line centre in radians per step, as <see cref="DispersiveMaterial.MaxResonance"/>: the leapfrog of the
	/// polarisation is stable for ω_aΔt below 2, which only a frequency scale above about 3.6 would pass at level 255.
	/// </summary>
	public const double MaxCentre = DispersiveMaterial.MaxResonance;

	/// <summary>
	/// The largest coupling κ as a share of ω_a² (2026-11-30, mine): the static permittivity of a fully inverted cell is
	/// ε∞ − κ/ω_a², and below 0 the cell would not amplify a wave but grow without one. Half of ε∞'s least value, 1, keeps it at
	/// a half or more; it bounds the gain only of a line far below the middle levels with a wide band.
	/// </summary>
	public const double MaxCouplingShare = 0.5;

	/// <summary>The noise drive of g per step at <see cref="Noise"/> 1 times κ, so a part's noise does not depend on its gain (2026-11-30, mine).</summary>
	public const double NoiseUnit = 1e-5;

	/// <summary>The line's centre ω_a in radians per step for a <paramref name="frequencyScale"/> (<see cref="EngineOptions.SourceFrequencyScale"/>), at most <see cref="MaxCentre"/>.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double Centre(double frequencyScale) => Math.Min(Level / 255.0 * 0.5 * frequencyScale, MaxCentre);

	/// <summary>The line's width γ in radians per step (the full width at half maximum of the gain), at most the centre.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double Width(double frequencyScale) => Math.Min(Bandwidth / 255.0 * 0.5 * frequencyScale, Centre(frequencyScale));

	/// <summary>
	/// The speed of a wave in vacuum in cells per step on a stencil (2026-11-30, measured): 1 on the 4th-order Laplacian, √0.316 on
	/// Jeroen's 9-point one (<see cref="WaveSimulator.EdgeSpeedFactor"/>: level 50 has a wavelength of 21.9 px in glass of 1.5 on
	/// the first and 12.0 px on the second). The gain per pixel depends on it, the gain per step does not.
	/// </summary>
	/// <param name="fourthOrder">Whether the engine steps with the 4th-order Laplacian.</param>
	public static double GridSpeed(bool fourthOrder) => fourthOrder ? 1.0 : WaveSimulator.EdgeSpeedFactor;

	/// <summary>
	/// The coupling κ: the amplitude gain per pixel at the line's centre is κ/(2nγs), so κ = 2nγs·ln(gain)/100 for a gain per
	/// 100 px, held to <see cref="MaxCouplingShare"/> of ω_a² and to what the stencil stays stable with (<see cref="HoldCoupling"/>).
	/// </summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	/// <param name="speed">The stencil's speed in vacuum (<see cref="GridSpeed"/>).</param>
	public double Coupling(double frequencyScale, double speed) =>
		HoldCoupling(2.0 * Math.Max(Index, 1.0) * Width(frequencyScale) * speed * Math.Log(Math.Max(FullGain, 1.0)) / 100.0, Centre(frequencyScale));

	/// <summary>The drain β of the inversion per unit of u·g′: γ·R/I_s, R the recovery rate, so a steady wave of <see cref="Saturation"/> halves the inversion.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	public double Drain(double frequencyScale) => Saturation > 0.0 ? Width(frequencyScale) * RecoveryRate / Saturation : 0.0;

	/// <summary>The amplitude's growth per pixel the engines aim at, κ/(2nγs), for a wave at the line's centre in a fully inverted cell; ln(gain)/100 unless κ is held.</summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	/// <param name="speed">The stencil's speed in vacuum (<see cref="GridSpeed"/>).</param>
	public double GainPerPixel(double frequencyScale, double speed)
	{
		double width = Width(frequencyScale);
		return width > 0.0 && speed > 0.0 ? Coupling(frequencyScale, speed) / (2.0 * Math.Max(Index, 1.0) * width * speed) : 0.0;
	}

	/// <summary>The number of floats a material takes in <see cref="StepConstants"/>.</summary>
	public const int ConstantCount = 22;

	/// <summary>
	/// The constants of one sub-step of <paramref name="subSteps"/> (Δt = 1/subSteps), as every engine takes them, in single
	/// precision: the central differences of g″ + γg′ + ω_a²g = −N·u solved for g's next value,
	/// g⁺ = A·g − B·g⁻ − (CW·g + C·(N·u)), and for the spontaneous emission an oscillator of its own that the field neither drives
	/// nor books to the levels (2026-12-02), s⁺ = (A·s − B·s⁻ − CW·s) + S·ξ·(2·√(η·e)), with h = γΔt/2, A = 2/(1 + h), B = (1 − h)/(1 + h),
	/// C = Δt²/(1 + h), CW = C·ω_a² (0 to 3); then κ, the field's coupling (4); E = e^(−RΔt), the upper level's relaxation of a
	/// sub-step (5); D_e = β/(2(1 − N_low)), the upper level's drain per u·(g⁺ − g⁻) (6); S, half the noise drive of a sub-step,
	/// Noise·NoiseUnit·Δt^1.5/κ (white noise: its variance grows with the time) (7); N₀, the inversion a run starts with (8); N_low
	/// (9); η (10); the absorption band's A_a, B_a, CW_a, C_a as the line's (11 to 14), κ_a (15), D_a, the upper level's lift per
	/// u·(a⁺ − a⁻) (16); G₁ = 1/(1 − N_low) (17); W/R, the upper level's share without light and dark state (18); E_d = e^(−Δt/τ_d),
	/// the dark state's relaxation (19); F = φ·τ_d/τ, the dark state's fill from the upper level (20); d₀, the dark share a run
	/// starts with (21). A step takes the cell's upper share e = (N − N_low·(1 − d))·G₁ and ground share 1 − e − d; the band's
	/// polarisation a⁺ = A_a·a − B_a·a⁻ − (CW_a·a − C_a·(ground·u)); e⁺ = W/R·(1 − d) + (e − W/R·(1 − d))·E + D_e·u·(g⁺ − g⁻) +
	/// D_a·u·(a⁺ − a⁻), d⁺ = F·e + (d − F·e)·E_d, each held to its room; N⁺ = e⁺ + N_low·(1 − e⁺ − d⁺); the field's push gives up
	/// κ·Δ²g + κ·Δ²s + κ_a·Δ²a.
	/// </summary>
	/// <param name="frequencyScale">The simulation's frequency scale.</param>
	/// <param name="subSteps">The engine's sub-steps a step.</param>
	/// <param name="speed">The stencil's speed in vacuum (<see cref="GridSpeed"/>).</param>
	public float[] StepConstants(double frequencyScale, int subSteps, double speed)
	{
		double dt = 1.0 / Math.Max(1, subSteps);
		double centre = Centre(frequencyScale);
		double h = Width(frequencyScale) * dt / 2.0;
		double c = dt * dt / (1.0 + h);
		double coupling = Coupling(frequencyScale, speed);
		double noise = coupling > 0.0 ? Math.Max(Noise, 0.0) * NoiseUnit * dt * Math.Sqrt(dt) / coupling / 2.0 : 0.0;
		double band = AbsorptionCentre(frequencyScale);
		double ha = AbsorptionWidth(frequencyScale) * dt / 2.0;
		double ca = dt * dt / (1.0 + ha);
		double bandCoupling = HasAbsorption ? AbsorptionCoupling(frequencyScale, speed) : 0.0;
		return
		[
			(float)(2.0 / (1.0 + h)),
			(float)((1.0 - h) / (1.0 + h)),
			(float)(c * centre * centre),
			(float)c,
			(float)coupling,
			(float)Math.Exp(-RecoveryRate * dt),
			(float)(Drain(frequencyScale) / 2.0 / (1.0 - LowerInversion)),
			(float)noise,
			(float)SteadyInversion,
			(float)LowerInversion,
			(float)Math.Clamp(QuantumEfficiency, 0.0, 1.0),
			(float)(2.0 / (1.0 + ha)),
			(float)((1.0 - ha) / (1.0 + ha)),
			(float)(ca * band * band),
			(float)ca,
			(float)bandCoupling,
			(float)(bandCoupling > 0.0 ? AbsorptionDrain(frequencyScale) / 2.0 : 0.0),
			(float)(1.0 / (1.0 - LowerInversion)),
			(float)(Math.Max(PumpRate, 0.0) / RecoveryRate),
			(float)Math.Exp(-dt / Math.Max(DarkLifetime, 1.0)),
			(float)DarkFill,
			(float)SteadyDark,
		];
	}

	/// <summary>
	/// The hash of a 32-bit word, "lowbias32" (Chris Wellons' integer hash): every engine's, in 32-bit unsigned arithmetic that
	/// wraps. The noise of a cell in a sub-step is Hash(cell ^ Hash(tick ^ seed)).
	/// </summary>
	/// <param name="x">The word.</param>
	public static uint Hash(uint x)
	{
		unchecked
		{
			x ^= x >> 16;
			x *= 0x7FEB352Du;
			x ^= x >> 15;
			x *= 0x846CA68Bu;
			x ^= x >> 16;
			return x;
		}
	}

	/// <summary>
	/// The noise ξ in [−1, 1) of a cell in a sub-step: the top 24 bits of <see cref="Hash"/>(<paramref name="cell"/> ^
	/// <paramref name="tickHash"/>) as a multiple of 2⁻²³, less 1, which is exact in single precision on every engine.
	/// </summary>
	/// <param name="cell">The cell's index in the unpadded grid, y·width + x.</param>
	/// <param name="tickHash"><see cref="Hash"/>(tick ^ seed), the tick counting the sub-steps since the engine's reset.</param>
	public static float Noise32(uint cell, uint tickHash) => (float)(Hash(cell ^ tickHash) >> 8) * (1f / 8388608f) - 1f;
}
