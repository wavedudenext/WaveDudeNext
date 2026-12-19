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

/// <summary>Output a probe samples and is drawn on.</summary>
public enum ProbeLayer
{
	/// <summary>The wave field.</summary>
	Field,
	/// <summary>The accumulated intensity.</summary>
	Intensity,
}

/// <summary>Quantity a probe records.</summary>
public enum ProbeMeasurement
{
	/// <summary>Field value at the probe; field layer only.</summary>
	Amplitude,
	/// <summary>Averaged intensity at the probe; intensity layer only (the layer already says intensity, so the member is just "Value"; renamed from Intensity on the author's point 8, 2026-10-14, before the format shipped).</summary>
	Value,
	/// <summary>Intensity summed over the run so far; intensity layer only. Shown as "Integrated value".</summary>
	[Description("Integrated value")]
	IntegratedValue,
}

/// <summary>Point probe (position A) or line probe (A to B).</summary>
public enum ProbeKind
{
	/// <summary>Samples one pixel and plots it over time.</summary>
	Point,
	/// <summary>Samples along a line and plots the current profile.</summary>
	Line,
}

/// <summary>Nominal size of the graph box drawn over the output.</summary>
public enum ProbeBoxSize
{
	/// <summary>Smallest box.</summary>
	Tiny,
	/// <summary>Small box.</summary>
	Small,
	/// <summary>Default box.</summary>
	Medium,
	/// <summary>Large box.</summary>
	Large,
	/// <summary>Largest box.</summary>
	ExtraLarge,
	/// <summary>A box of <see cref="Probe.BoxWidth"/> × <see cref="Probe.BoxHeight"/> canvas pixels (set by dragging the box's corner).</summary>
	Custom,
}

/// <summary>How the step axis of a point probe's time series is chosen.</summary>
public enum ProbeScaleMode
{
	/// <summary>A sliding window of <see cref="Probe.Window"/> steps.</summary>
	Running,
	/// <summary>The whole run.</summary>
	Full,
}

/// <summary>How the value axis of a probe graph maps values to heights.</summary>
public enum ProbeValueScale
{
	/// <summary>Equal steps in value are equal steps in height.</summary>
	Linear,
	/// <summary>Equal factors in value are equal steps in height, over <see cref="Probe.Decades"/> decades; intensity probes only.</summary>
	Logarithmic,
}

/// <summary>What the graph of a probe that records a series over time shows (2026-11-19, Jeroen's request).</summary>
public enum ProbeGraphKind
{
	/// <summary>The recorded values against the step.</summary>
	Waveform,
	/// <summary>The amplitude spectrum of the recorded values, over a fading window of <see cref="Probe.TimeConstant"/> steps, against the source frequency.</summary>
	Spectrum,
}

/// <summary>
/// What a probe is (2026-11-07, the user's request): a standard probe, or a probabilistic detector that turns the
/// intensity along its line into quantised detections, Poisson-distributed about the intensity times the
/// <see cref="Probe.Sensitivity"/> (the user's choice of statistic), drawn from the project's seed so a project gives
/// the same detections every time.
/// </summary>
public enum ProbeDetector
{
	/// <summary>A standard probe: the field or the intensity as it is.</summary>
	Standard,
	/// <summary>A counting detector: the detections of the whole line, step by step, as a photomultiplier's pulses, drawn over time.</summary>
	Counting,
	/// <summary>An imaging detector: the detections at every point of the line added up over the run, as a SPAD array or an image intensifier builds an image, drawn along the line.</summary>
	Imaging,
	/// <summary>
	/// A correlation detector (2026-12-01, Jeroen's request): two sites, the line's ends A and B, whose intensities are
	/// correlated over a delay τ, g⁽²⁾(τ) = ⟨I_A(t)·I_B(t+τ)⟩ / (⟨I_A⟩⟨I_B⟩), drawn as a histogram around τ = 0.
	/// </summary>
	Correlation,
}

/// <summary>What a correlation detector correlates (2026-12-01, Jeroen's request).</summary>
public enum CorrelationMode
{
	/// <summary>The two sites' intensities themselves: the classical g⁽²⁾, smooth from the first steps.</summary>
	Intensity,
	/// <summary>Detections drawn from the two sites' intensities with the <see cref="Probe.Sensitivity"/>, Poisson-distributed as a counting detector's, their coincidences histogrammed by delay as in a Hanbury Brown–Twiss experiment: noisy, building up over the run.</summary>
	Photon,
}

/// <summary>
/// The standard probes the "+ Probe" menu offers (2026-12-01, Jeroen's request): each sets the probe's layer, measurement,
/// kind and graph (<see cref="Probe.Apply"/>), which the form can change afterwards. Not stored: a probe is its settings.
/// </summary>
public enum ProbePreset
{
	/// <summary>The field's amplitude at a point, over time.</summary>
	FieldPoint,
	/// <summary>The field's amplitude at a point, as its spectrum (FFT).</summary>
	FieldPointSpectrum,
	/// <summary>The field's amplitude along a line.</summary>
	FieldLine,
	/// <summary>The intensity's value at a point, over time.</summary>
	IntensityPoint,
	/// <summary>The intensity's value along a line.</summary>
	IntensityLine,
	/// <summary>The intensity summed over the run at a point, over time.</summary>
	IntegratedPoint,
	/// <summary>The intensity summed over the run along a line.</summary>
	IntegratedLine,
}

