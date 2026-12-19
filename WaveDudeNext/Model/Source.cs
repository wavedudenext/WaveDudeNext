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

namespace WaveDudeNext.Model;

/// <summary>Continuous or pulsed emission.</summary>
public enum SourceMode
{
	/// <summary>Emits without interruption.</summary>
	Continuous,
	/// <summary>Emits bursts of <see cref="Source.PulseWidth"/> cycles separated by gaps of <see cref="Source.OffWidth"/> cycles.</summary>
	Pulsed,
}

/// <summary>What a source emits from: a point (or a composite array of points), or a line of emitters that launches a beam.</summary>
public enum SourceKind
{
	/// <summary>A single emitter, or a composite array when <see cref="Source.Array"/> is set.</summary>
	Point,
	/// <summary>A line of emitters across <see cref="Source.Direction"/> with a Gaussian profile, its waist at <see cref="Source.FocusDistance"/>.</summary>
	GaussianBeam,
	/// <summary>A line of emitters across <see cref="Source.Direction"/> of <see cref="Source.BeamWidth"/>, flat with softened ends.</summary>
	PlaneWave,
}

/// <summary>Envelope of each burst in pulsed mode.</summary>
public enum PulseShape
{
	/// <summary>Gaussian bell.</summary>
	Gaussian,
	/// <summary>Flat top with smoothed flanks.</summary>
	SmoothedSquare,
}

/// <summary>
/// One wave source placed on the canvas: a single emitter, or a composite array of emitters
/// when <see cref="Array"/> is set. Units are those of the editor: positions in canvas pixels,
/// frequency as a level up to 255 with decimals (2026-10-19, Jeroen's point 10: the whole-number levels were a
/// remnant of the 8-bit image channel; above 255 the grid cannot sample the wave), amplitude in percent, phase in
/// degrees with decimals, widths in cycles of the source frequency, detach time in simulation steps.
/// </summary>
public sealed class Source : ObservableObject, IGroupMember
{
	/// <summary>Smallest frequency level: just above 0, a wave of any length.</summary>
	public const double MinLevel = 0.01;
	/// <summary>Largest frequency level: the green channel's 255, above which the grid cannot sample the wave.</summary>
	public const double MaxLevel = 255.0;
	/// <summary>Default <see cref="Frequency"/>.</summary>
	public const double DefaultLevel = 100.0;
	/// <summary>Default <see cref="Amplitude"/> in percent.</summary>
	public const double DefaultAmplitude = 100.0;
	/// <summary>Default <see cref="PulseWidth"/> and <see cref="OffWidth"/> in cycles.</summary>
	public const int DefaultWidth = 10;
	/// <summary>Value of <see cref="DetachAfter"/> meaning the source stays on for the whole run.</summary>
	public const int NeverDetach = -1;
	/// <summary>Default <see cref="BeamWaist"/> in pixels.</summary>
	public const double DefaultWaist = 20.0;
	/// <summary>Default <see cref="BeamWidth"/> in pixels.</summary>
	public const double DefaultBeamWidth = 200.0;
	/// <summary>Default <see cref="EdgeWidth"/> in pixels.</summary>
	public const double DefaultEdgeWidth = 20.0;
	/// <summary>Half-length of a Gaussian beam's line in widths of the beam at the line: at 3 the amplitude has fallen to e⁻⁹, 1.2e-4.</summary>
	public const double GaussianReach = 3.0;

	private string _name = "";
	private bool _enabled = true;
	private string _group = "";
	private int _x;
	private int _y;
	private double _frequency = DefaultLevel;
	private double _amplitude = DefaultAmplitude;
	private double _phase;
	private SourceMode _mode = SourceMode.Continuous;
	private PulseShape _pulseShape = PulseShape.Gaussian;
	private int _pulseWidth = DefaultWidth;
	private int _offWidth = DefaultWidth;
	private int _detachAfter = NeverDetach;
	private SourceArray? _array;
	private SourceKind _kind = SourceKind.Point;
	private double _direction;
	private double _beamWaist = DefaultWaist;
	private double _focusDistance;
	private double _beamWidth = DefaultBeamWidth;
	private double _edgeWidth = DefaultEdgeWidth;
	private double _mediumIndex = 1.0;

