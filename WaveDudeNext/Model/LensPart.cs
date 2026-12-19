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
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using WaveDudeNext.Engine;

namespace WaveDudeNext.Model;

/// <summary>The shape of one surface of a <see cref="LensPart"/> as it reads: bowing outward, flat, or bowing inward (<see cref="LensPart.ShapeOf"/>).</summary>
public enum SurfaceShape
{
	/// <summary>No bow worth a pixel: a radius of 0, or a sag at the rim under half a pixel.</summary>
	Flat,
	/// <summary>Bowing outward, away from the lens.</summary>
	Convex,
	/// <summary>Bowing inward, into the lens.</summary>
	Concave,
}

/// <summary>
/// A part the Add part menus make other than by its class alone (2026-12-02, Jeroen's request), the parameter of their entry
/// where a kind's entry has the class (<see cref="Project.AddPart(PartPreset, int, int)"/>): <see cref="Mirror"/> is a
/// <see cref="LensPart"/> that starts as a mirror; the other four (2026-12-03, Jeroen's request) are a <see cref="RectanglePart"/>
/// with a material set, named by what it is.
/// </summary>
public enum PartPreset
{
	/// <summary>A concave mirror with a flat back (<see cref="LensPart.PrepareMirror"/>).</summary>
	Mirror,

	/// <summary>A rectangle that is an active medium with the gain medium's settings (<see cref="ActiveMediumPreset.GainMedium"/>).</summary>
	GainMedium,

	/// <summary>A rectangle of glass with a second-order nonlinearity (<see cref="Nonlinearity.SecondOrder"/>).</summary>
	NonlinearMaterial,

	/// <summary>A rectangle that is an active medium with the fluorescent dye's settings (<see cref="ActiveMediumPreset.Fluorescent"/>).</summary>
	Fluorescent,

	/// <summary>A rectangle that is an active medium with the saturable absorber's settings (<see cref="ActiveMediumPreset.SaturableAbsorber"/>).</summary>
	SaturableAbsorber,
}

/// <summary>
/// A lens, or a curved or flat mirror when <see cref="Mirror"/> is set: the strip of <see cref="Diameter"/> across
/// the axis between two spherical surfaces of radii <see cref="R1"/> (left, facing -x') and <see cref="R2"/>
/// (right), <see cref="Thickness"/> apart on the axis. A radius is signed: R1 &gt; 0 and R2 &lt; 0 bulge outward
/// (biconvex), 0 is flat. The diameter and the centre thickness are the lens's bulk; the radii fit them: a radius
/// too curved for them is raised to the smallest that fits (<see cref="FitRadii(int, int, double, double, int)"/>), so the lens always fills its
/// diameter and the edge thickness is never negative (the user's point, 2026-10-18: a diameter of 2000 with the
/// default radii gave a tiny lens, since the surfaces crossed long before the rim).
/// </summary>
public class LensPart : CoatedPart, IDispersive
{
	/// <summary>Default <see cref="RefractiveIndex"/>.</summary>
	public const double DefaultIndex = 1.5;
	/// <summary>Default <see cref="Diameter"/> in pixels.</summary>
	public const int DefaultDiameter = 200;
	/// <summary>Default <see cref="R1"/> in pixels.</summary>
	public const double DefaultR1 = 300.0;
	/// <summary>Default <see cref="R2"/> in pixels.</summary>
	public const double DefaultR2 = -300.0;
	/// <summary>Default <see cref="Thickness"/> in pixels.</summary>
	public const int DefaultThickness = 40;

	private bool _mirror;
	private double _refractiveIndex = DefaultIndex;
	private int _absorption;
	private int _absorptionRamp = DefaultAbsorptionRamp;
	private int _diameter = DefaultDiameter;
	private double _r1 = DefaultR1;
	private double _r2 = DefaultR2;
	private int _thickness = DefaultThickness;

	/// <summary>A new lens's <see cref="Diameter"/> (2026-12-02, Jeroen's choice; <see cref="PrepareNew"/>).</summary>
	public const int NewDiameter = 300;
	/// <summary>A new lens's <see cref="Thickness"/>.</summary>
	public const int NewLensThickness = 60;
	/// <summary>A new lens's <see cref="R1"/>; its <see cref="R2"/> is the negative, a biconvex lens.</summary>
	public const double NewLensRadius = 500.0;
	/// <summary>A new mirror's <see cref="Thickness"/> (<see cref="PrepareMirror"/>).</summary>
	public const int NewMirrorThickness = 40;
	/// <summary>A new mirror's <see cref="R1"/>, a concave face; its <see cref="R2"/> is 0, a flat back.</summary>
	public const double NewMirrorRadius = -500.0;

	/// <inheritdoc/>
	public override string NameStem => "Lens";

	/// <summary>
	/// A new lens (2026-12-02, Jeroen's choice): <see cref="NewDiameter"/> across, <see cref="NewLensThickness"/> thick, radii of
	/// ±<see cref="NewLensRadius"/>. Set on a part the menu makes, not as the file's defaults, which a file left out of it would
	/// change (see <see cref="Project.CurrentVersion"/>).
	/// </summary>
	public override void PrepareNew()
	{
		Diameter = NewDiameter;
		Thickness = NewLensThickness;
		R1 = NewLensRadius;
		R2 = -NewLensRadius;
	}