/// <summary>
/// A measurement point or line on the canvas and the graph that shows its values. Positions are
/// canvas pixels with the origin at the top left. A probabilistic detector (<see cref="Detector"/>) is a line probe
/// of the integrated intensity whose recording is turned into detections (<see cref="Probes.ProbeCollector"/>).
/// </summary>
public sealed class Probe : ObservableObject, IGroupMember
{
	/// <summary>
	/// Default <see cref="Sensitivity"/>: expected detections per unit of intensity per step. A plane wave of full
	/// amplitude has an intensity of about 0.175 a pixel (measured in <c>library_check</c>), but a point source's wave
	/// a hundred pixels away a few hundredths of a percent of that, so 0.05 showed nothing in a project and the user
	/// needed 10 to 50 (2026-11-08): at 20 a new detector's line of 100 px in front of a point source counts about one
	/// detection a step.
	/// </summary>
	public const double DefaultSensitivity = 20.0;
	/// <summary>Largest accepted <see cref="Sensitivity"/>.</summary>
	public const double MaxSensitivity = 1_000_000.0;
	/// <summary>Default <see cref="BinSize"/> in pixels.</summary>
	public const int DefaultBinSize = 4;
	/// <summary>Largest accepted <see cref="BinSize"/> in pixels.</summary>
	public const int MaxBinSize = 20;
	/// <summary>Default <see cref="CorrelationRange"/> in steps.</summary>
	public const int DefaultCorrelationRange = 200;
	/// <summary>Largest accepted <see cref="CorrelationRange"/>: every step correlates 2 × this many delays.</summary>
	public const int MaxCorrelationRange = 5000;
	/// <summary>Default <see cref="CorrelationBin"/> in steps.</summary>
	public const int DefaultCorrelationBin = 4;
	/// <summary>Default <see cref="IntensityWindow"/> in steps: a period of a level-100 source at the default frequency scale.</summary>
	public const int DefaultIntensityWindow = 16;
	/// <summary>Largest accepted <see cref="IntensityWindow"/>.</summary>
	public const int MaxIntensityWindow = 10000;
	/// <summary>Default <see cref="Window"/> in steps.</summary>
	public const int DefaultWindow = 500;
	/// <summary>Smallest accepted <see cref="Window"/>.</summary>
	public const int MinWindow = 10;
	/// <summary>Largest accepted <see cref="Window"/>.</summary>
	public const int MaxWindow = 1_000_000;
	/// <summary>Default <see cref="BoxWidth"/> in canvas pixels (the Medium box).</summary>
	public const int DefaultBoxWidth = 400;
	/// <summary>Default <see cref="BoxHeight"/> in canvas pixels (the Medium box).</summary>
	public const int DefaultBoxHeight = 200;
	/// <summary>Smallest accepted <see cref="BoxWidth"/>.</summary>
	public const int MinBoxWidth = 60;
	/// <summary>Smallest accepted <see cref="BoxHeight"/>.</summary>
	public const int MinBoxHeight = 30;
	/// <summary>Largest accepted <see cref="BoxWidth"/> and <see cref="BoxHeight"/>.</summary>
	public const int MaxBoxSide = 4096;
	/// <summary>Default <see cref="Decades"/>.</summary>
	public const int DefaultDecades = 6;
	/// <summary>Smallest accepted <see cref="Decades"/>.</summary>
	public const int MinDecades = 1;
	/// <summary>Largest accepted <see cref="Decades"/>.</summary>
	public const int MaxDecades = 12;
	/// <summary>Default <see cref="TimeConstant"/> in steps.</summary>
	public const int DefaultTimeConstant = 500;
	/// <summary>Smallest accepted <see cref="TimeConstant"/>.</summary>
	public const int MinTimeConstant = 10;
	/// <summary>Largest accepted <see cref="TimeConstant"/>: the spectrum takes the last 11.5 time constants, which at this one is a transform of 2²¹ points a frame.</summary>
	public const int MaxTimeConstant = 100_000;
	/// <summary>Default <see cref="MaxFrequency"/>: the highest frequency a source can be given.</summary>
	public const double DefaultMaxFrequency = 255.0;
	/// <summary>Smallest accepted <see cref="MaxFrequency"/>.</summary>
	public const double MinMaxFrequency = 1.0;
	/// <summary>Largest accepted <see cref="MaxFrequency"/>; the graph stops at the grid's limit below it (half a cycle a step).</summary>
	public const double MaxMaxFrequency = 5000.0;
	/// <summary>Largest accepted <see cref="Smoothing"/>, in the graph's horizontal units.</summary>
	public const double MaxSmoothing = 1000.0;

	private string _name = "";
	private bool _active = true;
	private string _group = "";
	private ProbeLayer _layer = ProbeLayer.Field;
	private ProbeMeasurement _measurement = ProbeMeasurement.Amplitude;
	private ProbeKind _kind = ProbeKind.Point;
	private int _aX;
	private int _aY;
	private int _bX;
	private int _bY;
	private ProbeBoxSize _boxSize = ProbeBoxSize.Medium;
	private int _boxX;
	private int _boxY;
	private int _boxWidth = DefaultBoxWidth;
	private int _boxHeight = DefaultBoxHeight;
	private ProbeScaleMode _scaleMode = ProbeScaleMode.Running;
	private bool _autoScaleX = true;
	private bool _autoScaleY = true;
	private double _yMin = -1.0;
	private double _yMax = 1.0;
	private ProbeValueScale _yScale = ProbeValueScale.Linear;
	private int _decades = DefaultDecades;
	private int _window = DefaultWindow;
	private int _startAfter;
	private ProbeDetector _detector = ProbeDetector.Standard;
	private double _sensitivity = DefaultSensitivity;
	private int _binSize = DefaultBinSize;
	private int _correlationRange = DefaultCorrelationRange;
	private int _correlationBin = DefaultCorrelationBin;
	private int _intensityWindow = DefaultIntensityWindow;
	private CorrelationMode _correlationMode = CorrelationMode.Intensity;
	private ProbeGraphKind _graph = ProbeGraphKind.Waveform;
	private int _timeConstant = DefaultTimeConstant;
	private double _maxFrequency = DefaultMaxFrequency;
	private bool _showXAxisTitle = true;
	private bool _showYAxisTitle = true;
	private bool _averageSpectrum;
	private double _smoothing;