	/// <summary>Name shown in the project tree and on the canvas; must be non-blank.</summary>
	[XmlAttribute]
	[Category("General")]
	[Description("Name shown in the project tree and on the canvas.")]
	public string Name
	{
		get => _name;
		set => SetProperty(ref _name, value);
	}

	/// <summary>Whether the source takes part in simulation runs.</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("General")]
	[Description("Include the source in simulation runs.")]
	public bool Enabled
	{
		get => _enabled;
		set => SetProperty(ref _enabled, value);
	}

	/// <summary>The name of the <see cref="ItemGroup"/> the source belongs to, "" for none (2026-12-08); omitted from the file when empty.</summary>
	[XmlAttribute]
	[DefaultValue("")]
	[Category("General")]
	[Description("The group the source belongs to, which moves and turns it with the group's other members.")]
	public string Group
	{
		get => _group;
		set => SetProperty(ref _group, value ?? "");
	}

	/// <summary>X of the emitter, or of the array centre, in canvas pixels.</summary>
	[XmlAttribute]
	[Category("Position")]
	[Description("X of the emitter, or of the array centre, in canvas pixels.")]
	public int X
	{
		get => _x;
		set => SetProperty(ref _x, value);
	}

	/// <summary>Y of the emitter, or of the array centre, in canvas pixels.</summary>
	[XmlAttribute]
	[Category("Position")]
	[Description("Y of the emitter, or of the array centre, in canvas pixels.")]
	public int Y
	{
		get => _y;
		set => SetProperty(ref _y, value);
	}

	/// <summary>Frequency as a level up to 255, decimals allowed, the same scale as the green channel of image sources (ω = level / 255 × 0.5 × <see cref="Simulation.SourceFrequencyScale"/>).</summary>
	[XmlAttribute]
	[DefaultValue(DefaultLevel)]
	[Range(MinLevel, MaxLevel)]
	[Category("Wave")]
	[Description("Frequency as a level up to 255, decimals allowed, the same scale as the green channel of image sources. Above 255 the grid cannot sample the wave.")]
	public double Frequency
	{
		get => _frequency;
		set => SetProperty(ref _frequency, value);
	}

	/// <summary>Amplitude in percent, 0 to 100, decimals allowed: the engines scale the source by a real factor, and whole percents were only a spin-box setting in Wave Dude 2D.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultAmplitude)]
	[Range(0.0, 100.0)]
	[Category("Wave")]
	[Description("Amplitude in percent, 0 to 100, decimals allowed.")]
	public double Amplitude
	{
		get => _amplitude;
		set => SetProperty(ref _amplitude, value);
	}

	/// <summary>Phase offset in degrees, -180 to 180, decimals allowed.</summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(-180.0, 180.0)]
	[Category("Wave")]
	[Description("Phase offset in degrees, -180 to 180.")]
	public double Phase
	{
		get => _phase;
		set => SetProperty(ref _phase, value);
	}

	/// <summary>Emit continuously or in bursts.</summary>
	[XmlAttribute]
	[DefaultValue(SourceMode.Continuous)]
	[Category("Pulsing")]
	[Description("Emit continuously or in bursts.")]
	public SourceMode Mode
	{
		get => _mode;
		set => SetProperty(ref _mode, value);
	}

	/// <summary>Envelope of each burst; pulsed mode only.</summary>
	[XmlAttribute]
	[DefaultValue(PulseShape.Gaussian)]
	[Category("Pulsing")]
	[DisplayName("Pulse shape")]
	[Description("Envelope of each burst; pulsed mode only.")]
	public PulseShape PulseShape
	{
		get => _pulseShape;
		set => SetProperty(ref _pulseShape, value);
	}

	/// <summary>Length of each burst in cycles of the source frequency; pulsed mode only.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultWidth)]
	[Range(1, int.MaxValue)]
	[Category("Pulsing")]
	[DisplayName("Pulse width")]
	[Description("Length of each burst in cycles of the source frequency; pulsed mode only.")]
	public int PulseWidth
	{
		get => _pulseWidth;
		set => SetProperty(ref _pulseWidth, value);
	}