	/// <summary>
	/// A new mirror (2026-12-02, Jeroen's choice; the Add part menus' Mirror entry, <see cref="Project.AddMirror"/>): a concave
	/// face of radius <see cref="NewMirrorRadius"/> with a flat back, <see cref="NewDiameter"/> across, <see cref="NewMirrorThickness"/>
	/// thick, <see cref="Mirror"/> set.
	/// </summary>
	public void PrepareMirror()
	{
		Diameter = NewDiameter;
		Thickness = NewMirrorThickness;
		R1 = NewMirrorRadius;
		R2 = 0.0;
		Mirror = true;
	}

	/// <summary>
	/// How many zones of equal width each curved surface is cut into from the axis to the rim, the arc restarted at the
	/// vertex plane at each zone's inner edge (a <see cref="FresnelLensPart"/>, 2026-11-07): 1 for the plain lens, whose
	/// surfaces are whole arcs. The sag that counts for the fit, the reach, the edge thickness and the vertex handles is
	/// the outer zone's (<see cref="ZoneSag(double, double, int, ZoneDivision, double)"/>), the deepest. Not stored here.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public virtual int ZoneCount => 1;

	/// <summary>How the zones are divided over the radius (<see cref="Model.ZoneDivision"/>): equal in width unless a Fresnel lens says otherwise. Not stored here.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public virtual ZoneDivision ZoneDivision => ZoneDivision.EqualWidth;

	/// <summary>Whether the part is a mirror (red 0, a wall no wave gets through) instead of a lens; the index, the coating and the absorption are ignored then.</summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Material")]
	[Description("Make the part a mirror instead of a lens. The refractive index, the coating and the absorption are ignored then.")]
	public bool Mirror
	{
		get => _mirror;
		set
		{
			if (SetProperty(ref _mirror, value))
			{
				OnPropertyChanged(nameof(IsDispersive));
			}
		}
	}

	/// <summary>
	/// <paramref name="name"/> with the word Lens replaced by Mirror when <paramref name="mirror"/> is set and Mirror by Lens
	/// when not, so "Lens 1" ticked as a mirror reads "Mirror 1" and unticked "Lens 1" again (2026-10-29, the user's design); a
	/// name with neither word is as given. The English stems, whatever the language, as <see cref="NameStem"/> is. The window
	/// applies it when the user ticks the box, not the setter, so a loaded, pasted or undone name stays what it was.
	/// </summary>
	public static string MirrorName(string name, bool mirror) =>
		mirror ? WordLens.Replace(name, "Mirror") : WordMirror.Replace(name, "Lens");

	private static readonly Regex WordLens = new(@"\bLens\b", RegexOptions.CultureInvariant);
	private static readonly Regex WordMirror = new(@"\bMirror\b", RegexOptions.CultureInvariant);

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

	private bool _dispersive;
	private int _referenceLevel = DispersionSettings.DefaultReferenceLevel;
	private double _dispersionCoefficient = DispersionSettings.DefaultCoefficient;
	private double _lineWidth = DispersionSettings.DefaultLineWidth;

	/// <summary>
	/// Whether the glass is dispersive (2026-11-30): its index changes with the source level, <see cref="RefractiveIndex"/> at
	/// <see cref="ReferenceLevel"/> and changing by <see cref="DispersionCoefficient"/> over 100 levels there (2026-12-03), as
	/// <see cref="ShapePart.Dispersive"/>; a lens of it focuses each level at another distance. A mirror ignores it.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Material")]
	[Description("Make the glass dispersive: its refractive index changes with a wave's frequency, as a glass's does with the colour of light, so the lens focuses each frequency at another distance. The refractive index holds at the reference level and changes there by the dispersion coefficient over 100 levels. A mirror ignores it.")]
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

	/// <summary>How the index changes over 100 source levels at <see cref="ReferenceLevel"/>, positive normal, negative anomalous (2026-12-03); see <see cref="ShapePart.DispersionCoefficient"/>.</summary>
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

	/// <summary>The width in source levels of an anomalous dispersion's absorption line; see <see cref="ShapePart.LineWidth"/>.</summary>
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

	/// <summary>Extent across the axis in pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultDiameter)]
	[Range(2, int.MaxValue)]
	[Category("Shape")]
	[Description("Extent across the axis in pixels.")]
	public int Diameter
	{
		get => _diameter;
		set => SetProperty(ref _diameter, value);
	}

	/// <summary>Radius of the first surface (facing -x') in pixels: positive bulges outward, negative is concave, 0 is flat; raised when too curved for the diameter and thickness.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultR1)]
	[Category("Shape")]
	[DisplayName("R1")]
	[Description("Radius of the first surface in pixels: positive bulges outward, negative is concave, 0 is flat. A radius too curved for the diameter and the centre thickness is raised to the smallest that fits.")]
	public double R1
	{
		get => _r1;
		set
		{
			if (SetProperty(ref _r1, value))
			{
				OnPropertyChanged(nameof(IsConcave));
			}
		}
	}

	/// <summary>Radius of the second surface (facing +x') in pixels: negative bulges outward, positive is concave, 0 is flat; raised when too curved for the diameter and thickness.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultR2)]
	[Category("Shape")]
	[DisplayName("R2")]
	[Description("Radius of the second surface in pixels: negative bulges outward, positive is concave, 0 is flat. A radius too curved for the diameter and the centre thickness is raised to the smallest that fits.")]
	public double R2
	{
		get => _r2;
		set
		{
			if (SetProperty(ref _r2, value))
			{
				OnPropertyChanged(nameof(IsConcave));
			}
		}
	}