	/// <summary>Name shown in the project tree and in the graph title.</summary>
	[XmlAttribute]
	[Category("General")]
	[Description("Name shown in the project tree and in the graph title.")]
	public string Name
	{
		get => _name;
		set => SetProperty(ref _name, value);
	}

	/// <summary>Whether the probe is sampled and drawn.</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("General")]
	[Description("Sample and draw this probe.")]
	public bool Active
	{
		get => _active;
		set => SetProperty(ref _active, value);
	}

	/// <summary>The name of the <see cref="ItemGroup"/> the probe belongs to, "" for none (2026-12-08); omitted from the file when empty.</summary>
	[XmlAttribute]
	[DefaultValue("")]
	[Category("General")]
	[Description("The group the probe belongs to, which moves and turns it with the group's other members.")]
	public string Group
	{
		get => _group;
		set => SetProperty(ref _group, value ?? "");
	}

	/// <summary>Output the probe samples and is drawn on.</summary>
	[XmlAttribute]
	[DefaultValue(ProbeLayer.Field)]
	[Category("Measurement")]
	[Description("Output the probe samples and is drawn on.")]
	public ProbeLayer Layer
	{
		get => _layer;
		set
		{
			if (SetProperty(ref _layer, value))
			{
				// the measurement follows the layer at once, so the editor never shows an impossible pair
				Measurement = MeasurementsFor(value).Contains(Measurement) ? Measurement : MeasurementsFor(value)[0];
				if (value == ProbeLayer.Field && !ShowsSpectrum)
				{
					YScale = ProbeValueScale.Linear;
				}
				OnPropertyChanged(nameof(IsLogarithmic));
				OnPropertyChanged(nameof(AllowsLogarithmic));
			}
		}
	}

	/// <summary>Recorded quantity; must fit <see cref="Layer"/>: setting the layer coerces it, <see cref="Normalize"/> re-checks it.</summary>
	[XmlAttribute]
	[DefaultValue(ProbeMeasurement.Amplitude)]
	[Category("Measurement")]
	[Description("Recorded quantity. The field offers its amplitude only; the intensity layer its value, or the value integrated over the run.")]
	public ProbeMeasurement Measurement
	{
		get => _measurement;
		set => SetProperty(ref _measurement, value);
	}

	/// <summary>A single point, or a line from A to B.</summary>
	[XmlAttribute]
	[DefaultValue(ProbeKind.Point)]
	[Category("Measurement")]
	[Description("A single point, or a line from A to B.")]
	public ProbeKind Kind
	{
		get => _kind;
		set
		{
			if (SetProperty(ref _kind, value))
			{
				RaiseGraphKind();
			}
		}
	}

	/// <summary>
	/// A standard probe, or a probabilistic detector (2026-11-07, the user's request): counting, the detections of the
	/// whole line per step over time, or imaging, the detections at every point of the line added up over the run; or a
	/// correlation detector (2026-12-01), the intensities at the line's two ends correlated over a delay. A probabilistic
	/// detector is a line probe of the integrated intensity, a correlation detector a line on the intensity picture whose ends
	/// sample the field: choosing one sets the kind, the layer and the measurement.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(ProbeDetector.Standard)]
	[Category("Measurement")]
	[Description("A standard probe, or a probabilistic detector: counting, the detections of the whole line step by step over time, as a photomultiplier's pulses; or imaging, the detections at every point of the line added up over the run, as a SPAD array builds an image. A probabilistic detector is a line probe of the integrated intensity. Or a correlation detector, g(2): the intensities at the line's two ends correlated over a delay, drawn around a delay of 0.")]
	public ProbeDetector Detector
	{
		get => _detector;
		set
		{
			if (SetProperty(ref _detector, value))
			{
				if (value == ProbeDetector.Correlation)
				{
					// two sites, the line's ends, whose field the engine samples every step; shown on the intensity picture,
					// since what it correlates is intensity (2026-12-01, Jeroen's report)
					Kind = ProbeKind.Line;
					Layer = ProbeLayer.Intensity;
					Measurement = ProbeMeasurement.Value;
				}
				else if (value != ProbeDetector.Standard)
				{
					Kind = ProbeKind.Line;
					Layer = ProbeLayer.Intensity;
					Measurement = ProbeMeasurement.IntegratedValue;
				}
				OnPropertyChanged(nameof(IsDetector));
				OnPropertyChanged(nameof(IsProbabilistic));
				OnPropertyChanged(nameof(IsCorrelation));
				OnPropertyChanged(nameof(UsesSensitivity));
				RaiseGraphKind();
			}
		}
	}

	/// <summary>Expected detections per unit of intensity per step at a point of the line, 0 to <see cref="MaxSensitivity"/>: the detector's quantum efficiency and the scale from intensity to detections in one number.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSensitivity)]
	[Range(0.0, MaxSensitivity)]
	[Category("Measurement")]
	[DisplayName("Detector sensitivity")]
	[Description("Expected detections per unit of intensity per step at a point of the line: the detector's quantum efficiency and the scale from intensity to detections in one number. The detections are Poisson-distributed about intensity × sensitivity; 0 detects nothing.")]
	public double Sensitivity
	{
		get => _sensitivity;
		set => SetProperty(ref _sensitivity, value);
	}