	/// <summary>Length of the gap between bursts in cycles; pulsed mode only.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultWidth)]
	[Range(1, int.MaxValue)]
	[Category("Pulsing")]
	[DisplayName("Off width")]
	[Description("Length of the gap between bursts in cycles; pulsed mode only.")]
	public int OffWidth
	{
		get => _offWidth;
		set => SetProperty(ref _offWidth, value);
	}

	/// <summary>Simulation step at which the source fades out; <see cref="NeverDetach"/> keeps it on for the whole run.</summary>
	[XmlAttribute]
	[DefaultValue(NeverDetach)]
	[Range(NeverDetach, int.MaxValue)]
	[Category("General")]
	[DisplayName("Detach after step")]
	[Description("Simulation step at which the source fades out; -1 keeps it on for the whole run.")]
	public int DetachAfter
	{
		get => _detachAfter;
		set => SetProperty(ref _detachAfter, value);
	}

	/// <summary>
	/// A point (or a composite array), a Gaussian beam or a plane wave. A beam is a line of emitters through (<see cref="X"/>,
	/// <see cref="Y"/>) across <see cref="Direction"/>, each weighted by the beam's profile and delayed by its curvature;
	/// a line emits forwards and backwards alike. Choosing a beam removes the array.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(SourceKind.Point)]
	[Category("Beam")]
	[DisplayName("Kind")]
	[Description("A point source, a Gaussian beam or a plane wave. A beam is a line of emitters across its direction, which emits forwards and backwards alike.")]
	public SourceKind Kind
	{
		get => _kind;
		set
		{
			if (SetProperty(ref _kind, value))
			{
				if (value != SourceKind.Point)
				{
					Array = null;
				}
				OnPropertyChanged(nameof(IsBeam));
				OnPropertyChanged(nameof(IsGaussianBeam));
				OnPropertyChanged(nameof(IsPlaneWave));
				OnPropertyChanged(nameof(HasLever));
				OnPropertyChanged(nameof(LeverAngle));
			}
		}
	}

	/// <summary>Direction a beam travels in degrees, counter-clockwise on the screen, 0 to the right; the line of emitters stands across it.</summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(-180.0, 180.0, MinimumIsExclusive = true)]
	[Category("Beam")]
	[DisplayName("Direction")]
	[Description("Direction the beam travels in degrees, counter-clockwise on the screen, 0 to the right.")]
	public double Direction
	{
		get => _direction;
		set
		{
			if (SetProperty(ref _direction, value))
			{
				OnPropertyChanged(nameof(LeverAngle));
			}
		}
	}

	/// <summary>Waist radius w₀ of a Gaussian beam in pixels: the amplitude has fallen to 1/e, the intensity to 1/e², at w₀ from the axis.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultWaist)]
	[Range(1.0, 10000.0)]
	[Category("Beam")]
	[DisplayName("Waist radius")]
	[Description("Radius of the beam at its waist in pixels, where the amplitude has fallen to 1/e and the intensity to 1/e².")]
	public double BeamWaist
	{
		get => _beamWaist;
		set => SetProperty(ref _beamWaist, value);
	}

	/// <summary>
	/// Distance of a Gaussian beam's waist ahead of the source in pixels, along <see cref="Direction"/>: 0 launches the beam at
	/// its waist, a positive distance a converging beam, a negative one a diverging beam whose waist lies behind the source.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(-100000.0, 100000.0)]
	[Category("Beam")]
	[DisplayName("Focus distance")]
	[Description("Distance of the waist ahead of the source in pixels: 0 starts the beam at its waist, a positive distance focuses it, a negative one makes it diverge from a waist behind the source.")]
	public double FocusDistance
	{
		get => _focusDistance;
		set => SetProperty(ref _focusDistance, value);
	}

	/// <summary>Full width of a plane wave's line in pixels, its softened ends included.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultBeamWidth)]
	[Range(1.0, 100000.0)]
	[Category("Beam")]
	[DisplayName("Width")]
	[Description("Full width of the plane wave in pixels, the softened ends included.")]
	public double BeamWidth
	{
		get => _beamWidth;
		set => SetProperty(ref _beamWidth, value);
	}