	/// <summary>
	/// Whether the lens diverges: the lensmaker's sum of curvatures, 1/R1 − 1/R2, is negative (a flat surface counts
	/// 0). Setting it to the other state turns the lens around by flipping the sign of both radii, so biconvex becomes
	/// biconcave and plano-convex plano-concave (the user's proposal, 2026-10-18). Not stored: the radii are.
	/// </summary>
	[XmlIgnore]
	[Category("Shape")]
	[DisplayName("Concave (diverging)")]
	[Description("Whether the lens diverges, its surfaces curving inward. Ticking it turns the lens around by flipping the sign of both radii; a flat surface stays flat.")]
	public bool IsConcave
	{
		get => (R1 == 0.0 ? 0.0 : 1.0 / R1) - (R2 == 0.0 ? 0.0 : 1.0 / R2) < 0.0;
		set
		{
			if (value != IsConcave)
			{
				R1 = -R1;
				R2 = -R2;
			}
		}
	}

	/// <summary>The lowest <see cref="Conic1"/> and <see cref="Conic2"/>.</summary>
	public const double MinConic = -100.0;
	/// <summary>The highest <see cref="Conic1"/> and <see cref="Conic2"/>.</summary>
	public const double MaxConic = 100.0;

	private double _conic1;
	private double _conic2;

	/// <summary>
	/// The conic constant K of the first surface, <see cref="R1"/>'s (2026-12-02, Jeroen's request, one for each surface): a
	/// surface of radius R is the conic section z(y) = c·y² / (1 + √(1 − (1 + K)·c²·y²)), c = 1/R, the radius being its curvature
	/// at the vertex: 0 a circle, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate one.
	/// A flat surface stays flat. Above −1 the conic ends at |y| = |R| / √(1 + K), so a radius is raised to at least half the
	/// diameter times √(1 + K) (<see cref="MinRadius"/>), as a circle's is to half the diameter.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(MinConic, MaxConic)]
	[Category("Shape")]
	[DisplayName("Conic R1")]
	[Description("The conic constant of the first surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R1 is its curvature at the vertex; a flat surface stays flat.")]
	public double Conic1
	{
		get => _conic1;
		set => SetProperty(ref _conic1, value);
	}

	/// <summary>The conic constant of the second surface, <see cref="R2"/>'s, as <see cref="Conic1"/> is the first's.</summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(MinConic, MaxConic)]
	[Category("Shape")]
	[DisplayName("Conic R2")]
	[Description("The conic constant of the second surface: 0 a sphere, −1 a parabola, below −1 a hyperbola, between −1 and 0 a prolate ellipse, above 0 an oblate ellipse. R2 is its curvature at the vertex; a flat surface stays flat.")]
	public double Conic2
	{
		get => _conic2;
		set => SetProperty(ref _conic2, value);
	}

	/// <summary>Distance between the two surfaces on the axis in pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultThickness)]
	[Range(1, int.MaxValue)]
	[Category("Shape")]
	[DisplayName("Centre thickness")]
	[Description("Distance between the two surfaces on the axis in pixels.")]
	public int Thickness
	{
		get => _thickness;
		set => SetProperty(ref _thickness, value);
	}

	/// <inheritdoc/>
	public override double AxisReach
	{
		get
		{
			(double r1, double r2) = FittedRadii();
			double half = Math.Max(2, Diameter) / 2.0;
			return Math.Max(1, Thickness) / 2.0 + Math.Max(ZoneSag(r1, half, ZoneCount, ZoneDivision, ConicOf(1)), ZoneSag(r2, half, ZoneCount, ZoneDivision, ConicOf(2)));
		}
	}

	/// <summary>The conic constant of surface <paramref name="surface"/> (1 or 2) as the geometry uses it: <see cref="Conic1"/> or <see cref="Conic2"/> within its range, 0 when not finite.</summary>
	public double ConicOf(int surface) => GuardConic(surface == 1 ? Conic1 : Conic2);

	/// <summary>A conic constant within <see cref="MinConic"/> and <see cref="MaxConic"/>, 0 when not finite.</summary>
	public static double GuardConic(double conic) => double.IsFinite(conic) ? Math.Clamp(conic, MinConic, MaxConic) : 0.0;

	/// <summary>Points per surface of the drawn outline.</summary>
	private const int OutlineSteps = 32;

	/// <inheritdoc/>
	public override (double X, double Y)[] Outline()
	{
		(double r1, double r2) = FittedRadii();
		double half = Math.Max(2, Diameter) / 2.0;
		double vertex = Math.Max(1, Thickness) / 2.0;
		var points = new (double X, double Y)[2 * (OutlineSteps + 1)];
		for (int i = 0; i <= OutlineSteps; i++)
		{
			// down the first surface, then up the second
			double y1 = OutlineHeight(i, half, ConicOf(1));
			double y2 = OutlineHeight(i, half, ConicOf(2));
			points[i] = (-vertex + SurfaceSag(r1, y1, ConicOf(1)), y1);
			points[2 * OutlineSteps + 1 - i] = (vertex + SurfaceSag(r2, y2, ConicOf(2)), y2);
		}
		return points;
	}

	/// <summary>
	/// The height of outline point <paramref name="i"/> of <see cref="OutlineSteps"/> on a surface of constant
	/// <paramref name="conic"/>: evenly spaced across the diameter for a circle, as ever; for a conic spaced by the sine,
	/// −half·cos(π·i/steps), closer together towards the rim (2026-12-02, Jeroen's report: an oblate ellipse whose radius is the
	/// least that spans the diameter turns along the axis at the rim, and the last even step drew a straight chord across that turn).
	/// </summary>
	private static double OutlineHeight(int i, double half, double conic) =>
		conic == 0.0 ? -half + 2.0 * half * i / OutlineSteps
		: i == 0 ? -half : i == OutlineSteps ? half : -half * Math.Cos(Math.PI * i / OutlineSteps);