	/// <summary>An imaging detector's bin in pixels along the line, 1 to <see cref="MaxBinSize"/> (2026-11-08, the user's request): the detections of a bin's pixels are added up and the histogram shows the bin's total at each of them.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultBinSize)]
	[Range(1, MaxBinSize)]
	[Category("Measurement")]
	[DisplayName("Bin size")]
	[Description("Pixels of the line per bin of an imaging detector's histogram, 1 to 20: the detections of a bin's pixels are added up, and the graph shows the bin's total across them. Wider bins fill faster and show less detail.")]
	public int BinSize
	{
		get => _binSize;
		set => SetProperty(ref _binSize, value);
	}

	/// <summary>
	/// A correlation detector's delays, from −this to +this steps (2026-12-01): g⁽²⁾(τ) is correlated over them, 1 to
	/// <see cref="MaxCorrelationRange"/>. Each step correlates twice this many pairs.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DefaultCorrelationRange)]
	[Range(1, MaxCorrelationRange)]
	[Category("Measurement")]
	[DisplayName("Delay range")]
	[Description("A correlation detector's delays τ, from minus this to plus this many steps: the graph's width. A longer range costs more time every step.")]
	public int CorrelationRange
	{
		get => _correlationRange;
		set => SetProperty(ref _correlationRange, value);
	}

	/// <summary>A correlation detector's bin in steps of delay, 1 to <see cref="CorrelationRange"/>: the delays a histogram bar averages, centred on multiples of it, so one bar sits at τ = 0.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultCorrelationBin)]
	[Category("Measurement")]
	[DisplayName("Delay bin")]
	[Description("Steps of delay per bar of a correlation detector's histogram, at most the delay range: each bar is the correlation averaged over its delays, one bar centred on τ = 0.")]
	public int CorrelationBin
	{
		get => _correlationBin;
		set => SetProperty(ref _correlationBin, value);
	}

	/// <summary>
	/// The steps over which a correlation detector averages the field's square at each site into its intensity, 1 to
	/// <see cref="MaxIntensityWindow"/>: a source's period (16 steps at level 100 and the default frequency scale) takes the
	/// wave's own oscillation out, a longer window smooths faster fluctuations away as a slow detector would.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DefaultIntensityWindow)]
	[Range(1, MaxIntensityWindow)]
	[Category("Measurement")]
	[DisplayName("Intensity window")]
	[Description("Steps over which a correlation detector averages the square of the field at each site into its intensity. One period of the source (16 steps at level 100) takes the wave's own oscillation out; a longer window smooths faster fluctuations away, as a slower detector would.")]
	public int IntensityWindow
	{
		get => _intensityWindow;
		set => SetProperty(ref _intensityWindow, value);
	}

	/// <summary>
	/// What a correlation detector correlates: the sites' intensities themselves, or detections drawn from them with the
	/// <see cref="Sensitivity"/> (photon mode), whose coincidences make the histogram as in a Hanbury Brown–Twiss experiment.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(CorrelationMode.Intensity)]
	[Category("Measurement")]
	[DisplayName("Correlate")]
	[Description("What a correlation detector correlates: the two sites' intensities, smooth from the first steps; or photons, detections drawn from the intensities with the sensitivity, whose coincidences build the histogram up over the run as in a Hanbury Brown–Twiss experiment.")]
	public CorrelationMode CorrelationMode
	{
		get => _correlationMode;
		set
		{
			if (SetProperty(ref _correlationMode, value))
			{
				OnPropertyChanged(nameof(UsesSensitivity));
			}
		}
	}

	/// <summary>Whether the <see cref="Sensitivity"/> counts: a probabilistic detector's, or a correlation detector's in photon mode.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool UsesSensitivity => IsProbabilistic || (IsCorrelation && CorrelationMode == CorrelationMode.Photon);

	/// <summary>Whether the probe is a detector (<see cref="Detector"/> not standard): probabilistic, or a correlation detector.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsDetector => Detector != ProbeDetector.Standard;

	/// <summary>Whether the probe is a probabilistic detector, counting or imaging, whose detections are drawn with its <see cref="Sensitivity"/>.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsProbabilistic => Detector is ProbeDetector.Counting or ProbeDetector.Imaging;

	/// <summary>Whether the probe is a correlation detector (<see cref="ProbeDetector.Correlation"/>).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsCorrelation => Detector == ProbeDetector.Correlation;

	/// <summary>Whether the graph shows a profile along the line (a line probe, an imaging detector) rather than a series over time (a point probe, a counting detector, whose line gives one count a step).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool ShowsProfile => Kind == ProbeKind.Line && Detector != ProbeDetector.Counting;

	/// <summary>
	/// What the graph of a series shows (2026-11-19, Jeroen's request): the recorded values against the step, or their
	/// amplitude spectrum against the source frequency. A graph setting, not a measurement: the recording and the CSV export
	/// stay the series, so switching redraws without a run. A probe that shows a profile (<see cref="ShowsProfile"/>) ignores it.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(ProbeGraphKind.Waveform)]
	[Category("Graph")]
	[DisplayName("Graph")]
	[Description("What the graph shows: the recorded values against the step, or their spectrum, the amplitude of each frequency against the source frequency. Point probes and counting detectors; the recording and the CSV export stay the values over time.")]
	public ProbeGraphKind Graph
	{
		get => _graph;
		set
		{
			if (SetProperty(ref _graph, value))
			{
				RaiseGraphKind();
			}
		}
	}

	/// <summary>
	/// The spectrum's time constant in steps, <see cref="MinTimeConstant"/> to <see cref="MaxTimeConstant"/>: the samples are
	/// weighted by e^(−age / time constant), so the spectrum follows changes within about this many steps, and a peak is about
	/// 1 / time constant cycles a step wide (<see cref="Probes.ProbeGraph.SpectrumOf"/>).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DefaultTimeConstant)]
	[Range(MinTimeConstant, MaxTimeConstant)]
	[Category("Graph")]
	[DisplayName("Time constant")]
	[Description("Steps over which the spectrum is integrated: each sample counts with a weight that falls by a factor e every time constant of age. Short follows changes quickly with broad peaks; long gives sharp peaks that react slowly.")]
	public int TimeConstant
	{
		get => _timeConstant;
		set => SetProperty(ref _timeConstant, value);
	}