	/// <summary>Length of the raised-cosine taper at each end of a plane wave's line in pixels, at most half the width; 0 for hard ends, which diffract strongly.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultEdgeWidth)]
	[Category("Beam")]
	[DisplayName("Soft edge")]
	[Description("Length over which the amplitude falls off at each end of the plane wave, in pixels. 0 gives hard ends, which diffract strongly.")]
	public double EdgeWidth
	{
		get => _edgeWidth;
		set => SetProperty(ref _edgeWidth, value);
	}

	/// <summary>
	/// Refractive index of the medium the beam starts in: sets the wavelength the beam's phases are reckoned with (the
	/// Rayleigh length and the curvature of a focused Gaussian beam, and the correction of emitters off the line's exact
	/// position when it stands at an angle to the grid).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(1.0)]
	[Range(1.0, 10.0)]
	[Category("Beam")]
	[DisplayName("Medium index")]
	[Description("Refractive index of the medium the beam starts in, which sets the wavelength its phases are reckoned with.")]
	public double MediumIndex
	{
		get => _mediumIndex;
		set => SetProperty(ref _mediumIndex, value);
	}

	/// <summary>True for a Gaussian beam or a plane wave.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsBeam => Kind != SourceKind.Point;

	/// <summary>True for a Gaussian beam.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsGaussianBeam => Kind == SourceKind.GaussianBeam;

	/// <summary>True for a plane wave.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsPlaneWave => Kind == SourceKind.PlaneWave;

	/// <summary>True when the source has a rotation handle: a composite array (its rows' angle) or a beam (its direction).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool HasLever => Array != null || IsBeam;

	/// <summary>
	/// The angle the rotation handle shows in degrees: a beam's direction, or a composite array's angle; the form's
	/// Rotation row in its Position section (2026-12-08, Jeroen's request), greyed where <see cref="HasLever"/> is false.
	/// Raised when either changes, or the kind or the array.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public double LeverAngle
	{
		get => IsBeam ? Direction : Array?.Angle ?? 0.0;
		set
		{
			double degrees = WrapDegrees(value);
			if (IsBeam)
			{
				Direction = degrees;
			}
			else if (Array is { } array)
			{
				array.Angle = degrees;
			}
		}
	}

	/// <summary>Grid of emitters around the position; null for a single emitter.</summary>
	[XmlElement]
	[Category("Array")]
	[Description("Grid of emitters around the position; empty for a single emitter.")]
	public SourceArray? Array
	{
		get => _array;
		set
		{
			SourceArray? old = _array;
			if (SetProperty(ref _array, value))
			{
				if (old != null)
				{
					old.PropertyChanged -= OnArrayPropertyChanged;
				}
				if (value != null)
				{
					value.PropertyChanged += OnArrayPropertyChanged;
				}
				OnPropertyChanged(nameof(IsComposite));
				OnPropertyChanged(nameof(HasLever));
				OnPropertyChanged(nameof(LeverAngle));
			}
		}
	}