	/// <summary>
	/// Where a surface of signed <paramref name="radius"/> and conic constant <paramref name="conic"/> lies along x' at
	/// <paramref name="y"/> from the axis, relative to its vertex: 0 for flat, positive toward +x'. Beyond the end of a conic
	/// above −1, |R| / √(1 + K), it stays at the end's sag.
	/// </summary>
	public static double SurfaceSag(double radius, double y, double conic = 0.0)
	{
		if (radius == 0.0)
		{
			return 0.0;
		}
		if (conic == 0.0)
		{
			double inside = Math.Max(0.0, radius * radius - y * y);
			return radius - Math.CopySign(Math.Sqrt(inside), radius);
		}
		return Math.CopySign(ConicSag(Math.Abs(radius), Math.Abs(y), conic), radius);
	}

	/// <summary>
	/// The sag of a conic of vertex radius <paramref name="magnitude"/> (positive) and constant <paramref name="conic"/> at
	/// <paramref name="across"/> (≥ 0) from the axis: y² / (R·(1 + √(1 − (1 + K)·y²/R²))), which holds for every K, a
	/// parabola's y²/2R included; above −1 the conic ends at R / √(1 + K), and a point beyond it takes the end's sag, R / (1 + K).
	/// </summary>
	private static double ConicSag(double magnitude, double across, double conic)
	{
		double rise = 1.0 + conic;
		double h = rise > 0.0 ? Math.Min(across, magnitude / Math.Sqrt(rise)) : across;
		double ratio = h / magnitude;
		return h * ratio / (1.0 + Math.Sqrt(Math.Max(0.0, 1.0 - rise * ratio * ratio)));
	}

	/// <summary>
	/// The slope dz/dy of a surface of signed <paramref name="radius"/> and constant <paramref name="conic"/> at <paramref name="y"/>:
	/// c·y / √(1 − (1 + K)·c²·y²), infinite at the end of a conic above −1 and beyond it; 0 for a flat surface. For the painter's
	/// depth across a conic surface.
	/// </summary>
	public static double SurfaceSlope(double radius, double y, double conic)
	{
		if (radius == 0.0)
		{
			return 0.0;
		}
		double c = 1.0 / radius;
		double inside = 1.0 - (1.0 + conic) * c * c * y * y;
		return inside > 0.0 ? c * y / Math.Sqrt(inside) : Math.CopySign(double.PositiveInfinity, c * y);
	}

	/// <summary>
	/// The smallest vertex radius a surface spanning <paramref name="half"/> from the axis may have with constant
	/// <paramref name="conic"/>: <paramref name="half"/>·√(1 + K) above −1, where the conic ends at |R| / √(1 + K); none (0) for a
	/// parabola or a hyperbola, which reach any height. <paramref name="half"/> itself for a circle.
	/// </summary>
	public static double MinRadius(double half, double conic) => conic == 0.0 ? half : conic > -1.0 ? half * Math.Sqrt(1.0 + conic) : 0.0;

	/// <summary>Thickness at the rim in pixels: the centre thickness less what the convex surfaces take, plus what the concave ones add; never negative after <see cref="FitRadii(int, int, double, double, int)"/>.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double EdgeThickness
	{
		get
		{
			(double r1, double r2) = FittedRadii();
			double half = Math.Max(2, Diameter) / 2.0;
			return Math.Max(1, Thickness) - Math.CopySign(ZoneSag(r1, half, ZoneCount, ZoneDivision, ConicOf(1)), r1) + Math.CopySign(ZoneSag(r2, half, ZoneCount, ZoneDivision, ConicOf(2)), r2);
		}
	}

	/// <summary><see cref="ZoneSag(double, double, int, ZoneDivision, double)"/> for zones of equal width.</summary>
	public static double ZoneSag(double radius, double half, int zones) => ZoneSag(radius, half, zones, ZoneDivision.EqualWidth);

	/// <summary>
	/// How far the deepest of <paramref name="zones"/> zones of a surface of radius <paramref name="radius"/> bows out
	/// beyond its own start at the vertex plane, in pixels: the whole sag for one zone (<see cref="Sag"/>); for zones of
	/// equal width the outer zone's, the sag at <paramref name="half"/> less the sag at its inner edge, since the sag grows
	/// ever faster outward; for zones of equal depth every zone's, the whole sag over the count. The fit and the edge
	/// thickness reckon with it.
	/// </summary>
	public static double ZoneSag(double radius, double half, int zones, ZoneDivision division, double conic = 0.0) =>
		zones <= 1 ? Sag(radius, half, conic)
		: division == ZoneDivision.EqualDepth ? Sag(radius, half, conic) / zones
		: Sag(radius, half, conic) - Sag(radius, half * (zones - 1) / zones, conic);