	/// <summary>The upper end of the spectrum's frequency axis, in source frequency units (<see cref="Source.Frequency"/>), <see cref="MinMaxFrequency"/> to <see cref="MaxMaxFrequency"/>; the axis stops at the grid's limit, half a cycle a step, when that is lower.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultMaxFrequency)]
	[Range(MinMaxFrequency, MaxMaxFrequency)]
	[Category("Graph")]
	[DisplayName("Maximum frequency")]
	[Description("The upper end of the spectrum's frequency axis, in the units of a source's frequency, so a source at 50 shows its peak at 50. Raise it above 255 to see higher harmonics; the axis stops at the highest frequency the grid can carry.")]
	public double MaxFrequency
	{
		get => _maxFrequency;
		set => SetProperty(ref _maxFrequency, value);
	}

	/// <summary>
	/// Whether the spectrum is the average of the whole recording since <see cref="StartAfter"/> rather than of the fading window
	/// (2026-12-03, Jeroen's request, for the spectrum of fluorescence, a random signal whose single spectrum scatters by about half
	/// its value at every frequency however long the window): the series is cut into stretches of three time constants, half
	/// overlapping, each weighted by a Hann window, and their power spectra are averaged (Welch's method), so the scatter falls with
	/// the square root of the stretches' number while the resolution stays about that of the fading window
	/// (<see cref="Probes.ProbeGraph.SpectrumOf"/>).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(false)]
	[Category("Graph")]
	[DisplayName("Average the spectrum")]
	[Description("Average the spectrum over the whole recording since the start step instead of following the last time constants: the spectra of stretches of three time constants are averaged, so a random signal such as fluorescence gives a smooth curve that settles as the run goes on, while a steady line keeps its height.")]
	public bool AverageSpectrum
	{
		get => _averageSpectrum;
		set => SetProperty(ref _averageSpectrum, value);
	}

	/// <summary>
	/// The width of a Gaussian smoothing of the graph's curve (2026-12-03, Jeroen's request), its full width at half maximum in the
	/// graph's horizontal units: pixels along a line probe, frequency units of a spectrum, steps of delay of a correlation detector;
	/// 0 for none, up to <see cref="MaxSmoothing"/>, in steps of 0.1. A spectrum is smoothed in power. Only the curve drawn: the
	/// recording and the CSV export stay as they are. Not for a graph over time (<see cref="CanSmooth"/>).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(0.0, MaxSmoothing)]
	[Category("Graph")]
	[DisplayName("Smoothing")]
	[Description("Smooth the curve over this width, in the units of the horizontal axis: pixels along a line, frequency units of a spectrum. 0 for none. Wider gives a calmer curve with broader, lower peaks; the recording and the CSV export are not smoothed.")]
	public double Smoothing
	{
		get => _smoothing;
		set => SetProperty(ref _smoothing, value);
	}

	/// <summary>Whether the graph is a curve over a position, a delay or a frequency that <see cref="Smoothing"/> applies to: a profile or a spectrum.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool CanSmooth => ShowsProfile || ShowsSpectrum;

	/// <summary>Whether the graph names its horizontal axis below the tick labels (2026-11-19, Jeroen's request): the step, the position on the line, or the frequency.</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("Axes")]
	[DisplayName("X-axis title")]
	[Description("Name the horizontal axis below its numbers: the step, the position along the line, or the frequency. Untick to give the plot the room.")]
	public bool ShowXAxisTitle
	{
		get => _showXAxisTitle;
		set => SetProperty(ref _showXAxisTitle, value);
	}

	/// <summary>Whether the graph names its vertical axis, turned on its side left of the tick labels (2026-11-19, Jeroen's request): the amplitude, the intensity or the detections.</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("Axes")]
	[DisplayName("Y-axis title")]
	[Description("Name the vertical axis, on its side left of its numbers: the amplitude, the intensity or the detections. Untick to give the plot the room.")]
	public bool ShowYAxisTitle
	{
		get => _showYAxisTitle;
		set => SetProperty(ref _showYAxisTitle, value);
	}

	/// <summary>Whether the graph shows the spectrum: <see cref="Graph"/> says so and the probe records a series (not <see cref="ShowsProfile"/>).</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool ShowsSpectrum => Graph == ProbeGraphKind.Spectrum && !ShowsProfile;

	/// <summary>Whether the value axis may be logarithmic: on the intensity layer, or for a spectrum, whose amplitudes are never negative.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool AllowsLogarithmic => Layer == ProbeLayer.Intensity || ShowsSpectrum;

	/// <summary>Raises the properties that follow the kind, the detector and the graph.</summary>
	private void RaiseGraphKind()
	{
		OnPropertyChanged(nameof(ShowsProfile));
		OnPropertyChanged(nameof(ShowsSpectrum));
		OnPropertyChanged(nameof(CanSmooth));
		OnPropertyChanged(nameof(AllowsLogarithmic));
		OnPropertyChanged(nameof(IsLogarithmic));
	}

	/// <summary>
	/// X of the probe pixel, or of the start of the line, in canvas pixels. While the graph box is attached
	/// (<see cref="IsBoxAttached"/>: its anchor on this point) the box moves along; a box dragged away stays
	/// put (the user's rule, 2026-10-14: one attachment, not one per axis).
	/// </summary>
	[XmlAttribute]
	[Category("Position")]
	[DisplayName("A x")]
	[Description("X of the probe pixel, or of the start of the line, in canvas pixels.")]
	public int AX
	{
		get => _aX;
		set
		{
			bool attached = IsBoxAttached;
			if (SetProperty(ref _aX, value) && attached)
			{
				BoxX = value;
			}
		}
	}