	/// <summary>The array's angle is the rotation the form and the handle show (<see cref="LeverAngle"/>).</summary>
	private void OnArrayPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(SourceArray.Angle))
		{
			OnPropertyChanged(nameof(LeverAngle));
		}
	}

	/// <summary>
	/// The emitters generated from the settings by <see cref="GenerateElements"/>. Not stored:
	/// they are a pure function of the settings and the project seed.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public List<SourceElement> Elements { get; private set; } = new();

	/// <summary>
	/// True for a composite source. Setting it creates a default <see cref="Array"/> or removes
	/// the existing one; the file stores the array itself, not this flag.
	/// </summary>
	[XmlIgnore]
	[Category("Array")]
	[DisplayName("Composite source")]
	[Description("Emit from an array of emitters instead of a single point.")]
	public bool IsComposite
	{
		get => Array != null;
		set
		{
			if (value != IsComposite)
			{
				if (value)
				{
					Kind = SourceKind.Point;
				}
				Array = value ? new SourceArray() : null;
			}
		}
	}

	/// <summary>True when the array applies random per-emitter offsets.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsRandomized => Array?.IsRandomized == true;

	/// <summary>
	/// Random stream for this source: derived from the project seed and the source name, so
	/// the same name in the same project always jitters the same way regardless of list order.
	/// </summary>
	public Pcg32 CreateRandom(int projectSeed) => new((ulong)(uint)projectSeed, Pcg32.StableHash(Name));

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public IEnumerable<(int X, int Y)> Anchors => [(X, Y)];

	/// <inheritdoc/>
	public void MoveBy(int dx, int dy)
	{
		X += dx;
		Y += dy;
	}

	/// <summary>Clamps every value into its valid range.</summary>
	public void Normalize()
	{
		Name ??= "";
		Frequency = double.IsFinite(Frequency) ? Math.Clamp(Frequency, MinLevel, MaxLevel) : DefaultLevel;
		Amplitude = double.IsFinite(Amplitude) ? Math.Clamp(Amplitude, 0.0, 100.0) : DefaultAmplitude;
		Phase = double.IsFinite(Phase) ? Math.Clamp(Phase, -180.0, 180.0) : 0.0;
		PulseWidth = Math.Max(1, PulseWidth);
		OffWidth = Math.Max(1, OffWidth);
		if (DetachAfter < 0)
		{
			DetachAfter = NeverDetach;
		}
		if (!Enum.IsDefined(Kind))
		{
			Kind = SourceKind.Point;
		}
		if (IsBeam)
		{
			Array = null;
		}
		Direction = WrapDegrees(Direction);
		BeamWaist = double.IsFinite(BeamWaist) ? Math.Clamp(BeamWaist, 1.0, 10000.0) : DefaultWaist;
		FocusDistance = double.IsFinite(FocusDistance) ? Math.Clamp(FocusDistance, -100000.0, 100000.0) : 0.0;
		BeamWidth = double.IsFinite(BeamWidth) ? Math.Clamp(BeamWidth, 1.0, 100000.0) : DefaultBeamWidth;
		// the taper is at most half the width (both ends meet in the middle); a bound that depends on another value
		EdgeWidth = double.IsFinite(EdgeWidth) ? Math.Clamp(EdgeWidth, 0.0, BeamWidth / 2.0) : Math.Min(DefaultEdgeWidth, BeamWidth / 2.0);
		MediumIndex = double.IsFinite(MediumIndex) ? Math.Clamp(MediumIndex, 1.0, 10.0) : 1.0;
		Array?.Normalize();
	}

	/// <summary>An angle in degrees brought into (-180, 180]; 0 for a value that is not finite.</summary>
	public static double WrapDegrees(double degrees) =>
		!double.IsFinite(degrees) ? 0.0
		: degrees <= -180.0 || degrees > 180.0 ? degrees - 360.0 * Math.Ceiling((degrees - 180.0) / 360.0)
		: degrees;

	/// <summary>
	/// Rebuilds <see cref="Elements"/>: one emitter for a single source, or the array grid
	/// centred on (<see cref="X"/>, <see cref="Y"/>), rotated by the array's <see cref="SourceArray.Angle"/>
	/// (counter-clockwise on the screen, whose y axis points down), with the random offsets applied.
	/// Deterministic for a given project seed, name and settings. A beam is a line of emitters instead
	/// (<see cref="BeamElements"/>), whose phases need the wavelength the solver gives the source's frequency.
	/// </summary>
	/// <param name="projectSeed">The project's <see cref="Project.Seed"/>.</param>
	/// <param name="simulation">The solver settings a beam's wavelength is reckoned with; null for the defaults, which serves
	/// where only the emitters' places matter (the preview's dots).</param>
	public void GenerateElements(int projectSeed, Simulation? simulation = null)
	{
		Normalize();
		Pcg32 rng = CreateRandom(projectSeed);
		var elements = new List<SourceElement>();
		if (IsBeam)
		{
			elements = BeamElements(Wavenumber(simulation ?? DefaultSimulation));
		}
		else if (Array is not { } array)
		{
			elements.Add(new SourceElement { X = X, Y = Y, Level = Frequency, Phase = Phase, OffWidth = OffWidth });
		}
		else
		{
			double radians = array.Angle * Math.PI / 180.0;
			double cos = Math.Cos(radians);
			double sin = Math.Sin(radians);
			for (int row = 0; row < array.SizeY; row++)
			{
				for (int column = 0; column < array.SizeX; column++)
				{
					// grid centred on (X, Y); with an even size the centre falls between two emitters. Rotated about the
					// centre: with y pointing down, a counter-clockwise turn on the screen is x' = x cos + y sin, y' = y cos - x sin
					double dx = (column - (array.SizeX - 1) / 2.0) * array.SpacingX;
					double dy = (row - (array.SizeY - 1) / 2.0) * array.SpacingY;
					int x = X + (int)Math.Round(dx * cos + dy * sin);
					int y = Y + (int)Math.Round(dy * cos - dx * sin);
					elements.Add(new SourceElement
					{
						X = x + Jitter(rng, array.RandomPosition),
						Y = y + Jitter(rng, array.RandomPosition),
						Level = Math.Clamp(Frequency + Jitter(rng, array.RandomFrequency), MinLevel, MaxLevel),
						Phase = Math.Clamp(Phase + Jitter(rng, array.RandomPhase), -180.0, 180.0),
						OffWidth = Math.Max(1, OffWidth + Jitter(rng, array.RandomOffWidth)),
					});
				}
			}
		}
		Elements = elements;
	}

	/// <summary>The solver settings a beam's elements are reckoned with when none are given.</summary>
	private static readonly Simulation DefaultSimulation = new();

	/// <summary>
	/// The source's wavenumber in its medium in radians per pixel: ω · <see cref="MediumIndex"/> / v, with ω = level / 255 × 0.5
	/// × <see cref="Simulation.SourceFrequencyScale"/> radians per step and v the stencil's speed in vacuum in pixels per step
	/// (<see cref="Engine.GainMaterial.GridSpeed"/>: 1 for the 4th-order Laplacian, 0.562 for the 9-point one).
	/// </summary>
	public double Wavenumber(Simulation simulation) =>
		Frequency / 255.0 * 0.5 * simulation.SourceFrequencyScale * MediumIndex / Engine.GainMaterial.GridSpeed(simulation.FourthOrderLaplacian);

	/// <summary>
	/// A beam's line of emitters, one cell per pixel along the line's longer axis on the grid (a line at an angle steps
	/// diagonally, never two emitters on a cell), through (<see cref="X"/>, <see cref="Y"/>) across <see cref="Direction"/>.
	/// Each emitter's weight is the profile at its distance r from the axis; its phase is the source's, less k·a for its
	/// offset a along the direction (a cell rounded ahead of the line emits later, so the wavefront leaves the line flat),
	/// less k·r²/(2R) for a Gaussian beam's curvature at the line. A Gaussian beam: weight √(w₀/w)·exp(−r²/w²) (a line's
	/// beam in 2D, so the peak at the waist is the amplitude whatever the focus), w = w₀√(1 + (z/z_R)²), R = z(1 + (z_R/z)²),
	/// z = −<see cref="FocusDistance"/>, z_R = k·w₀²/2, the line reaching <see cref="GaussianReach"/>·w either side. A plane
	/// wave: weight 1, falling as a raised cosine over <see cref="EdgeWidth"/> to each end of <see cref="BeamWidth"/>.
	/// </summary>
	/// <param name="k">The wavenumber in the medium, radians per pixel (<see cref="Wavenumber"/>).</param>
	public List<SourceElement> BeamElements(double k)
	{
		var elements = new List<SourceElement>();
		double radians = Direction * Math.PI / 180.0;
		// the direction on the canvas, whose y axis points down, and the line across it
		double dx = Math.Cos(radians), dy = -Math.Sin(radians);
		double tx = -dy, ty = dx;
		double w0 = BeamWaist;
		double z = -FocusDistance;
		double zR = k * w0 * w0 / 2.0;
		double w = zR > 0.0 ? w0 * Math.Sqrt(1.0 + z * z / (zR * zR)) : w0;
		double curvature = z == 0.0 || zR <= 0.0 ? 0.0 : 1.0 / (z * (1.0 + zR * zR / (z * z)));
		double gain = Math.Sqrt(w0 / w);
		double half = Math.Min(IsPlaneWave ? BeamWidth / 2.0 : GaussianReach * w, 100000.0);
		bool alongX = Math.Abs(tx) >= Math.Abs(ty);
		double major = alongX ? tx : ty;
		double minor = alongX ? ty : tx;
		int reach = (int)Math.Floor(half * Math.Abs(major));
		for (int m = -reach; m <= reach; m++)
		{
			int n = (int)Math.Round(m / major * minor, MidpointRounding.AwayFromZero);
			(int ox, int oy) = alongX ? (m, n) : (n, m);
			double r = ox * tx + oy * ty;
			double a = ox * dx + oy * dy;
			double weight;
			double phase = -k * a;
			if (IsPlaneWave)
			{
				double fromEnd = BeamWidth / 2.0 - Math.Abs(r);
				if (fromEnd < 0.0)
				{
					continue;
				}
				weight = fromEnd >= EdgeWidth ? 1.0 : 0.5 * (1.0 - Math.Cos(Math.PI * fromEnd / EdgeWidth));
			}
			else
			{
				weight = gain * Math.Exp(-r * r / (w * w));
				phase -= k * r * r * curvature / 2.0;
			}
			if (weight <= 0.0)
			{
				continue;
			}
			elements.Add(new SourceElement
			{
				X = X + ox,
				Y = Y + oy,
				Level = Frequency,
				Phase = WrapDegrees(Phase + phase * 180.0 / Math.PI),
				OffWidth = OffWidth,
				Weight = weight,
			});
		}
		return elements;
	}

	/// <summary>Uniform random integer in [-amount, +amount]; 0 when amount is not positive.</summary>
	public static int Jitter(Pcg32 rng, int amount) => amount <= 0 ? 0 : rng.Next(-amount, amount);

	/// <summary>A deep copy with the same settings, its own emitter array and no change subscribers.</summary>
	public Source Clone()
	{
		Source copy = ShallowClone<Source>();
		copy.Array = Array?.Clone();
		copy.Elements = new List<SourceElement>(Elements);
		return copy;
	}

	/// <summary>The name, for display in the project tree and property grids.</summary>
	public override string ToString() => Name;
}