	/// <summary>
	/// Where zone boundary <paramref name="k"/> (0 the axis, <paramref name="zones"/> the rim) of a surface of radius
	/// <paramref name="radius"/> lies from the axis, in pixels: k / zones of <paramref name="half"/> for zones of equal
	/// width; for zones of equal depth where the sag reaches k / zones of the rim's, √(R² − (R − k·S/N)²), the zones
	/// narrowing outward (a flat surface is divided by width, having no sag). For a conic of constant <paramref name="conic"/> the
	/// height where the sag is z, √(2·|R|·z − (1 + K)·z²).
	/// </summary>
	public static double ZoneBound(double radius, double half, int zones, ZoneDivision division, int k, double conic = 0.0)
	{
		zones = Math.Max(1, zones);
		k = Math.Clamp(k, 0, zones);
		if (division == ZoneDivision.EqualWidth || radius == 0.0 || k == zones)
		{
			return half * k / zones;
		}
		double a = Math.Abs(radius);
		if (conic != 0.0)
		{
			double z = Sag(radius, half, conic) * k / zones;
			return Math.Min(half, Math.Sqrt(Math.Max(0.0, 2.0 * a * z - (1.0 + conic) * z * z)));
		}
		double along = a - Sag(radius, half) * k / zones;
		return Math.Sqrt(Math.Max(0.0, a * a - along * along));
	}

	/// <summary>The zone, 0 to <paramref name="zones"/> − 1, that <paramref name="across"/> pixels from the axis lies in, by the division's boundaries (<see cref="ZoneBound"/>).</summary>
	public static int ZoneIndex(double radius, double half, int zones, ZoneDivision division, double across, double conic = 0.0)
	{
		zones = Math.Max(1, zones);
		double share = division == ZoneDivision.EqualWidth || radius == 0.0 || Sag(radius, half, conic) <= 0.0
			? across / half
			: Sag(radius, Math.Min(across, half), conic) / Sag(radius, half, conic);
		return Math.Clamp((int)(share * zones), 0, zones - 1);
	}

	/// <summary>Where the profile of a surface of signed <paramref name="radius"/> meets the rim, relative to its vertex, with <paramref name="zones"/> zones: <see cref="SurfaceSag"/> at the rim less the sag at the outer zone's inner edge.</summary>
	private static double ProfileSag(double radius, double half, int zones, ZoneDivision division, double conic) =>
		zones <= 1 ? SurfaceSag(radius, half, conic) : SurfaceSag(radius, half, conic) - SurfaceSag(radius, ZoneBound(radius, half, zones, division, zones - 1, conic), conic);

	/// <summary>The radii as this lens uses them: <see cref="FitRadii(int, int, double, double, int, ZoneDivision, double, double)"/> of its values, <see cref="ZoneCount"/>, <see cref="ZoneDivision"/> and the two conic constants.</summary>
	protected (double R1, double R2) FittedRadii() => FitRadii(Diameter, Thickness, R1, R2, ZoneCount, ZoneDivision, ConicOf(1), ConicOf(2));

	/// <summary>
	/// The shape of a surface whose radius, signed so that positive bows outward, is <paramref name="outward"/> on a lens of
	/// <paramref name="diameter"/>: flat for 0 or when its sag at the rim is under half a pixel (the rule of
	/// <see cref="SetVertex(int, double, double, double)"/>; 2026-10-29, the user's report: Example 1's mirror of radii 14401
	/// on 104 px, a sag of a tenth of a pixel, showed as biconvex), else convex or concave by the sign. R1 is signed so; R2
	/// bows outward when negative, so it is passed negated.
	/// </summary>
	public static SurfaceShape ShapeOf(double outward, int diameter) =>
		!double.IsFinite(outward) || Sag(outward, Math.Max(2, diameter) / 2.0) < 0.5 ? SurfaceShape.Flat : outward > 0.0 ? SurfaceShape.Convex : SurfaceShape.Concave;

	/// <summary>How far a surface of radius <paramref name="radius"/> and conic constant <paramref name="conic"/> bows out beyond its vertex at <paramref name="half"/> (half the diameter) from the axis, in pixels; 0 for a flat surface.</summary>
	public static double Sag(double radius, double half, double conic = 0.0)
	{
		if (radius == 0.0)
		{
			return 0.0;
		}
		double a = Math.Abs(radius);
		if (conic != 0.0)
		{
			return ConicSag(a, half, conic);
		}
		double h = Math.Min(a, half);
		return a - Math.Sqrt(a * a - h * h);
	}

	/// <summary>
	/// The radii as the lens uses them: a non-finite or zero radius is flat; a magnitude below half the diameter
	/// becomes half the diameter (the arc must span the rim); and when the convex surfaces (R1 &gt; 0, R2 &lt; 0)
	/// would bow out by more than the centre thickness plus what the concave ones add, they are flattened in
	/// proportion to the radius at which their sags just fit, so the surfaces meet at the rim and not before it.
	/// Shared by <see cref="Normalize"/>, the painter and the readouts, so all see the same lens.
	/// </summary>
	public static (double R1, double R2) FitRadii(int diameter, int thickness, double r1, double r2) => FitRadii(diameter, thickness, r1, r2, 1);

	/// <summary>
	/// <see cref="FitRadii(int, int, double, double)"/> for a surface cut into <paramref name="zones"/> zones (a Fresnel lens):
	/// the sag that must fit is the outer zone's (<see cref="ZoneSag(double, double, int, ZoneDivision, double)"/>), the deepest, so a thin plate holds radii a whole
	/// lens could not; and the outer zone's outer edge is where two surfaces would meet first, since within every zone and
	/// from zone to zone the convex surfaces' loss outgrows the concave ones' gain.
	/// </summary>
	public static (double R1, double R2) FitRadii(int diameter, int thickness, double r1, double r2, int zones) =>
		FitRadii(diameter, thickness, r1, r2, zones, ZoneDivision.EqualWidth);