	/// <summary>Y of the probe pixel, or of the start of the line, in canvas pixels. An attached graph box follows it like <see cref="AX"/>.</summary>
	[XmlAttribute]
	[Category("Position")]
	[DisplayName("A y")]
	[Description("Y of the probe pixel, or of the start of the line, in canvas pixels.")]
	public int AY
	{
		get => _aY;
		set
		{
			bool attached = IsBoxAttached;
			if (SetProperty(ref _aY, value) && attached)
			{
				BoxY = value;
			}
		}
	}

	/// <summary>
	/// Whether the graph box is attached to the probe: its anchor (<see cref="BoxX"/>, <see cref="BoxY"/>) sits on
	/// point A, so the box moves with the probe. The preview snaps a box dragged close to the probe onto it and
	/// detaches it when it is dragged away (2026-10-14).
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsBoxAttached => _boxX == _aX && _boxY == _aY;

	/// <summary>X of the end of the line in canvas pixels; line probes only, omitted from the file otherwise.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Category("Position")]
	[DisplayName("B x")]
	[Description("X of the end of the line in canvas pixels; line probes only.")]
	public int BX
	{
		get => _bX;
		set => SetProperty(ref _bX, value);
	}

	/// <summary>Y of the end of the line in canvas pixels; line probes only, omitted from the file otherwise.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Category("Position")]
	[DisplayName("B y")]
	[Description("Y of the end of the line in canvas pixels; line probes only.")]
	public int BY
	{
		get => _bY;
		set => SetProperty(ref _bY, value);
	}

	/// <summary>Nominal size of the graph box drawn over the output.</summary>
	[XmlAttribute]
	[DefaultValue(ProbeBoxSize.Medium)]
	[Category("Graph")]
	[DisplayName("Box size")]
	[Description("Nominal size of the graph box drawn over the output; a box larger than the canvas is shrunk to fit it, aspect kept.")]
	public ProbeBoxSize BoxSize
	{
		get => _boxSize;
		set => SetProperty(ref _boxSize, value);
	}

	/// <summary>Left edge of the graph box in canvas pixels; with the box on point A (<see cref="IsBoxAttached"/>) it moves with the probe.</summary>
	[XmlAttribute]
	[Category("Graph")]
	[DisplayName("Box x")]
	[Description("Left edge of the graph box in canvas pixels. A box placed on the probe's point A moves with the probe; dragging it close snaps it on.")]
	public int BoxX
	{
		get => _boxX;
		set => SetProperty(ref _boxX, value);
	}

	/// <summary>Top edge of the graph box in canvas pixels; with the box on point A (<see cref="IsBoxAttached"/>) it moves with the probe.</summary>
	[XmlAttribute]
	[Category("Graph")]
	[DisplayName("Box y")]
	[Description("Top edge of the graph box in canvas pixels. A box placed on the probe's point A moves with the probe; dragging it close snaps it on.")]
	public int BoxY
	{
		get => _boxY;
		set => SetProperty(ref _boxY, value);
	}

	/// <summary>Width of the graph box in canvas pixels; used when <see cref="BoxSize"/> is <see cref="ProbeBoxSize.Custom"/>, omitted from the file otherwise.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultBoxWidth)]
	[Range(MinBoxWidth, MaxBoxSide)]
	[Category("Graph")]
	[DisplayName("Box width")]
	[Description("Width of the graph box in canvas pixels; custom box size only. A box larger than the canvas is shrunk to fit it, aspect kept.")]
	public int BoxWidth
	{
		get => _boxWidth;
		set => SetProperty(ref _boxWidth, value);
	}

	/// <summary>Height of the graph box in canvas pixels; used when <see cref="BoxSize"/> is <see cref="ProbeBoxSize.Custom"/>, omitted from the file otherwise.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultBoxHeight)]
	[Range(MinBoxHeight, MaxBoxSide)]
	[Category("Graph")]
	[DisplayName("Box height")]
	[Description("Height of the graph box in canvas pixels; custom box size only. A box larger than the canvas is shrunk to fit it, aspect kept.")]
	public int BoxHeight
	{
		get => _boxHeight;
		set => SetProperty(ref _boxHeight, value);
	}

	/// <summary>Sliding window of the last steps, or the whole run; for a graph over time, a point probe's or a counting detector's (not <see cref="ShowsProfile"/>).</summary>
	[XmlAttribute]
	[DefaultValue(ProbeScaleMode.Running)]
	[Category("Axes")]
	[DisplayName("Step axis")]
	[Description("Sliding window of the last steps, or the whole run; point probes and counting detectors only.")]
	public ProbeScaleMode ScaleMode
	{
		get => _scaleMode;
		set => SetProperty(ref _scaleMode, value);
	}

	/// <summary>Whether the step axis follows the samples recorded so far; for a graph over time, a point probe's or a counting detector's (not <see cref="ShowsProfile"/>).</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("Axes")]
	[DisplayName("Auto-scale steps")]
	[Description("Let the step axis follow the samples recorded so far; point probes and counting detectors only.")]
	public bool AutoScaleX
	{
		get => _autoScaleX;
		set => SetProperty(ref _autoScaleX, value);
	}

	/// <summary>Whether the value axis is fitted to the data instead of <see cref="YMin"/>..<see cref="YMax"/>.</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("Axes")]
	[DisplayName("Auto-scale values")]
	[Description("Fit the value axis to the data instead of the fixed minimum and maximum.")]
	public bool AutoScaleY
	{
		get => _autoScaleY;
		set => SetProperty(ref _autoScaleY, value);
	}