/// <summary>Grid layout of a composite source and its per-emitter randomisation. Amounts of 0 mean off.</summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class SourceArray : ObservableObject
{
	/// <summary>Default <see cref="SpacingX"/> and <see cref="SpacingY"/> in pixels.</summary>
	public const int DefaultSpacing = 10;

	private int _sizeX = 1;
	private int _sizeY = 1;
	private int _spacingX = DefaultSpacing;
	private int _spacingY = DefaultSpacing;
	private double _angle;
	private int _randomFrequency;
	private int _randomPhase;
	private int _randomOffWidth;
	private int _randomPosition;

	/// <summary>Number of emitters across; odd counts keep the centre emitter on the source position.</summary>
	[XmlAttribute]
	[DefaultValue(1)]
	[Range(1, int.MaxValue)]
	[Category("Grid")]
	[DisplayName("Columns")]
	[Description("Number of emitters across. Odd counts keep the centre emitter on the source position.")]
	public int SizeX
	{
		get => _sizeX;
		set => SetProperty(ref _sizeX, value);
	}

	/// <summary>Number of emitters down.</summary>
	[XmlAttribute]
	[DefaultValue(1)]
	[Range(1, int.MaxValue)]
	[Category("Grid")]
	[DisplayName("Rows")]
	[Description("Number of emitters down.")]
	public int SizeY
	{
		get => _sizeY;
		set => SetProperty(ref _sizeY, value);
	}

	/// <summary>Distance between neighbouring columns in canvas pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSpacing)]
	[Category("Grid")]
	[DisplayName("Horizontal spacing")]
	[Description("Distance between neighbouring columns in canvas pixels.")]
	public int SpacingX
	{
		get => _spacingX;
		set => SetProperty(ref _spacingX, value);
	}

	/// <summary>Distance between neighbouring rows in canvas pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSpacing)]
	[Category("Grid")]
	[DisplayName("Vertical spacing")]
	[Description("Distance between neighbouring rows in canvas pixels.")]
	public int SpacingY
	{
		get => _spacingY;
		set => SetProperty(ref _spacingY, value);
	}

	/// <summary>Rotation of the grid about the source position in degrees, counter-clockwise as seen on the screen; 0 keeps the rows horizontal (2026-10-14, the user's request).</summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(-180.0, 180.0, MinimumIsExclusive = true)]
	[Category("Grid")]
	[DisplayName("Rotation")]
	[Description("Rotation of the grid about the source position in degrees, counter-clockwise on the screen. 0 keeps the rows horizontal.")]
	public double Angle
	{
		get => _angle;
		set => SetProperty(ref _angle, value);
	}

	/// <summary>Half-range of the per-emitter frequency offset in levels; 0 turns it off.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, int.MaxValue)]
	[Category("Randomisation")]
	[DisplayName("Frequency")]
	[Description("Each emitter's level is offset by up to ± this amount. 0 turns it off.")]
	public int RandomFrequency
	{
		get => _randomFrequency;
		set => SetProperty(ref _randomFrequency, value);
	}

	/// <summary>Half-range of the per-emitter phase offset in degrees; 0 turns it off.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, int.MaxValue)]
	[Category("Randomisation")]
	[DisplayName("Phase")]
	[Description("Each emitter's phase is offset by up to ± this many degrees. 0 turns it off.")]
	public int RandomPhase
	{
		get => _randomPhase;
		set => SetProperty(ref _randomPhase, value);
	}

	/// <summary>Half-range of the gap offset in cycles, re-drawn by the engine every period; 0 turns it off.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, int.MaxValue)]
	[Category("Randomisation")]
	[DisplayName("Off width")]
	[Description("Each gap between bursts is offset by up to ± this many cycles, re-drawn every period. 0 turns it off.")]
	public int RandomOffWidth
	{
		get => _randomOffWidth;
		set => SetProperty(ref _randomOffWidth, value);
	}

	/// <summary>Half-range of the per-emitter position jitter in canvas pixels, independent for X and Y; 0 turns it off.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, int.MaxValue)]
	[Category("Randomisation")]
	[DisplayName("Position")]
	[Description("Each emitter is moved by up to ± this many pixels in X and in Y. 0 turns it off.")]
	public int RandomPosition
	{
		get => _randomPosition;
		set => SetProperty(ref _randomPosition, value);
	}

	/// <summary>True when any random amount is positive.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsRandomized => RandomFrequency > 0 || RandomPhase > 0 || RandomOffWidth > 0 || RandomPosition > 0;

	/// <summary>Clamps every value into its valid range; the angle is brought into (-180, 180].</summary>
	public void Normalize()
	{
		SizeX = Math.Max(1, SizeX);
		SizeY = Math.Max(1, SizeY);
		if (!double.IsFinite(Angle))
		{
			Angle = 0.0;
		}
		else if (Angle <= -180.0 || Angle > 180.0)
		{
			Angle = Angle - 360.0 * Math.Ceiling((Angle - 180.0) / 360.0);
		}
		RandomFrequency = Math.Max(0, RandomFrequency);
		RandomPhase = Math.Max(0, RandomPhase);
		RandomOffWidth = Math.Max(0, RandomOffWidth);
		RandomPosition = Math.Max(0, RandomPosition);
	}

	/// <summary>A copy with the same settings and no change subscribers.</summary>
	public SourceArray Clone() => ShallowClone<SourceArray>();

	/// <summary>The grid size, for display in a property grid.</summary>
	public override string ToString() => $"{SizeX} × {SizeY}";
}

/// <summary>
/// One emitter of a source after generation. Holds only what can differ between the emitters
/// of one source; amplitude, mode, shape, pulse width and detach time come from the source.
/// </summary>
public sealed class SourceElement
{
	/// <summary>X in canvas pixels.</summary>
	public int X { get; init; }

	/// <summary>Y in canvas pixels.</summary>
	public int Y { get; init; }

	/// <summary>Frequency level, up to 255, decimals allowed.</summary>
	public double Level { get; init; } = Source.DefaultLevel;

	/// <summary>Phase offset in degrees, decimals allowed.</summary>
	public double Phase { get; init; }

	/// <summary>Gap between bursts in cycles (pulsed mode).</summary>
	public int OffWidth { get; init; } = Source.DefaultWidth;

	/// <summary>Factor on the source's amplitude: a beam's profile at this emitter, 1 for a point or an array.</summary>
	public double Weight { get; init; } = 1.0;
}