	/// <summary><see cref="FitRadii(int, int, double, double, int)"/> with the zones divided as <paramref name="division"/> says: the deepest zone's sag (<see cref="ZoneSag(double, double, int, ZoneDivision, double)"/>) must fit.</summary>
	public static (double R1, double R2) FitRadii(int diameter, int thickness, double r1, double r2, int zones, ZoneDivision division) =>
		FitRadii(diameter, thickness, r1, r2, zones, division, 0.0, 0.0);

	/// <summary>
	/// <see cref="FitRadii(int, int, double, double, int, ZoneDivision)"/> for surfaces of conic constants <paramref name="conic1"/>
	/// and <paramref name="conic2"/> (2026-12-02): a radius is raised to at least <see cref="MinRadius"/> of its surface's, so the
	/// conic spans the rim, and the sags that must fit are the conics'.
	/// </summary>
	public static (double R1, double R2) FitRadii(int diameter, int thickness, double r1, double r2, int zones, ZoneDivision division, double conic1, double conic2)
	{
		double half = Math.Max(2, diameter) / 2.0;
		zones = Math.Max(1, zones);
		conic1 = GuardConic(conic1);
		conic2 = GuardConic(conic2);
		r1 = GuardRadius(r1, half, conic1);
		r2 = GuardRadius(r2, half, conic2);
		double sag1 = ZoneSag(r1, half, zones, division, conic1);
		double sag2 = ZoneSag(r2, half, zones, division, conic2);
		double convex = (r1 > 0.0 ? sag1 : 0.0) + (r2 < 0.0 ? sag2 : 0.0);
		double budget = Math.Max(1, thickness) + (r1 < 0.0 ? sag1 : 0.0) + (r2 > 0.0 ? sag2 : 0.0);
		// a hair over the budget (the floating point of a stretched lens's sags) is no case for a refit
		if (convex > budget + 1e-9)
		{
			double scale = budget / convex;
			if (r1 > 0.0)
			{
				r1 = RadiusForSag(half, zones, division, sag1 * scale, conic1);
			}
			if (r2 < 0.0)
			{
				r2 = -RadiusForSag(half, zones, division, sag2 * scale, conic2);
			}
		}
		return (r1, r2);
	}

	/// <summary>The radius whose deepest zone's sag (<see cref="ZoneSag(double, double, int, ZoneDivision, double)"/>) at <paramref name="half"/> from the axis with <paramref name="zones"/> zones is <paramref name="sag"/>, rounded up to a whole pixel (a flatter surface still fits).</summary>
	private static double RadiusForSag(double half, int zones, ZoneDivision division, double sag, double conic) => Math.Ceiling(RadiusOfZoneSag(half, zones, division, sag, conic));

	/// <summary>
	/// The radius, at least <paramref name="half"/>, whose deepest zone's sag (<see cref="ZoneSag(double, double, int, ZoneDivision, double)"/>)
	/// is <paramref name="sag"/>: the sagitta (h² + s²) / 2s of the whole sag for one zone and for zones of equal depth
	/// (whose whole sag is the count times the zone's); for zones of equal width found by bisection, the outer zone's sag
	/// falling steadily from the hemisphere's at a radius of half toward 0 as the radius grows (a sag the hemisphere
	/// cannot reach gives half).
	/// </summary>
	private static double RadiusOfZoneSag(double half, int zones, ZoneDivision division, double sag, double conic = 0.0)
	{
		if (conic != 0.0)
		{
			return RadiusOfConicZoneSag(half, zones, division, sag, conic);
		}
		if (zones <= 1 || division == ZoneDivision.EqualDepth)
		{
			double whole = Math.Min(half, sag * Math.Max(1, zones));
			return (half * half + whole * whole) / (2.0 * whole);
		}
		if (sag >= ZoneSag(half, half, zones))
		{
			return half;
		}
		double low = half, high = half * 2.0;
		while (ZoneSag(high, half, zones) > sag)
		{
			high *= 2.0;
		}
		for (int i = 0; i < 100 && high - low > 1e-9 * high; i++)
		{
			double mid = (low + high) / 2.0;
			if (ZoneSag(mid, half, zones) > sag)
			{
				low = mid;
			}
			else
			{
				high = mid;
			}
		}
		return high;
	}

	/// <summary>
	/// <see cref="RadiusOfZoneSag"/> for a conic of constant <paramref name="conic"/> (2026-12-02): the radius, at least
	/// <see cref="MinRadius"/> (a hair above 0 for a parabola or a hyperbola), whose deepest zone's sag is <paramref name="sag"/>:
	/// for one zone and for zones of equal depth the conic through the rim and the vertex, (h² + (1 + K)·z²) / 2z, z the whole sag;
	/// for zones of equal width found by bisection, the sag falling steadily as the radius grows; a sag the smallest radius cannot
	/// reach gives that radius.
	/// </summary>
	private static double RadiusOfConicZoneSag(double half, int zones, ZoneDivision division, double sag, double conic)
	{
		double low = Math.Max(MinRadius(half, conic), half * 1e-6);
		if (sag >= ZoneSag(low, half, zones, division, conic))
		{
			return low;
		}
		if (zones <= 1 || division == ZoneDivision.EqualDepth)
		{
			double whole = sag * Math.Max(1, zones);
			return Math.Max(low, (half * half + (1.0 + conic) * whole * whole) / (2.0 * whole));
		}
		double high = Math.Max(low * 2.0, half);
		while (ZoneSag(high, half, zones, division, conic) > sag)
		{
			high *= 2.0;
		}
		for (int i = 0; i < 200 && high - low > 1e-9 * high; i++)
		{
			double mid = (low + high) / 2.0;
			if (ZoneSag(mid, half, zones, division, conic) > sag)
			{
				low = mid;
			}
			else
			{
				high = mid;
			}
		}
		return high;
	}