	/// <summary>Lower bound of the value axis when it is not auto-scaled.</summary>
	[XmlAttribute]
	[DefaultValue(-1.0)]
	[Category("Axes")]
	[DisplayName("Value minimum")]
	[Description("Lower bound of the value axis when it is not auto-scaled.")]
	public double YMin
	{
		get => _yMin;
		set => SetProperty(ref _yMin, value);
	}

	/// <summary>Upper bound of the value axis when it is not auto-scaled; must exceed <see cref="YMin"/>.</summary>
	[XmlAttribute]
	[DefaultValue(1.0)]
	[Category("Axes")]
	[DisplayName("Value maximum")]
	[Description("Upper bound of the value axis when it is not auto-scaled.")]
	public double YMax
	{
		get => _yMax;
		set => SetProperty(ref _yMax, value);
	}

	/// <summary>
	/// A linear or a logarithmic value axis; logarithmic only on the intensity layer (the field's amplitude changes
	/// sign): setting the layer to the field coerces it, <see cref="Normalize"/> re-checks it. A graph setting, not
	/// a measurement: the recordings and the CSV export keep the plain values.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(ProbeValueScale.Linear)]
	[Category("Axes")]
	[DisplayName("Value axis")]
	[Description("A linear or a logarithmic value axis; intensity probes and spectra only, the field's values over time are always linear.")]
	public ProbeValueScale YScale
	{
		get => _yScale;
		set
		{
			if (SetProperty(ref _yScale, value))
			{
				OnPropertyChanged(nameof(IsLogarithmic));
			}
		}
	}

	/// <summary>
	/// Decades a logarithmic value axis spans below its top (auto-scaled or <see cref="YMax"/>); smaller values,
	/// zero included, are drawn on the bottom line. The bottom is <see cref="YMin"/> instead when the axis is
	/// fixed and <see cref="YMin"/> is positive. Clamped to <see cref="MinDecades"/>..<see cref="MaxDecades"/>.
	/// </summary>
	[XmlAttribute]
	[DefaultValue(DefaultDecades)]
	[Range(MinDecades, MaxDecades)]
	[Category("Axes")]
	[DisplayName("Decades")]
	[Description("Decades a logarithmic value axis spans below its top; smaller values, zero included, sit on the bottom line.")]
	public int Decades
	{
		get => _decades;
		set => SetProperty(ref _decades, value);
	}

	/// <summary>Whether the graph's value axis is logarithmic: <see cref="YScale"/> says so and the probe is on the intensity layer. Raises its change with either.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsLogarithmic => YScale == ProbeValueScale.Logarithmic && AllowsLogarithmic;

	/// <summary>Width of the sliding step window for <see cref="ProbeScaleMode.Running"/>, in steps.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultWindow)]
	[Range(MinWindow, MaxWindow)]
	[Category("Axes")]
	[DisplayName("Window")]
	[Description("Width of the sliding step window, in steps.")]
	public int Window
	{
		get => _window;
		set => SetProperty(ref _window, value);
	}

	/// <summary>Step at which recording starts; 0 records from the first step.</summary>
	[XmlAttribute]
	[DefaultValue(0)]
	[Range(0, int.MaxValue)]
	[Category("General")]
	[DisplayName("Start after step")]
	[Description("Step at which recording starts; 0 records from the first step.")]
	public int StartAfter
	{
		get => _startAfter;
		set => SetProperty(ref _startAfter, value);
	}

	/// <summary>Tells <see cref="XmlSerializer"/> to write B only for line probes.</summary>
	public bool ShouldSerializeBX() => Kind == ProbeKind.Line;

	/// <summary>Tells <see cref="XmlSerializer"/> to write B only for line probes.</summary>
	public bool ShouldSerializeBY() => Kind == ProbeKind.Line;

	/// <summary>
	/// Tells <see cref="XmlSerializer"/> to write the box's left edge unless it and <see cref="AX"/> are both 0 (2026-12-01, found
	/// by a run of random projects): a probe being read is new, its box on point A, so the reader's <see cref="AX"/> moves the box
	/// along, and a box at 0 left out of the file came back on the probe; written, it is read after A and stays where it was.
	/// </summary>
	public bool ShouldSerializeBoxX() => BoxX != 0 || AX != 0;

	/// <summary>Tells <see cref="XmlSerializer"/> to write the box's top edge unless it and <see cref="AY"/> are both 0, as <see cref="ShouldSerializeBoxX"/>.</summary>
	public bool ShouldSerializeBoxY() => BoxY != 0 || AY != 0;

	/// <summary>Tells <see cref="XmlSerializer"/> to write the box width only for a custom box size.</summary>
	public bool ShouldSerializeBoxWidth() => BoxSize == ProbeBoxSize.Custom;

	/// <summary>Tells <see cref="XmlSerializer"/> to write the box height only for a custom box size.</summary>
	public bool ShouldSerializeBoxHeight() => BoxSize == ProbeBoxSize.Custom;

	/// <summary>
	/// Whether a change of <paramref name="property"/> changes what a run measures (position, kind, layer,
	/// measurement, start step, name, active), as opposed to how the graph is drawn (box and axes).
	/// </summary>
	public static bool AffectsMeasurement(string? property) =>
		property is nameof(Name) or nameof(Active) or nameof(Layer) or nameof(Measurement) or nameof(Kind)
			or nameof(AX) or nameof(AY) or nameof(BX) or nameof(BY) or nameof(StartAfter) or nameof(Detector) or nameof(Sensitivity) or nameof(BinSize)
			or nameof(CorrelationRange) or nameof(CorrelationBin) or nameof(IntensityWindow) or nameof(CorrelationMode);