	/// <summary>
	/// Sets the diameter and the centre thickness the size grip stands for, the surfaces kept (2026-12-02, Jeroen's request: a
	/// grip that made a lens or mirror thinner changed its radii of curvature; until then the grip stretched the profile, the
	/// radii refitted, since 2026-10-26): R1, R2 and the conic constants stay, and the grip stops where they would no longer
	/// fit. Thinner, it stops at the least centre thickness the surfaces allow at the diameter (<see cref="LeastThickness"/>:
	/// the convex sags less the concave ones, the edge then 0); wider, at the largest diameter they allow at the thickness:
	/// no wider than a curved surface reaches (half its radius, or where its conic ends, <see cref="MinRadius"/>) and no wider
	/// than leaves the edge 0. Pulled diagonally inward the diameter goes first, so the thinner lens it allows is allowed.
	/// Typed values are fitted as before (<see cref="FitRadii(int, int, double, double)"/>).
	/// </summary>
	/// <param name="diameter">The diameter asked for, in pixels.</param>
	/// <param name="thickness">The centre thickness asked for, in pixels.</param>
	public void SetExtents(int diameter, int thickness)
	{
		(double r1, double r2) = FittedRadii();
		int widest = Math.Max(2, Math.Min(Math.Max(2, diameter), WidestReach(r1, r2)));
		// thinner no further than the surfaces allow at the diameter the lens keeps or shrinks to
		int thick = Math.Max(Math.Max(1, thickness), LeastThickness(Math.Min(widest, Diameter), r1, r2));
		// wider no further than the surfaces fit in that thickness
		int across = widest;
		if (LeastThickness(across, r1, r2) > thick)
		{
			int low = Math.Min(Diameter, across), high = across;
			while (high - low > 1)
			{
				int mid = (low + high) / 2;
				if (LeastThickness(mid, r1, r2) <= thick)
				{
					low = mid;
				}
				else
				{
					high = mid;
				}
			}
			across = low;
		}
		// the thicker value first, so no state in between has the radii fitted
		if (thick > Thickness)
		{
			Thickness = thick;
		}
		Diameter = across;
		Thickness = thick;
	}

	/// <summary>
	/// The least centre thickness, a whole pixel of at least 1, at which surfaces of radii <paramref name="r1"/> and
	/// <paramref name="r2"/> with this lens's conics and zones fit a diameter of <paramref name="diameter"/> without a refit: the
	/// convex surfaces' deepest zones' sags less what the concave ones add (<see cref="FitRadii(int, int, double, double, int, ZoneDivision, double, double)"/>'s budget).
	/// </summary>
	private int LeastThickness(int diameter, double r1, double r2)
	{
		double half = Math.Max(2, diameter) / 2.0;
		double sag1 = ZoneSag(r1, half, ZoneCount, ZoneDivision, ConicOf(1));
		double sag2 = ZoneSag(r2, half, ZoneCount, ZoneDivision, ConicOf(2));
		double convex = (r1 > 0.0 ? sag1 : 0.0) + (r2 < 0.0 ? sag2 : 0.0);
		double concave = (r1 < 0.0 ? sag1 : 0.0) + (r2 > 0.0 ? sag2 : 0.0);
		return Math.Max(1, (int)Math.Ceiling(convex - concave - 1e-9));
	}

	/// <summary>The widest diameter, in whole pixels, a curved surface of radius <paramref name="r1"/> or <paramref name="r2"/> spans with its conic: twice the height where it ends (<see cref="MinRadius"/>); no limit for flat surfaces, parabolas and hyperbolas.</summary>
	private int WidestReach(double r1, double r2)
	{
		double reach = double.PositiveInfinity;
		foreach ((double radius, double conic) in new[] { (r1, ConicOf(1)), (r2, ConicOf(2)) })
		{
			if (radius != 0.0 && (conic == 0.0 || conic > -1.0))
			{
				reach = Math.Min(reach, conic == 0.0 ? Math.Abs(radius) : Math.Abs(radius) / Math.Sqrt(1.0 + conic));
			}
		}
		return double.IsFinite(reach) ? (int)Math.Floor(2.0 * reach + 1e-9) : int.MaxValue;
	}

	/// <summary>
	/// The radius, signed as <paramref name="sag"/> is, whose surface <paramref name="surface"/> (1 or 2) has that sag at
	/// <paramref name="half"/> from the axis: the sagitta (h² + s²) / 2s; 0 for no sag. Rounded to a hundredth of a pixel
	/// (2026-10-28, Jeroen's report: a dragged vertex or grip left sixteen decimals in the box and the file), surface 1's
	/// towards +∞ and surface 2's towards −∞, which makes a convex surface a hair flatter and a concave one a hair deeper, never
	/// the other way, so the rounding never brings on the refit of <see cref="FitRadii(int, int, double, double, int)"/> for a lens whose surfaces meet at the rim.
	/// </summary>
	private double RadiusOfSag(int surface, double half, double sag)
	{
		if (sag == 0.0)
		{
			return 0.0;
		}
		// with zones the sag is the outer zone's (the profile at the rim), the radius found by bisection
		double hundredths = Math.CopySign(RadiusOfZoneSag(half, ZoneCount, ZoneDivision, Math.Abs(sag), ConicOf(surface)), sag) * 100.0;
		return (surface == 1 ? Math.Ceiling(hundredths) : Math.Floor(hundredths)) / 100.0;
	}