	/// <summary>The measurements a probe on <paramref name="layer"/> can record (the editor offers only these).</summary>
	public static ProbeMeasurement[] MeasurementsFor(ProbeLayer layer) =>
		layer == ProbeLayer.Field ? [ProbeMeasurement.Amplitude] : [ProbeMeasurement.Value, ProbeMeasurement.IntegratedValue];


	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public IEnumerable<(int X, int Y)> Anchors => Kind == ProbeKind.Line ? [(AX, AY), (BX, BY)] : [(AX, AY)];

	/// <summary>Moves point A, and point B of a line probe, by the delta; the graph box follows while it sits on point A.</summary>
	public void MoveBy(int dx, int dy)
	{
		AX += dx;
		AY += dy;
		if (Kind == ProbeKind.Line)
		{
			BX += dx;
			BY += dy;
		}
	}

	/// <summary>
	/// Forces a consistent state: the field only allows <see cref="ProbeMeasurement.Amplitude"/>,
	/// the intensity output never does; the field's value axis is linear; an empty or inverted Y range becomes
	/// -1..1; the window, the custom box size, the start step and the decades are clamped.
	/// </summary>
	public void Normalize()
	{
		Name ??= "";
		if (!Enum.IsDefined(Detector))
		{
			Detector = ProbeDetector.Standard;
		}
		if (IsCorrelation)
		{
			// a correlation detector samples the field at the line's two ends and is shown on the intensity picture, whatever the
			// file says (the sampler goes by the detector, not by the layer and the measurement)
			Kind = ProbeKind.Line;
			Layer = ProbeLayer.Intensity;
			Measurement = ProbeMeasurement.Value;
		}
		else if (IsDetector)
		{
			// a probabilistic detector is a line probe of the integrated intensity, whatever the file says
			Kind = ProbeKind.Line;
			Layer = ProbeLayer.Intensity;
			Measurement = ProbeMeasurement.IntegratedValue;
		}
		Sensitivity = double.IsFinite(Sensitivity) ? Math.Clamp(Sensitivity, 0.0, MaxSensitivity) : DefaultSensitivity;
		BinSize = Math.Clamp(BinSize, 1, MaxBinSize);
		CorrelationRange = Math.Clamp(CorrelationRange, 1, MaxCorrelationRange);
		// a bound that depends on another value: a bin no wider than the range
		CorrelationBin = Math.Clamp(CorrelationBin, 1, CorrelationRange);
		IntensityWindow = Math.Clamp(IntensityWindow, 1, MaxIntensityWindow);
		if (!Enum.IsDefined(CorrelationMode))
		{
			CorrelationMode = CorrelationMode.Intensity;
		}
		if (!Enum.IsDefined(Graph))
		{
			Graph = ProbeGraphKind.Waveform;
		}
		TimeConstant = Math.Clamp(TimeConstant, MinTimeConstant, MaxTimeConstant);
		MaxFrequency = double.IsFinite(MaxFrequency) ? Math.Clamp(MaxFrequency, MinMaxFrequency, MaxMaxFrequency) : DefaultMaxFrequency;
		Smoothing = double.IsFinite(Smoothing) ? Math.Clamp(Math.Round(Smoothing, 1), 0.0, MaxSmoothing) : 0.0;
		if (Layer == ProbeLayer.Field)
		{
			Measurement = ProbeMeasurement.Amplitude;
			if (!ShowsSpectrum)
			{
				YScale = ProbeValueScale.Linear;
			}
		}
		else if (Measurement == ProbeMeasurement.Amplitude)
		{
			Measurement = ProbeMeasurement.Value;
		}
		if (YMax <= YMin)
		{
			YMin = -1.0;
			YMax = 1.0;
		}
		Window = Math.Clamp(Window, MinWindow, MaxWindow);
		BoxWidth = Math.Clamp(BoxWidth, MinBoxWidth, MaxBoxSide);
		BoxHeight = Math.Clamp(BoxHeight, MinBoxHeight, MaxBoxSide);
		StartAfter = Math.Max(0, StartAfter);
		Decades = Math.Clamp(Decades, MinDecades, MaxDecades);
	}

	/// <summary>Makes this a standard probe of <paramref name="preset"/>: its layer, measurement, kind and graph, then <see cref="Normalize"/>.</summary>
	public void Apply(ProbePreset preset)
	{
		Detector = ProbeDetector.Standard;
		(Layer, Measurement, Kind) = preset switch
		{
			ProbePreset.FieldPoint or ProbePreset.FieldPointSpectrum => (ProbeLayer.Field, ProbeMeasurement.Amplitude, ProbeKind.Point),
			ProbePreset.FieldLine => (ProbeLayer.Field, ProbeMeasurement.Amplitude, ProbeKind.Line),
			ProbePreset.IntensityPoint => (ProbeLayer.Intensity, ProbeMeasurement.Value, ProbeKind.Point),
			ProbePreset.IntensityLine => (ProbeLayer.Intensity, ProbeMeasurement.Value, ProbeKind.Line),
			ProbePreset.IntegratedPoint => (ProbeLayer.Intensity, ProbeMeasurement.IntegratedValue, ProbeKind.Point),
			_ => (ProbeLayer.Intensity, ProbeMeasurement.IntegratedValue, ProbeKind.Line),
		};
		Graph = preset == ProbePreset.FieldPointSpectrum ? ProbeGraphKind.Spectrum : ProbeGraphKind.Waveform;
		Normalize();
	}

	/// <summary>A copy with the same settings and no change subscribers.</summary>
	public Probe Clone() => ShallowClone<Probe>();

	/// <summary>The name, for display in the project tree and property grids.</summary>
	public override string ToString() => Name;
}