	/// <summary>
	/// The deepest sag a surface spanning <paramref name="half"/> from the axis can have with constant <paramref name="conic"/>, for
	/// the grip and the vertex handles: a hemisphere's, <paramref name="half"/>, for a circle; half / √(1 + K) above −1 (the
	/// conic of <see cref="MinRadius"/>); none for a parabola or a hyperbola, which the fit of the radii then bounds.
	/// </summary>
	private static double SagLimit(double half, double conic) =>
		conic == 0.0 ? half : conic > -1.0 ? half / Math.Sqrt(1.0 + conic) : double.PositiveInfinity;

	/// <summary>Where the vertex of surface <paramref name="surface"/> (1 the left, 2 the right) sits on the axis in the part frame: ∓<see cref="Thickness"/> / 2.</summary>
	public double VertexX(int surface) => (surface == 1 ? -1 : 1) * Math.Max(1, Thickness) / 2.0;

	/// <summary>Where surface <paramref name="surface"/> meets the rim, on the axis in the part frame: its vertex plus its sag at the half diameter, the radii as fitted.</summary>
	public double RimX(int surface)
	{
		(double r1, double r2) = FittedRadii();
		return VertexX(surface) + ProfileSag(surface == 1 ? r1 : r2, Math.Max(2, Diameter) / 2.0, ZoneCount, ZoneDivision, ConicOf(surface));
	}

	/// <summary>
	/// Moves the vertex of surface <paramref name="surface"/> to <paramref name="x"/> on the axis (part frame), the surface's
	/// rim and the other surface held (2026-10-26, Jeroen's proposal, a handle on each vertex): the sag at the rim changes and
	/// with it the radius; pulled outward the surface bulges, pushed through the rim plane it is flat (within half a pixel),
	/// then concave, a hemisphere at most either way. The centre thickness follows, a whole pixel of at least 1, and the
	/// part's position moves to the new centre, rounded to a pixel. <paramref name="rim"/> and <paramref name="other"/> are
	/// where the rim and the other vertex are (a drag captures them as it starts, so the position's rounding never creeps
	/// into them).
	/// </summary>
	public void SetVertex(int surface, double x, double rim, double other)
	{
		double half = Math.Max(2, Diameter) / 2.0;
		int side = surface == 1 ? -1 : 1;
		int thickness = Math.Max(1, (int)Math.Round(side * (x - other)));
		x = other + side * thickness;
		double limit = SagLimit(half, ConicOf(surface));
		double sag = Math.Clamp(side * (x - rim), -limit, limit);
		if (Math.Abs(sag) < 0.5)
		{
			sag = 0.0;
		}
		// the sagitta: surface 1 bulging left is R1 > 0, surface 2 bulging right is R2 < 0
		double radius = RadiusOfSag(surface, half, -side * sag);
		bool thicker = thickness > Thickness;
		if (thicker)
		{
			Thickness = thickness;
		}
		if (surface == 1)
		{
			R1 = radius;
		}
		else
		{
			R2 = radius;
		}
		if (!thicker)
		{
			Thickness = thickness;
		}
		(double cx, double cy) = ToCanvas((x + other) / 2.0, 0.0);
		X = (int)Math.Round(cx);
		Y = (int)Math.Round(cy);
	}

	/// <summary>Moves a vertex as <see cref="SetVertex(int, double, double, double)"/> does, the rim and the other vertex where they are now (a keyboard step).</summary>
	public void SetVertex(int surface, double x) => SetVertex(surface, x, RimX(surface), VertexX(surface == 1 ? 2 : 1));

	/// <summary>A radius of at least <see cref="MinRadius"/> in magnitude (<paramref name="half"/> for a circle), its sign kept; a non-finite or zero one is flat.</summary>
	private static double GuardRadius(double radius, double half, double conic)
	{
		double least = MinRadius(half, conic);
		return !double.IsFinite(radius) || radius == 0.0 ? 0.0 : Math.Abs(radius) < least ? Math.CopySign(least, radius) : radius;
	}

	/// <inheritdoc/>
	public override void Normalize()
	{
		base.Normalize();
		RefractiveIndex = NormalizeIndex(RefractiveIndex);
		Absorption = Math.Clamp(Absorption, 0, MaxAbsorption);
		AbsorptionRamp = Math.Clamp(AbsorptionRamp, 1, MaxAbsorptionRamp);
		ReferenceLevel = Math.Clamp(ReferenceLevel, DispersionSettings.MinLevel, DispersionSettings.MaxLevel);
		LineWidth = DispersionSettings.NormalizeLineWidth(LineWidth);
		// held by the other settings only where it acts (see ShapePart.Normalize)
		DispersionCoefficient = Dispersive
			? DispersionSettings.NormalizeCoefficient(DispersionCoefficient, RefractiveIndex, ReferenceLevel, LineWidth)
			: DispersionSettings.NormalizeCoefficient(DispersionCoefficient);
		Diameter = Math.Max(2, Diameter);
		Thickness = Math.Max(1, Thickness);
		Conic1 = ConicOf(1);
		Conic2 = ConicOf(2);
		(double r1, double r2) = FittedRadii();
		R1 = r1;
		R2 = r2;
	}

	/// <inheritdoc/>
	public override OpticalPart Clone() => ShallowClone<LensPart>();
}
