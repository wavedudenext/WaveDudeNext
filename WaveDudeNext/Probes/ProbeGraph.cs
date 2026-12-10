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
using System.Numerics;
using WaveDudeNext.Model;

namespace WaveDudeNext.Probes;

/// <summary>A size in canvas pixels.</summary>
/// <param name="Width">Width in canvas pixels.</param>
/// <param name="Height">Height in canvas pixels.</param>
public readonly record struct BoxSize(int Width, int Height);

/// <summary>A rectangle in canvas pixels, origin at the top left.</summary>
/// <param name="X">Left edge.</param>
/// <param name="Y">Top edge.</param>
/// <param name="Width">Width, at least 1.</param>
/// <param name="Height">Height, at least 1.</param>
public readonly record struct BoxRect(int X, int Y, int Width, int Height);

/// <summary>One tick of a graph axis.</summary>
/// <param name="Position">Pixel position along the axis, relative to the box's top-left corner (x for the step/position axis, y for the value axis).</param>
/// <param name="Label">The tick's text.</param>
/// <param name="IsZero">Whether this is the zero line, drawn brighter than the grid.</param>
public readonly record struct GraphTick(float Position, string Label, bool IsZero);

/// <summary>
/// What a probe graph shows at one instant: the first <see cref="Count"/> samples of a point probe's series
/// (value i belongs to step i + 1), or the profile of a line probe at that instant. Taken from a
/// <see cref="ProbeTrace"/> with <see cref="At"/> for the frame the preview shows; <c>default</c> is an
/// empty graph. The arrays are the trace's own and are only read.
/// </summary>
/// <param name="Values">The series' backing array, or null; only the first <see cref="Count"/> entries are shown.</param>
/// <param name="Count">Samples shown, 0 for none.</param>
/// <param name="Profile">The line profile of the instant, or null for none.</param>
/// <param name="ProfileLength">Length of the probe line in canvas pixels, the x span of a profile graph.</param>
/// <param name="StepsSampled">Steps completed at the instant shown; gates a line probe's "start after step".</param>
public readonly record struct ProbeGraphData(float[]? Values, int Count, float[]? Profile, double ProfileLength, int StepsSampled)
{
	/// <summary>
	/// The run's <see cref="Simulation.SourceFrequencyScale"/>, which turns a spectrum's angular frequencies into source
	/// frequency units (<see cref="ProbeGraph.SpectrumOf"/>); 0, the default of an empty graph, stands for the simulation's default.
	/// </summary>
	public double FrequencyScale { get; init; }

	/// <summary>
	/// The trace as it stood when frame <paramref name="frame"/> was recorded, after 0-based step
	/// <paramref name="step"/>: the series cut off after that step (fewer when the run has not got there), and
	/// the profile recorded with that frame. When that frame's profile has not arrived yet (a run delivers its
	/// probe batches a little behind its frames, and a scrub can run ahead of it) the newest profile stands in,
	/// so the graph never drops to an empty axis for a moment (the user's flicker, 2026-10-14).
	/// </summary>
	/// <param name="trace">The probe's trace.</param>
	/// <param name="step">The 0-based index of the step shown (frame × visualise-every).</param>
	/// <param name="frame">The frame shown.</param>
	/// <param name="frequencyScale">The run's source frequency scale, for a spectrum (<see cref="FrequencyScale"/>).</param>
	public static ProbeGraphData At(ProbeTrace trace, int step, int frame, double frequencyScale = Simulation.DefaultSourceFrequencyScale)
	{
		int count = Math.Clamp(step + 1, 0, trace.Series.Count);
		int profiles = trace.Profiles.Count;
		float[]? profile = profiles == 0 ? null : trace.Profiles[Math.Clamp(frame, 0, profiles - 1)];
		return new ProbeGraphData(trace.Series.Values, count, profile, trace.ProfileLength, Math.Min(trace.StepsSampled, step + 1)) { FrequencyScale = frequencyScale };
	}
}

/// <summary>
/// How a renderer sets the text of a graph box: the font size and line height in the box's pixels, and how
/// wide a given label comes out. The text does not scale with the box (the author's rule, box height over
/// 14, gave 9 px labels on small boxes and 20 px on large ones, 2026-10-14): the preview passes its fixed
/// UI size, an export the size it wants in canvas pixels.
/// </summary>
/// <param name="fontSize">Font height in pixels.</param>
/// <param name="lineHeight">Height of one text line in pixels (what the renderer reserves for a label).</param>
/// <param name="measure">Width of a label in pixels, as the renderer will draw it.</param>
/// <param name="axisTitle">The axis titles in the renderer's language; null for English.</param>
public sealed class ProbeGraphStyle(float fontSize, float lineHeight, Func<string, float> measure, Func<ProbeAxisTitle, string>? axisTitle = null)
{
	/// <summary>The text of an axis title in the renderer's language; English without a renderer's (<see cref="EnglishAxisTitle"/>).</summary>
	public Func<ProbeAxisTitle, string> AxisTitle { get; } = axisTitle ?? EnglishAxisTitle;

	/// <summary>The English axis titles, for harnesses and as the fallback.</summary>
	public static string EnglishAxisTitle(ProbeAxisTitle title) => title switch
	{
		ProbeAxisTitle.Step => "Step",
		ProbeAxisTitle.Position => "Position (px)",
		ProbeAxisTitle.Frequency => "Frequency",
		ProbeAxisTitle.Amplitude => "Amplitude",
		ProbeAxisTitle.Intensity => "Intensity",
		ProbeAxisTitle.IntegratedIntensity => "Integrated intensity",
		ProbeAxisTitle.DetectionsPerStep => "Detections per step",
		ProbeAxisTitle.Delay => "Delay τ (steps)",
		ProbeAxisTitle.Correlation => "g(2)(τ)",
		_ => "Detections",
	};

	/// <summary>Font height in pixels.</summary>
	public float FontSize { get; } = fontSize;

	/// <summary>Height of one text line in pixels.</summary>
	public float LineHeight { get; } = lineHeight;

	/// <summary>Width of a label in pixels.</summary>
	public Func<string, float> Measure { get; } = measure;

	/// <summary>A style without a renderer: 0.6 font sizes per character and 1.3 font sizes per line, English axis titles, for harnesses.</summary>
	public static ProbeGraphStyle Estimate(float fontSize) => new(fontSize, fontSize * 1.3f, text => text.Length * fontSize * 0.6f);
}

/// <summary>What an axis of a probe graph is named (2026-11-19, the user's request), in the renderer's language (<see cref="ProbeGraphStyle.AxisTitle"/>).</summary>
public enum ProbeAxisTitle
{
	/// <summary>The step of a series.</summary>
	Step,
	/// <summary>The position along a line probe, in canvas pixels.</summary>
	Position,
	/// <summary>The frequency of a spectrum, in source frequency units.</summary>
	Frequency,
	/// <summary>The field's amplitude, or a spectrum's.</summary>
	Amplitude,
	/// <summary>The averaged intensity.</summary>
	Intensity,
	/// <summary>The intensity summed over the run.</summary>
	IntegratedIntensity,
	/// <summary>A counting detector's detections each step.</summary>
	DetectionsPerStep,
	/// <summary>An imaging detector's detections added up.</summary>
	Detections,
	/// <summary>A correlation detector's delay between its two sites, in steps.</summary>
	Delay,
	/// <summary>A correlation detector's second-order coherence g⁽²⁾(τ).</summary>
	Correlation,
}

/// <summary>
/// The geometry of one probe graph box, in pixels relative to the box's top-left corner, ready to be drawn by
/// any renderer: the plot area, the ticks of both axes with their labels, the curve as a polyline (already
/// reduced to a min/max pair per pixel column when the data is denser than the plot), the title and the
/// readout. Produced by <see cref="ProbeGraph.Layout"/>. Immutable.
/// </summary>
/// <param name="Width">Box width in pixels.</param>
/// <param name="Height">Box height in pixels.</param>
/// <param name="IsVisible">False when the box is too small to draw at all (under 40 × 30).</param>
/// <param name="HasPlot">False when only the box, its border and title fit (plot under 20 × 15 even without labels); the axes and curve are then empty.</param>
/// <param name="FontSize">Label and title font height in pixels (the style's).</param>
/// <param name="LineWidth">Curve stroke width in pixels.</param>
/// <param name="PlotX">Left edge of the plot area.</param>
/// <param name="PlotY">Top edge of the plot area.</param>
/// <param name="PlotWidth">Width of the plot area.</param>
/// <param name="PlotHeight">Height of the plot area.</param>
/// <param name="YTicks">Value-axis ticks: horizontal grid lines at y = Position, labelled right-aligned in the left margin. Labels are empty when the box is too small for them (<see cref="ShowLabels"/>).</param>
/// <param name="XTicks">Step or position axis ticks: vertical grid lines at x = Position, labelled centred below the plot (kept inside the box).</param>
/// <param name="ShowLabels">Whether the tick labels fit; without them the plot takes the margins.</param>
/// <param name="Curve">The curve's points in order; one point is a dot, none is nothing. Clip to the plot area when stroking.</param>
/// <param name="Title">The box title (the probe's name).</param>
/// <param name="Readout">Live readout for the title strip's right end ("= value" or "max value"), empty for none.</param>
/// <param name="XTitle">The horizontal axis's title, centred under the plot at <paramref name="XTitleTop"/>; empty when hidden or without room.</param>
/// <param name="YTitle">The vertical axis's title, drawn on its side (reading upwards) in the column of <paramref name="YTitleColumn"/> pixels at the box's left edge, centred on the plot; empty when hidden or without room.</param>
/// <param name="XTitleTop">Top of the horizontal axis title's text.</param>
/// <param name="YTitleColumn">Width taken at the left for the vertical title, 0 without one.</param>
/// <param name="Filled">Whether the curve is a histogram's outline, whose ends lie on the zero line, to be filled in <see cref="BarColour"/> and not stroked: a detector's bars, a pixel apart (2026-12-01, Jeroen's request).</param>
public sealed record ProbeGraphLayout(
	float Width,
	float Height,
	bool IsVisible,
	bool HasPlot,
	float FontSize,
	float LineWidth,
	float PlotX,
	float PlotY,
	float PlotWidth,
	float PlotHeight,
	IReadOnlyList<GraphTick> YTicks,
	IReadOnlyList<GraphTick> XTicks,
	bool ShowLabels,
	Vector2[] Curve,
	string Title,
	string Readout,
	string XTitle = "",
	string YTitle = "",
	float XTitleTop = 0f,
	float YTitleColumn = 0f,
	bool Filled = false)
{
	/// <summary>The colour of a detector's bars (<see cref="Filled"/>), opaque: a blue apart from the standard probes' yellow curve.</summary>
	public static readonly (byte R, byte G, byte B) BarColour = (31, 119, 180);

	/// <summary>Left edge of the y labels' column (right-aligned up to <see cref="PlotX"/> − <see cref="ProbeGraph.LabelGap"/>), right of the vertical title.</summary>
	public float LabelLeft => ProbeGraph.EdgePad + YTitleColumn;

	/// <summary>Top of the title strip's text.</summary>
	public float TitleTop => ProbeGraph.EdgePad;
}

/// <summary>
/// The numbers behind a probe graph box (a port of the author's GDI+ painter without the drawing): the box
/// rectangle on the canvas, the axis ranges, "nice" ticks, the curve reduced to the pixel grid, and the readout.
/// Everything is pure arithmetic over a <see cref="Probe"/>'s settings and a <see cref="ProbeGraphData"/>, so
/// the WPF preview and a later export draw the same graph. Thread-free: no state.
/// <list type="bullet">
/// <item><description>Point probe: value (y) against the simulation step (x), either the whole run or a running window.</description></item>
/// <item><description>Line probe: value (y) against the position on the line A–B in canvas pixels (x), at the instant shown.</description></item>
/// </list>
/// </summary>
public static class ProbeGraph
{
	/// <summary>Smallest box that is drawn at all, in pixels.</summary>
	public const int MinVisibleWidth = 40;

	/// <summary>Smallest box that is drawn at all, in pixels.</summary>
	public const int MinVisibleHeight = 30;

	/// <summary>Space between the box edge and its text, in pixels.</summary>
	public const float EdgePad = 3f;

	/// <summary>Space between a label and the plot frame, in pixels.</summary>
	public const float LabelGap = 4f;

	/// <summary>Right margin of the plot, in pixels (room for the last x label to overhang).</summary>
	private const float RightMargin = 8f;

	/// <summary>Margin on a side whose labels were dropped, in pixels.</summary>
	private const float BareMargin = 6f;

	/// <summary>Least space between two x labels, in pixels.</summary>
	private const float XLabelSpacing = 8f;

	/// <summary>Smallest plot that is drawn, in pixels.</summary>
	private const float MinPlotWidth = 20f;
	private const float MinPlotHeight = 15f;

	/// <summary>The fixed box sizes, in the order of the enum, for snapping a dragged size.</summary>
	private static readonly ProbeBoxSize[] Presets = [ProbeBoxSize.Tiny, ProbeBoxSize.Small, ProbeBoxSize.Medium, ProbeBoxSize.Large, ProbeBoxSize.ExtraLarge];

	/// <summary>Unscaled box size in canvas pixels for a fixed box size; Medium (and any unknown value, Custom included) is 400 × 200.</summary>
	public static BoxSize NominalBoxSize(ProbeBoxSize boxSize) => boxSize switch
	{
		ProbeBoxSize.Tiny => new BoxSize(200, 100),
		ProbeBoxSize.Small => new BoxSize(300, 150),
		ProbeBoxSize.Large => new BoxSize(500, 250),
		ProbeBoxSize.ExtraLarge => new BoxSize(700, 350),
		_ => new BoxSize(Probe.DefaultBoxWidth, Probe.DefaultBoxHeight),
	};

	/// <summary>The probe's box size in canvas pixels: its own width and height for a custom size, else the fixed size.</summary>
	public static BoxSize BoxSizeOf(Probe probe) => probe.BoxSize == ProbeBoxSize.Custom
		? new BoxSize(Math.Clamp(probe.BoxWidth, Probe.MinBoxWidth, Probe.MaxBoxSide), Math.Clamp(probe.BoxHeight, Probe.MinBoxHeight, Probe.MaxBoxSide))
		: NominalBoxSize(probe.BoxSize);

	/// <summary>
	/// The graph box of a probe on a canvas: its size, shrunk (keeping the aspect ratio) only when it is wider
	/// or taller than the canvas, placed at the probe's box position and clamped to stay inside the canvas. Until
	/// 2026-10-18 a box was held to half the canvas width (Wave Dude 2D's rule for its fixed sizes), which cut a
	/// custom size below the typed values without a word.
	/// </summary>
	/// <param name="probe">Provides the box size and the wanted position.</param>
	/// <param name="w">Canvas width in pixels.</param>
	/// <param name="h">Canvas height in pixels.</param>
	/// <returns>The box in canvas pixels, never smaller than 1 × 1.</returns>
	public static BoxRect BoxInCanvas(Probe probe, int w, int h)
	{
		BoxSize nominal = BoxSizeOf(probe);
		double scale = 1.0;
		if (nominal.Width > w)
		{
			scale = Math.Min(scale, (double)w / nominal.Width);
		}
		if (nominal.Height > h)
		{
			scale = Math.Min(scale, (double)h / nominal.Height);
		}
		int boxWidth = Math.Max(1, (int)Math.Round(nominal.Width * scale));
		int boxHeight = Math.Max(1, (int)Math.Round(nominal.Height * scale));
		int boxX = Math.Max(0, Math.Min(w - boxWidth, probe.BoxX));
		int boxY = Math.Max(0, Math.Min(h - boxHeight, probe.BoxY));
		return new BoxRect(boxX, boxY, boxWidth, boxHeight);
	}

	/// <summary>
	/// The box size setting for a size the user dragged: a fixed size when both sides are within 8 % (at
	/// least 8 pixels) of it, else a custom size clamped to the accepted range. Applied by the preview when the
	/// box's corner is dragged, so the fixed sizes act as snap points.
	/// </summary>
	/// <param name="width">Wanted width in canvas pixels.</param>
	/// <param name="height">Wanted height in canvas pixels.</param>
	/// <returns>The size setting and the size it stands for.</returns>
	public static (ProbeBoxSize Size, BoxSize Box) Snap(int width, int height)
	{
		foreach (ProbeBoxSize preset in Presets)
		{
			BoxSize nominal = NominalBoxSize(preset);
			if (Math.Abs(width - nominal.Width) <= Math.Max(8, nominal.Width * 0.08) && Math.Abs(height - nominal.Height) <= Math.Max(8, nominal.Height * 0.08))
			{
				return (preset, nominal);
			}
		}
		return (ProbeBoxSize.Custom, new BoxSize(Math.Clamp(width, Probe.MinBoxWidth, Probe.MaxBoxSide), Math.Clamp(height, Probe.MinBoxHeight, Probe.MaxBoxSide)));
	}

	/// <summary>
	/// The axis ranges of a probe graph. For series graphs x is the step number (sample i sits at x = i + 1),
	/// spanning either the whole run or a running window; for profiles x is the distance along the line in
	/// canvas pixels. y comes from the probe's fixed range (falling back to -1..1 when it is empty or inverted)
	/// or, with auto-scaling, from the visible data plus a small margin. A logarithmic axis
	/// (<see cref="Probe.IsLogarithmic"/>) gets a positive range, see <see cref="LogRange"/>.
	/// </summary>
	/// <param name="probe">Selects kind, scale mode, fixed y range and auto-scaling.</param>
	/// <param name="data">The data shown; <c>default</c> yields the ranges of an empty graph.</param>
	/// <param name="totalSteps">Total steps of the run; the upper x limit of full-scale series graphs without auto-scaling.</param>
	/// <param name="xMin">Receives the lower x limit.</param>
	/// <param name="xMax">Receives the upper x limit, always greater than <paramref name="xMin"/>.</param>
	/// <param name="yMin">Receives the lower y limit; positive on a logarithmic axis.</param>
	/// <param name="yMax">Receives the upper y limit, always greater than <paramref name="yMin"/>.</param>
	public static void ComputeRanges(Probe probe, in ProbeGraphData data, int totalSteps, out double xMin, out double xMax, out double yMin, out double yMax) =>
		RangesOf(probe, GraphedData(probe, data), totalSteps, out xMin, out xMax, out yMin, out yMax);

	/// <summary>
	/// What a probe's graph draws from its data: a spectrum as its profile (<see cref="SpectrumData"/>), a profile smoothed by
	/// <see cref="Probe.Smoothing"/> (<see cref="Smoothed"/>), else the data itself. Thread-free.
	/// </summary>
	/// <param name="probe">Selects the graph and the smoothing.</param>
	/// <param name="data">The recorded data.</param>
	public static ProbeGraphData GraphedData(Probe probe, in ProbeGraphData data)
	{
		if (probe.ShowsSpectrum)
		{
			return SpectrumData(probe, data);
		}
		if (probe.ShowsProfile && probe.Smoothing > 0.0 && data.Profile is { Length: > 2 } profile && data.ProfileLength > 0.0)
		{
			return data with { Profile = Smoothed(profile, 0, probe.Smoothing * (profile.Length - 1) / data.ProfileLength, false) };
		}
		return data;
	}

	/// <summary><see cref="ComputeRanges"/> for data that is already the graph's (<see cref="GraphedData"/>).</summary>
	private static void RangesOf(Probe probe, in ProbeGraphData data, int totalSteps, out double xMin, out double xMax, out double yMin, out double yMax)
	{
		if (probe.ShowsProfile || probe.ShowsSpectrum)
		{
			ProfileRanges(probe, data, out xMin, out xMax, out yMin, out yMax);
		}
		else
		{
			SeriesRanges(probe, data, totalSteps, Math.Max(0, probe.StartAfter), out xMin, out xMax, out yMin, out yMax);
		}
	}

	/// <summary>
	/// Ranges of a time-series graph. Full mode spans from <paramref name="startStep"/> to the samples shown
	/// (auto-scaled x) or to the run length. Running mode shows a window of the probe's <see cref="Probe.Window"/>
	/// (at least 10) steps that slides with the samples shown; auto-scaled it starts narrow and grows to full
	/// width, otherwise it is full width from the start. Auto-scaled y is fitted to the samples inside the x
	/// range. With "start after step" the samples before that step are trimmed off: x never goes below it, so
	/// the visible range starts there (with more room for the data that follows, especially at full scale,
	/// which would otherwise show mostly empty space before the data starts).
	/// </summary>
	private static void SeriesRanges(Probe probe, in ProbeGraphData data, int totalSteps, double startStep, out double xMin, out double xMax, out double yMin, out double yMax)
	{
		int count = data.Values == null ? 0 : data.Count;
		double sampleCount = count;
		if (probe.ScaleMode == ProbeScaleMode.Full)
		{
			xMin = startStep;
			xMax = probe.AutoScaleX ? Math.Max(sampleCount, startStep + 1.0) : Math.Max(totalSteps, startStep + 1.0);
		}
		else
		{
			double window = Math.Max(Probe.MinWindow, probe.Window);
			if (probe.AutoScaleX)
			{
				xMax = Math.Max(sampleCount, startStep + 1.0);
				xMin = Math.Max(startStep, xMax - window);
			}
			else
			{
				xMax = Math.Max(sampleCount, startStep + window);
				xMin = Math.Max(startStep, xMax - window);
			}
		}
		if (xMax <= xMin)
		{
			xMax = xMin + 1.0;
		}
		FixedRange(probe, out yMin, out yMax);
		float hi = 0f;
		bool fitted = false;
		if (probe.AutoScaleY && count > 0)
		{
			int firstIndex = Math.Max(0, (int)Math.Floor(xMin) - 1);
			int lastIndex = Math.Min(count - 1, (int)Math.Ceiling(xMax));
			if (Extent(data.Values!, firstIndex, lastIndex, out float lo, out hi))
			{
				fitted = true;
				AutoRange(probe, lo, hi, ref yMin, ref yMax);
			}
		}
		if (probe.IsLogarithmic)
		{
			LogRange(probe, fitted, hi, ref yMin, ref yMax);
		}
	}

	/// <summary>
	/// Ranges of a line-profile graph: x spans 0..line length in canvas pixels (0..1 without a profile); y is
	/// the fixed range or, auto-scaled, fitted to the profile values. Intensity profiles that are entirely
	/// non-negative are fitted from 0 upwards.
	/// </summary>
	private static void ProfileRanges(Probe probe, in ProbeGraphData data, out double xMin, out double xMax, out double yMin, out double yMax)
	{
		xMin = 0.0;
		xMax = data.Profile != null && data.ProfileLength > 0.0 ? data.ProfileLength : 1.0;
		if (probe.IsCorrelation)
		{
			// a correlation detector's delays, centred on τ = 0
			xMin = -xMax / 2.0;
			xMax /= 2.0;
		}
		FixedRange(probe, out yMin, out yMax);
		float hi = 0f;
		bool fitted = false;
		if (probe.AutoScaleY && data.Profile is { } profile && Extent(profile, 0, profile.Length - 1, out float lo, out hi))
		{
			fitted = true;
			AutoRange(probe, lo, hi, ref yMin, ref yMax);
		}
		if (probe.IsLogarithmic)
		{
			LogRange(probe, fitted, hi, ref yMin, ref yMax);
		}
	}

	/// <summary>The probe's fixed y range, or -1..1 when it is empty, inverted or NaN (written so a NaN limit also falls back).</summary>
	private static void FixedRange(Probe probe, out double yMin, out double yMax)
	{
		yMin = probe.YMin;
		yMax = probe.YMax;
		if (!(yMax > yMin))
		{
			yMin = -1.0;
			yMax = 1.0;
		}
	}

	/// <summary>Smallest and largest finite value of <paramref name="values"/>[first..last]; false when there is none.</summary>
	private static bool Extent(float[] values, int first, int last, out float lo, out float hi)
	{
		lo = float.MaxValue;
		hi = float.MinValue;
		for (int i = Math.Max(0, first); i <= last && i < values.Length; i++)
		{
			float value = values[i];
			if (float.IsFinite(value))
			{
				lo = Math.Min(lo, value);
				hi = Math.Max(hi, value);
			}
		}
		return lo <= hi;
	}

	/// <summary>
	/// The auto-scaled value range for data spanning [lo, hi], written so the axis stays put as far as the data
	/// allows (the user's rule, 2026-10-14: fitting both ends independently made the zero line wander while the
	/// first oscillations arrived): a field amplitude gets a range symmetric about zero, ±(largest magnitude
	/// plus 8 %); an intensity (never negative) runs from 0 to the largest value plus 8 %; data that is still
	/// all zeros leaves the fixed range in place (the author's ±1e-6 fit flickered its labels until the first
	/// real value came). A range that goes negative on an intensity probe is treated like an amplitude.
	/// </summary>
	/// <param name="probe">Selects the measurement.</param>
	/// <param name="lo">Smallest data value.</param>
	/// <param name="hi">Largest data value, not below <paramref name="lo"/>.</param>
	/// <param name="yMin">The fixed lower limit; replaced unless the data is all zeros.</param>
	/// <param name="yMax">The fixed upper limit; replaced unless the data is all zeros.</param>
	private static void AutoRange(Probe probe, double lo, double hi, ref double yMin, ref double yMax)
	{
		double magnitude = Math.Max(Math.Abs(hi), Math.Abs(lo));
		if (magnitude <= 0.0)
		{
			return;
		}
		// a spectrum's amplitudes are never negative: from 0 up, like an intensity
		// a correlation is never negative either
		if (!probe.ShowsSpectrum && !probe.IsCorrelation && (probe.Measurement == ProbeMeasurement.Amplitude || lo < 0.0))
		{
			yMax = magnitude * (1.0 + Margin);
			yMin = -yMax;
		}
		else
		{
			yMin = 0.0;
			yMax = hi * (1.0 + Margin);
		}
	}

	/// <summary>Room above the largest value (and below the smallest of a symmetric axis), as a fraction, so the curve does not touch the plot border.</summary>
	private const double Margin = 0.08;

	/// <summary>
	/// The range of a logarithmic value axis, from the linear one: auto-scaled with data above zero, the top is the
	/// largest value raised by 8 % of the axis height (<see cref="Margin"/> × the decades, in decades) and the
	/// bottom <see cref="Probe.Decades"/> decades below it, so the axis keeps its height in decades while the
	/// data grows; otherwise the fixed maximum (1 when it is not positive) with a positive fixed minimum, or the
	/// decades below the maximum when the minimum is not positive or the axis is auto-scaled (data still all
	/// zero, the case of every intensity probe before the wave arrives).
	/// </summary>
	/// <param name="probe">Provides the decades and the fixed range.</param>
	/// <param name="fitted">Whether the axis is auto-scaled and the data has a finite value.</param>
	/// <param name="hi">Largest data value when <paramref name="fitted"/>.</param>
	/// <param name="yMin">Receives the lower limit, positive.</param>
	/// <param name="yMax">Receives the upper limit, greater than <paramref name="yMin"/>.</param>
	private static void LogRange(Probe probe, bool fitted, double hi, ref double yMin, ref double yMax)
	{
		double decades = Math.Clamp(probe.Decades, Probe.MinDecades, Probe.MaxDecades);
		if (fitted && hi > 0.0)
		{
			double top = Math.Log10(hi) + Margin * decades;
			yMax = Math.Pow(10.0, top);
			yMin = Math.Pow(10.0, top - decades);
			return;
		}
		FixedRange(probe, out yMin, out yMax);
		if (!(yMax > 0.0))
		{
			yMax = 1.0;
		}
		if (probe.AutoScaleY || !(yMin > 0.0) || !(yMin < yMax))
		{
			yMin = yMax / Math.Pow(10.0, decades);
		}
	}

	/// <summary>
	/// Tick values of a logarithmic axis over [lo, hi] (both positive): powers of ten, every first, second, third,
	/// fifth or tenth decade so that at most <paramref name="target"/> + 1 of them remain; an axis holding fewer
	/// than two powers of ten gets the "nice" ticks of <see cref="NiceTicks"/> instead (placed by their logarithm).
	/// </summary>
	/// <param name="lo">Lower end of the axis range, positive.</param>
	/// <param name="hi">Upper end of the axis range.</param>
	/// <param name="target">Approximate number of ticks wanted.</param>
	/// <returns>Ascending tick values, all positive.</returns>
	public static List<double> LogTicks(double lo, double hi, int target)
	{
		if (!(lo > 0.0) || !(hi > lo) || double.IsInfinity(hi))
		{
			return [];
		}
		int first = (int)Math.Ceiling(Math.Log10(lo) - 1e-9);
		int last = (int)Math.Floor(Math.Log10(hi) + 1e-9);
		if (last - first < 1)
		{
			return NiceTicks(lo, hi, target).FindAll(t => t > 0.0);
		}
		int every = 10;
		foreach (int candidate in new[] { 1, 2, 3, 5 })
		{
			if ((last - first) / candidate + 1 <= target + 1)
			{
				every = candidate;
				break;
			}
		}
		// the decades counted from a multiple of the spacing, so 1e-6, 1e-4, 1e-2 rather than 1e-5, 1e-3, 1e-1 shifting with the range
		var ticks = new List<double>();
		for (int exponent = first; exponent <= last; exponent++)
		{
			if (exponent % every == 0)
			{
				// a negative power as a division, which is correctly rounded: 1e-6 is the literal 1e-6
				ticks.Add(exponent >= 0 ? Math.Pow(10.0, exponent) : 1.0 / Math.Pow(10.0, -exponent));
			}
		}
		return ticks;
	}

	/// <summary>Formats a logarithmic axis tick: a power of ten from 0.01 to 100 as a plain number, beyond as "1e-6"; other values like <see cref="FormatTick"/>.</summary>
	public static string FormatLogTick(double v, IFormatProvider culture)
	{
		double exponent = Math.Round(Math.Log10(v));
		if (Math.Abs(v / Math.Pow(10.0, exponent) - 1.0) > 1e-6 || Math.Abs(exponent) <= 2)
		{
			return FormatTick(v, culture);
		}
		return "1e" + exponent.ToString("0", culture);
	}

	/// <summary>
	/// The value axis of a laid-out plot: maps a value to a pixel y inside it (bottom edge = minimum, top edge =
	/// maximum), linearly or by the value's logarithm; on a logarithmic axis a value at or below the minimum,
	/// zero and negative values included, lands on the bottom edge. Results are clamped to ±30000 so a renderer
	/// never sees coordinates far outside its surface.
	/// </summary>
	private readonly struct ValueAxis
	{
		private readonly double _lo;
		private readonly double _hi;
		private readonly bool _log;
		private readonly float _plotY;
		private readonly float _plotHeight;

		/// <summary>An axis from <paramref name="min"/> to <paramref name="max"/> (both positive when <paramref name="log"/>) over the plot rows.</summary>
		public ValueAxis(double min, double max, bool log, float plotY, float plotHeight)
		{
			_log = log;
			_lo = log ? Math.Log10(min) : min;
			_hi = log ? Math.Log10(max) : max;
			_plotY = plotY;
			_plotHeight = plotHeight;
		}

		/// <summary>The pixel y of <paramref name="v"/>.</summary>
		public float ToPixel(double v)
		{
			double t = _log ? (v > 0.0 ? Math.Max(Math.Log10(v), _lo) : _lo) : v;
			double py = _plotY + _plotHeight - (t - _lo) / (_hi - _lo) * _plotHeight;
			return (float)Math.Clamp(py, -30000.0, 30000.0);
		}
	}

	/// <summary>
	/// "Nice" (1/2/5 × 10ⁿ) tick positions covering [lo, hi], at most 40 of them. A tick within rounding
	/// distance of 0 is snapped to exactly 0 so the zero line can be recognised.
	/// </summary>
	/// <param name="lo">Lower end of the axis range.</param>
	/// <param name="hi">Upper end of the axis range.</param>
	/// <param name="target">Approximate number of ticks wanted.</param>
	/// <returns>Ascending tick values; empty when the range is empty, inverted or infinite.</returns>
	public static List<double> NiceTicks(double lo, double hi, int target)
	{
		var ticks = new List<double>();
		double span = hi - lo;
		// written this way round so a NaN span also yields no ticks
		if (!(span > 0.0) || double.IsInfinity(span))
		{
			return ticks;
		}
		double rawStep = span / Math.Max(1, target);
		double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(rawStep)));
		double mantissa = rawStep / magnitude;
		double step = mantissa switch
		{
			< 1.5 => 1.0,
			< 3.0 => 2.0,
			< 7.0 => 5.0,
			_ => 10.0,
		} * magnitude;
		double tick = Math.Ceiling(lo / step) * step;
		int guard = 0;
		while (tick <= hi + step * 1e-9 && guard < 40)
		{
			ticks.Add(Math.Abs(tick) < step * 1e-9 ? 0.0 : tick);
			tick += step;
			guard++;
		}
		return ticks;
	}

	/// <summary>Formats an axis value with three significant digits; 0 is just "0".</summary>
	public static string FormatTick(double v, IFormatProvider culture) => v == 0.0 ? "0" : v.ToString("G3", culture);

	/// <summary>Formats an x-axis position: as an integer when the visible <paramref name="span"/> is at least 10 units, otherwise with one decimal.</summary>
	public static string FormatPosition(double v, double span, IFormatProvider culture) =>
		span >= 10.0 ? Math.Round(v).ToString("0", culture) : v.ToString("0.#", culture);

	/// <summary>
	/// Lays out one graph box of <paramref name="width"/> × <paramref name="height"/> pixels. The text keeps
	/// the style's size; the margins come from the labels as measured (the widest value label on the left, a
	/// line below), the tick count is reduced when the labels would collide, and when the labels leave no room
	/// for a plot they are dropped before the plot is. A line probe with "start after step" shows neither
	/// profile nor readout until <see cref="ProbeGraphData.StepsSampled"/> has reached that step; a point
	/// probe's series is trimmed to the start step instead (see <see cref="ComputeRanges"/>) and drawn up to
	/// the current value even before it is reached.
	/// </summary>
	/// <param name="probe">Settings that select kind, scaling and the start-after gate; its name is the title.</param>
	/// <param name="data">The data shown; <c>default</c> for an empty graph.</param>
	/// <param name="totalSteps">Total steps of the run, see <see cref="ComputeRanges"/>.</param>
	/// <param name="width">Box width in pixels (view pixels for the preview, canvas pixels for an export).</param>
	/// <param name="height">Box height in pixels.</param>
	/// <param name="style">The renderer's text metrics in the same pixels.</param>
	/// <param name="culture">Number formatting of the labels; the current culture when null.</param>
	public static ProbeGraphLayout Layout(Probe probe, in ProbeGraphData data, int totalSteps, float width, float height, ProbeGraphStyle style, IFormatProvider? culture = null)
	{
		culture ??= CultureInfo.CurrentCulture;
		bool visible = width >= MinVisibleWidth && height >= MinVisibleHeight;
		float lineWidth = Math.Max(1.2f, height / 110f);
		float titleHeight = style.LineHeight + 2 * EdgePad;
		// a line probe (a profile of an instant) has nothing meaningful to show before the start step is reached,
		// so it stays blank until then; a point probe (a series) is trimmed instead, see SeriesRanges
		// (a counting detector is a line that gives a series, see Probe.ShowsProfile); a spectrum is drawn as a profile
		// over the frequency, made from the series (2026-11-19), which leaves out the samples before the start step itself
		bool spectrum = probe.ShowsSpectrum;
		ProbeGraphData graphed = GraphedData(probe, data);
		bool isLine = probe.ShowsProfile || spectrum;
		bool started = spectrum || probe.StartAfter <= 0 || data.StepsSampled >= probe.StartAfter;
		ProbeGraphData shown = isLine && !started ? default : graphed;
		// a point probe's own range/autoscale sees the real data (it is trimmed by "start after step" inside
		// SeriesRanges, not hidden); only a line probe uses the gated data, to stay blank until it starts
		RangesOf(probe, isLine ? shown : data, totalSteps, out double xMin, out double xMax, out double yMin, out double yMax);
		// the value labels decide the left margin; fewer of them when the plot is low
		bool log = probe.IsLogarithmic;
		List<double> YValues(int target) => log ? LogTicks(yMin, yMax, target) : NiceTicks(yMin, yMax, target);
		string YLabel(double tick) => log ? FormatLogTick(tick, culture) : FormatTick(tick, culture);
		List<double> yValues = YValues(4);
		float widestY = 0f;
		foreach (double tick in yValues)
		{
			widestY = Math.Max(widestY, style.Measure(YLabel(tick)));
		}
		// the axis titles (2026-11-19) take a line below the step labels and a column, the title on its side, left of the value
		// labels; when the room runs out the vertical one goes first (it is the longer for its axis), then the other, then the labels
		string wantedX = probe.ShowXAxisTitle ? style.AxisTitle(XAxisTitleOf(probe)) : "";
		string wantedY = probe.ShowYAxisTitle ? style.AxisTitle(YAxisTitleOf(probe)) : "";
		string xTitle = "", yTitle = "";
		float titleLine = style.LineHeight;
		float plotX = 0f, plotY = titleHeight, plotWidth = 0f, plotHeight = 0f;
		bool showLabels = false;
		foreach ((string x, string y) in new[] { (wantedX, wantedY), (wantedX, ""), ("", "") })
		{
			xTitle = x;
			yTitle = y;
			float yColumn = yTitle.Length > 0 ? titleLine + 1f : 0f;
			plotX = EdgePad + yColumn + widestY + LabelGap;
			plotWidth = width - plotX - RightMargin;
			plotHeight = height - plotY - (style.LineHeight + LabelGap) - (xTitle.Length > 0 ? titleLine : 0f);
			showLabels = visible && plotWidth >= MinPlotWidth && plotHeight >= MinPlotHeight
				// a title longer than its axis is left out rather than drawn over the box
				&& style.Measure(xTitle) <= plotWidth && style.Measure(yTitle) <= plotHeight;
			if (showLabels)
			{
				break;
			}
		}
		if (!showLabels)
		{
			// no room for labels: the plot takes their margins (the title strip stays)
			xTitle = "";
			yTitle = "";
			plotX = BareMargin;
			plotWidth = width - plotX - BareMargin;
			plotHeight = height - plotY - BareMargin;
		}
		float yTitleColumn = yTitle.Length > 0 ? titleLine + 1f : 0f;
		float xTitleTop = plotY + plotHeight + 2f + style.LineHeight;
		bool hasPlot = visible && plotWidth >= MinPlotWidth && plotHeight >= MinPlotHeight;
		if (!hasPlot)
		{
			return new ProbeGraphLayout(width, height, visible, false, style.FontSize, lineWidth, plotX, plotY, Math.Max(0, plotWidth), Math.Max(0, plotHeight), [], [], false, [], probe.Name, "");
		}
		if (showLabels)
		{
			// the labels must not overlap: adjacent ticks at least 1.1 lines apart, else fewer ticks (asking for two
			// outright gave a single tick at zero where three fitted, 2026-10-14)
			foreach (int target in new[] { 3, 2 })
			{
				if ((yValues.Count - 1) * style.LineHeight * 1.1f <= plotHeight)
				{
					break;
				}
				yValues = YValues(target);
			}
		}
		var axis = new ValueAxis(yMin, yMax, log, plotY, plotHeight);
		var yTicks = new List<GraphTick>();
		foreach (double tick in yValues)
		{
			yTicks.Add(new GraphTick(axis.ToPixel(tick), showLabels ? YLabel(tick) : "", tick == 0.0));
		}
		// the step/position labels: as many as fit side by side, 5 wanted
		var xTicks = new List<GraphTick>();
		foreach (int target in new[] { 5, 3, 2 })
		{
			xTicks.Clear();
			float labelsWidth = 0f;
			foreach (double tick in NiceTicks(xMin, xMax, target))
			{
				string label = showLabels ? FormatPosition(tick, xMax - xMin, culture) : "";
				labelsWidth += style.Measure(label) + XLabelSpacing;
				xTicks.Add(new GraphTick((float)(plotX + (tick - xMin) / (xMax - xMin) * plotWidth), label, tick == 0.0));
			}
			if (labelsWidth - XLabelSpacing <= plotWidth)
			{
				break;
			}
		}
		// a detector's detections are counts in bins, drawn as a histogram's outline (2026-12-01, Jeroen's request): an imaging
		// detector's bars are its bins along the line, a counting detector's its steps; a spectrum of either stays a line
		float baseline = Math.Clamp(axis.ToPixel(0.0), plotY, plotY + plotHeight);
		// a smoothed curve (2026-12-03) is no longer counts in bins and is drawn as a line
		bool histogram = probe.IsDetector && !spectrum && !(isLine && probe.Smoothing > 0.0);
		Vector2[] curve = histogram
			? isLine
				// a correlation detector's histogram has a value a bar, an imaging detector's a value a pixel of the line
				? HistogramOfProfile(shown.Profile, probe.IsCorrelation ? 1 : probe.BinSize, plotX, plotWidth, baseline, axis)
				: HistogramOfSeries(data.Values, data.Count, plotX, plotWidth, xMin, xMax, baseline, axis)
			: isLine
				? ProfilePoints(shown.Profile, plotX, plotWidth, axis)
				: SeriesPoints(data.Values, data.Count, plotX, plotWidth, xMin, xMax, axis);
		// g(2)(0) is read from the recorded bars, not from a smoothed curve
		string readout = spectrum ? SpectrumReadout(shown, culture)
			: probe.IsCorrelation ? CorrelationReadout(isLine && !started ? default : data, culture)
			: ReadoutText(isLine, shown, culture);
		return new ProbeGraphLayout(width, height, true, true, style.FontSize, lineWidth, plotX, plotY, plotWidth, plotHeight, yTicks, xTicks, showLabels, curve, probe.Name, readout,
			xTitle, yTitle, xTitleTop, yTitleColumn, histogram);
	}

	/// <summary>A correlation detector's readout: g⁽²⁾ at τ = 0, the middle bar; empty before it has one.</summary>
	private static string CorrelationReadout(in ProbeGraphData data, IFormatProvider culture) =>
		data.Profile is { Length: > 0 } bars && bars[bars.Length / 2] > 0f ? "g(2)(0) = " + bars[bars.Length / 2].ToString("0.000", culture) : "";

	/// <summary>What the horizontal axis of a probe's graph is: a correlation's delay, the frequency of a spectrum, the position along a line, else the step.</summary>
	public static ProbeAxisTitle XAxisTitleOf(Probe probe) =>
		probe.IsCorrelation ? ProbeAxisTitle.Delay : probe.ShowsSpectrum ? ProbeAxisTitle.Frequency : probe.ShowsProfile ? ProbeAxisTitle.Position : ProbeAxisTitle.Step;

	/// <summary>What the vertical axis of a probe's graph is: a correlation, a detector's detections, a spectrum's or the field's amplitude, else the intensity, plain or integrated.</summary>
	public static ProbeAxisTitle YAxisTitleOf(Probe probe) => probe.Detector switch
	{
		ProbeDetector.Correlation => ProbeAxisTitle.Correlation,
		ProbeDetector.Counting when !probe.ShowsSpectrum => ProbeAxisTitle.DetectionsPerStep,
		ProbeDetector.Imaging => ProbeAxisTitle.Detections,
		_ when probe.ShowsSpectrum || probe.Layer == ProbeLayer.Field => ProbeAxisTitle.Amplitude,
		_ => probe.Measurement == ProbeMeasurement.IntegratedValue ? ProbeAxisTitle.IntegratedIntensity : ProbeAxisTitle.Intensity,
	};

	/// <summary>Points of a spectrum across the frequency axis (<see cref="SpectrumOf"/>), enough that a peak is never lost between two.</summary>
	public const int SpectrumPoints = 1024;

	/// <summary>The spectrum's samples go back this many time constants, where the weight has fallen to 1e-5.</summary>
	private const double SpectrumDepth = 11.5;

	/// <summary>Largest transform a spectrum takes, 2²¹ points (<see cref="Probe.MaxTimeConstant"/>).</summary>
	private const int MaxTransform = 1 << 21;

	/// <summary>A probe's series as its spectrum graph's data: the spectrum as the profile, the axis top as its length; empty without two samples.</summary>
	private static ProbeGraphData SpectrumData(Probe probe, in ProbeGraphData data)
	{
		float[]? spectrum = SpectrumOf(probe, data.Values, data.Count, data.FrequencyScale, out double top);
		return new ProbeGraphData(null, 0, spectrum, top, data.StepsSampled) { FrequencyScale = data.FrequencyScale };
	}

	/// <summary>
	/// The amplitude spectrum of the first <paramref name="count"/> values of a probe's series at the last of them (2026-11-19,
	/// the user's request): sample i counts with the weight r^age, r = e^(−1 / <see cref="Probe.TimeConstant"/>), back to
	/// <see cref="SpectrumDepth"/> time constants or the start step, and the transform is divided by the weights' sum, so a sine of
	/// amplitude A comes out as A at its frequency. The weighted mean is taken out first and is the point at 0, its magnitude: the
	/// constant part of an intensity or a rectified field. A run shorter than a few time constants starts abruptly inside the
	/// window, which adds side lobes beside a peak. The frequencies are in source frequency units,
	/// level L being ω = L / 255 × 0.5 × <paramref name="frequencyScale"/> radians per step as for a source, from 0 to
	/// <see cref="Probe.MaxFrequency"/> or the grid's limit at π radians per step, whichever is lower. Computed by a zero-padded
	/// radix-2 transform with bins at most half a point apart, each of the <see cref="SpectrumPoints"/> points taking the largest
	/// bin within half a point of it, so a narrow peak keeps its height. Non-finite samples count as 0. With
	/// <see cref="Probe.AverageSpectrum"/> the spectrum is the average over the whole recording instead
	/// (<see cref="AveragedSpectrum"/>); with <see cref="Probe.Smoothing"/> it is smoothed in power (<see cref="Smoothed"/>). Thread-free.
	/// </summary>
	/// <param name="probe">Provides the time constant, the axis top and the start step.</param>
	/// <param name="values">The series, or null.</param>
	/// <param name="count">Samples to use, from the first.</param>
	/// <param name="frequencyScale">The run's source frequency scale; 0 or less for the default.</param>
	/// <param name="top">Receives the axis top in source frequency units.</param>
	/// <returns>The amplitudes at <see cref="SpectrumPoints"/> frequencies evenly from 0 to <paramref name="top"/>, or null with fewer than two samples.</returns>
	public static float[]? SpectrumOf(Probe probe, float[]? values, int count, double frequencyScale, out double top)
	{
		double scale = frequencyScale > 0.0 ? frequencyScale : Simulation.DefaultSourceFrequencyScale;
		// level -> cycles a step: L / 255 × 0.5 × scale / 2π
		double cyclesPerLevel = 0.5 * scale / 255.0 / (2.0 * Math.PI);
		top = Math.Clamp(probe.MaxFrequency, Probe.MinMaxFrequency, Probe.MaxMaxFrequency);
		top = Math.Min(top, 0.5 / cyclesPerLevel);
		int start = Math.Max(0, probe.StartAfter);
		if (values == null || count - start < 2)
		{
			return null;
		}
		double tau = Math.Clamp(probe.TimeConstant, Probe.MinTimeConstant, Probe.MaxTimeConstant);
		float[] result = probe.AverageSpectrum
			? AveragedSpectrum(values, count, start, tau, top, cyclesPerLevel)
			: FadingSpectrum(values, count, start, tau, top, cyclesPerLevel);
		if (probe.Smoothing > 0.0)
		{
			// smoothed in power, the constant part at 0 left out
			result = Smoothed(result, 1, probe.Smoothing * (SpectrumPoints - 1) / top, true);
		}
		return result;
	}

	/// <summary>Stretches of an averaged spectrum (<see cref="Probe.AverageSpectrum"/>) are this many time constants long.</summary>
	private const double AveragedStretch = 3.0;

	/// <summary>
	/// The averaged spectrum (2026-12-03, Jeroen's request; Welch's method): the samples from <paramref name="start"/> on are cut
	/// into stretches of <see cref="AveragedStretch"/> time constants, the newest ending at the last sample and each half
	/// overlapping the next (all of them in one stretch when there are fewer), each with its own mean taken out and weighted by a
	/// Hann window, and the power of each frequency averaged over the stretches. The window's equivalent width, 1.5 / stretch, is
	/// the fading window's, 1 / (2 τ), so a peak is as wide as there; a sine of amplitude A still comes out as A, and the scatter
	/// of a random signal falls with the square root of the stretches' number. Each stretch is zero-padded fourfold, and a point
	/// between two bins is interpolated between them. The point at 0 is the magnitude of the stretches' mean.
	/// </summary>
	private static float[] AveragedSpectrum(float[] values, int count, int start, double tau, double top, double cyclesPerLevel)
	{
		int length = (int)Math.Min(count - start, Math.Min(Math.Ceiling(AveragedStretch * tau), MaxTransform / 4));
		int hop = Math.Max(1, length / 2);
		int size = 1;
		while (size < 4L * length && size < MaxTransform)
		{
			size <<= 1;
		}
		var window = new double[length];
		double windowSum = 0.0;
		for (int k = 0; k < length; k++)
		{
			// a periodic Hann window, which with a half overlap gives every sample the same weight in all
			window[k] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * (k + 0.5) / length);
			windowSum += window[k];
		}
		int lastBin = size / 2;
		var power = new double[lastBin + 1];
		var re = new double[size];
		var im = new double[size];
		int stretches = 0;
		double means = 0.0;
		for (int end = count; end - length >= start; end -= hop)
		{
			int first = end - length;
			double sum = 0.0;
			for (int k = 0; k < length; k++)
			{
				float value = values[first + k];
				sum += float.IsFinite(value) ? value * window[k] : 0.0;
			}
			double mean = sum / windowSum;
			Array.Clear(re);
			Array.Clear(im);
			for (int k = 0; k < length; k++)
			{
				float value = values[first + k];
				re[k] = window[k] * ((float.IsFinite(value) ? value : 0.0) - mean);
			}
			Fft(re, im);
			for (int bin = 0; bin <= lastBin; bin++)
			{
				double amplitude = Math.Sqrt(re[bin] * re[bin] + im[bin] * im[bin]) / windowSum * 2.0;
				power[bin] += amplitude * amplitude;
			}
			means += mean;
			stretches++;
		}
		var spectrum = new float[SpectrumPoints];
		if (stretches == 0)
		{
			return spectrum;
		}
		double binsPerLevel = cyclesPerLevel * size;
		double half = top / (SpectrumPoints - 1) / 2.0;
		double Amplitude(int bin) => Math.Sqrt(power[bin] / stretches);
		spectrum[0] = (float)Math.Abs(means / stretches);
		for (int j = 1; j < SpectrumPoints; j++)
		{
			double level = top * j / (SpectrumPoints - 1);
			int first = Math.Max(0, (int)Math.Ceiling((level - half) * binsPerLevel));
			int last = Math.Min(lastBin, (int)Math.Floor((level + half) * binsPerLevel));
			double peak = 0.0;
			if (first <= last)
			{
				for (int bin = first; bin <= last; bin++)
				{
					peak = Math.Max(peak, Amplitude(bin));
				}
			}
			else
			{
				double at = Math.Min(lastBin, level * binsPerLevel);
				int below = Math.Min(lastBin - 1, (int)Math.Floor(at));
				double fraction = at - below;
				peak = Amplitude(below) * (1.0 - fraction) + Amplitude(below + 1) * fraction;
			}
			spectrum[j] = (float)peak;
		}
		return spectrum;
	}

	/// <summary>
	/// A curve smoothed by a Gaussian of <paramref name="width"/> points at half its maximum, from point <paramref name="first"/>
	/// on (the points before it are kept as they are and take no part); in power (the squares averaged, the root taken) when
	/// <paramref name="power"/>, as a spectrum is; at the ends the weights inside the curve alone count, and non-finite points
	/// take no part. A width under half a point leaves the curve as it is. Returns a new array; thread-free.
	/// </summary>
	/// <param name="curve">The curve.</param>
	/// <param name="first">The first point to smooth.</param>
	/// <param name="width">The full width at half maximum in points.</param>
	/// <param name="power">Whether to smooth the squares.</param>
	public static float[] Smoothed(float[] curve, int first, double width, bool power)
	{
		if (!(width >= 0.5) || curve.Length - first < 2)
		{
			return curve;
		}
		double sigma = width / (2.0 * Math.Sqrt(2.0 * Math.Log(2.0)));
		int radius = (int)Math.Min(curve.Length, Math.Ceiling(3.0 * sigma));
		var kernel = new double[radius + 1];
		for (int d = 0; d <= radius; d++)
		{
			kernel[d] = Math.Exp(-0.5 * d * d / (sigma * sigma));
		}
		var smoothed = (float[])curve.Clone();
		for (int i = first; i < curve.Length; i++)
		{
			double sum = 0.0, weights = 0.0;
			int from = Math.Max(first, i - radius), to = Math.Min(curve.Length - 1, i + radius);
			for (int j = from; j <= to; j++)
			{
				float value = curve[j];
				if (float.IsFinite(value))
				{
					double w = kernel[Math.Abs(i - j)];
					sum += w * (power ? (double)value * value : value);
					weights += w;
				}
			}
			smoothed[i] = weights > 0.0 ? (float)(power ? Math.Sqrt(sum / weights) : sum / weights) : float.NaN;
		}
		return smoothed;
	}

	/// <summary>The spectrum over the fading window of the last <see cref="SpectrumDepth"/> time constants (<see cref="SpectrumOf"/>).</summary>
	private static float[] FadingSpectrum(float[] values, int count, int start, double tau, double top, double cyclesPerLevel)
	{
		int n = (int)Math.Min(count - start, Math.Min(Math.Ceiling(SpectrumDepth * tau), MaxTransform));
		double topCycles = top * cyclesPerLevel;
		long wanted = Math.Max(n, (long)Math.Ceiling(2.0 * (SpectrumPoints - 1) / topCycles));
		int size = 1;
		while (size < wanted && size < MaxTransform)
		{
			size <<= 1;
		}
		var re = new double[size];
		var im = new double[size];
		// the weights, newest 1, and the weighted mean, which is taken out before the transform and shown at 0 alone: left in, its
		// peak spread into the bins beside 0, which count twice as a sine's do, and read as twice the constant
		double retention = Math.Exp(-1.0 / tau);
		double weight = 1.0;
		double weights = 0.0;
		double sum = 0.0;
		for (int k = n - 1; k >= 0; k--)
		{
			float value = values[count - n + k];
			re[k] = weight;
			sum += float.IsFinite(value) ? value * weight : 0.0;
			weights += weight;
			weight *= retention;
		}
		double mean = sum / weights;
		for (int k = 0; k < n; k++)
		{
			float value = values[count - n + k];
			re[k] *= (float.IsFinite(value) ? value : 0.0) - mean;
		}
		Fft(re, im);
		var spectrum = new float[SpectrumPoints];
		double binsPerLevel = cyclesPerLevel * size;
		int lastBin = size / 2;
		double Amplitude(int bin) => Math.Sqrt(re[bin] * re[bin] + im[bin] * im[bin]) / weights * 2.0;
		double half = top / (SpectrumPoints - 1) / 2.0;
		spectrum[0] = (float)Math.Abs(mean);
		for (int j = 1; j < SpectrumPoints; j++)
		{
			double level = top * j / (SpectrumPoints - 1);
			int first = Math.Max(0, (int)Math.Ceiling((level - half) * binsPerLevel));
			int last = Math.Min(lastBin, (int)Math.Floor((level + half) * binsPerLevel));
			double peak = 0.0;
			if (first <= last)
			{
				for (int bin = first; bin <= last; bin++)
				{
					peak = Math.Max(peak, Amplitude(bin));
				}
			}
			else
			{
				int nearest = Math.Min(lastBin, (int)Math.Round(level * binsPerLevel));
				peak = Amplitude(nearest);
			}
			spectrum[j] = (float)peak;
		}
		return spectrum;
	}

	/// <summary>An in-place iterative radix-2 Fourier transform, X_k = Σ x_n e^(−2πikn/N); the length must be a power of two.</summary>
	private static void Fft(double[] re, double[] im)
	{
		int n = re.Length;
		for (int i = 1, j = 0; i < n; i++)
		{
			int bit = n >> 1;
			for (; (j & bit) != 0; bit >>= 1)
			{
				j ^= bit;
			}
			j ^= bit;
			if (i < j)
			{
				(re[i], re[j]) = (re[j], re[i]);
				(im[i], im[j]) = (im[j], im[i]);
			}
		}
		for (int length = 2; length <= n; length <<= 1)
		{
			double angle = -2.0 * Math.PI / length;
			int halfLength = length / 2;
			for (int k = 0; k < halfLength; k++)
			{
				// the twiddle factor directly, once a stage and k, not by a running product, whose rounding grows with the length
				double wr = Math.Cos(angle * k);
				double wi = Math.Sin(angle * k);
				for (int i = 0; i < n; i += length)
				{
					int a = i + k;
					int b = a + halfLength;
					double tr = re[b] * wr - im[b] * wi;
					double ti = re[b] * wi + im[b] * wr;
					re[b] = re[a] - tr;
					im[b] = im[a] - ti;
					re[a] += tr;
					im[a] += ti;
				}
			}
		}
	}

	/// <summary>A spectrum's readout: "peak" and the frequency of the highest point at or above 1 (below it the constant part sits), placed between the points by a parabola through it and its neighbours; empty without one.</summary>
	private static string SpectrumReadout(in ProbeGraphData data, IFormatProvider culture)
	{
		if (data.Profile is not { Length: > 1 } spectrum || data.ProfileLength <= 0.0)
		{
			return "";
		}
		int best = -1;
		for (int j = 0; j < spectrum.Length; j++)
		{
			double level = data.ProfileLength * j / (spectrum.Length - 1);
			if (level >= 1.0 && float.IsFinite(spectrum[j]) && spectrum[j] > 0f && (best < 0 || spectrum[j] > spectrum[best]))
			{
				best = j;
			}
		}
		if (best < 0)
		{
			return "";
		}
		// between the points: the vertex of the parabola through the highest point and its neighbours, at most half a point off
		double offset = 0.0;
		if (best > 0 && best < spectrum.Length - 1)
		{
			double left = spectrum[best - 1], centre = spectrum[best], right = spectrum[best + 1];
			double curvature = left - 2.0 * centre + right;
			if (curvature < 0.0)
			{
				offset = Math.Clamp(0.5 * (left - right) / curvature, -0.5, 0.5);
			}
		}
		return "peak " + FormatTick(data.ProfileLength * (best + offset) / (spectrum.Length - 1), culture);
	}

	/// <summary>Short readout for the title strip: "max" of the profile or "=" the latest series value; empty when there is no valid value.</summary>
	private static string ReadoutText(bool isLine, in ProbeGraphData data, IFormatProvider culture)
	{
		if (isLine)
		{
			if (data.Profile is not { Length: > 0 } profile || !Extent(profile, 0, profile.Length - 1, out _, out float max))
			{
				return "";
			}
			return "max " + FormatTick(max, culture);
		}
		if (data.Values == null || data.Count <= 0)
		{
			return "";
		}
		float lastValue = data.Values[data.Count - 1];
		return float.IsFinite(lastValue) ? "= " + FormatTick(lastValue, culture) : "";
	}

	/// <summary>
	/// The points of a time series: sample i is placed at x = i + 1 (its step number); NaN and infinite samples
	/// are skipped. With more than two samples per pixel column each column gets a vertical min/max segment
	/// instead of individual points.
	/// </summary>
	private static Vector2[] SeriesPoints(float[]? values, int count, float plotX, float plotWidth, double xMin, double xMax, in ValueAxis axis)
	{
		if (values == null || count < 1)
		{
			return [];
		}
		int firstIndex = Math.Max(0, (int)Math.Floor(xMin) - 1);
		int lastIndex = Math.Min(count - 1, (int)Math.Ceiling(xMax));
		if (lastIndex < firstIndex)
		{
			return [];
		}
		var points = new List<Vector2>();
		int visibleCount = lastIndex - firstIndex + 1;
		int columns = (int)plotWidth;
		if (visibleCount <= columns * 2)
		{
			// every value gets its own point (value i belongs to step i + 1)
			double xScale = plotWidth / (xMax - xMin);
			for (int i = firstIndex; i <= lastIndex; i++)
			{
				float value = values[i];
				if (float.IsFinite(value))
				{
					points.Add(new Vector2((float)(plotX + (i + 1 - xMin) * xScale), axis.ToPixel(value)));
				}
			}
		}
		else
		{
			BinColumns(values, firstIndex, visibleCount, lastIndex, columns, plotX, axis, points);
		}
		return [.. points];
	}

	/// <summary>
	/// The points of a line profile stretched over the full plot width (first value at the left edge, last at
	/// the right edge), min/max binned per pixel column when dense. NaN and infinite values are skipped.
	/// </summary>
	private static Vector2[] ProfilePoints(float[]? profile, float plotX, float plotWidth, in ValueAxis axis)
	{
		if (profile == null || profile.Length < 1)
		{
			return [];
		}
		int count = profile.Length;
		var points = new List<Vector2>();
		int columns = (int)plotWidth;
		if (count <= columns * 2)
		{
			for (int i = 0; i < count; i++)
			{
				float value = profile[i];
				if (float.IsFinite(value))
				{
					double fraction = count > 1 ? i / (count - 1.0) : 0.0;
					points.Add(new Vector2((float)(plotX + fraction * plotWidth), axis.ToPixel(value)));
				}
			}
		}
		else
		{
			BinColumns(profile, 0, count, count - 1, columns, plotX, axis, points);
		}
		return [.. points];
	}

	/// <summary>
	/// An imaging detector's profile as a histogram's outline: a bar per bin of <paramref name="binSize"/> samples (every sample
	/// of a bin holds the bin's detections, the last bin shorter), each sample centred on its place along the line as
	/// <see cref="ProfilePoints"/> places it, so a bar spans its samples' half-way points; the outline rises from
	/// <paramref name="baseline"/> at the first bar's left edge, steps from bar to bar and falls back at the last bar's right edge.
	/// </summary>
	private static Vector2[] HistogramOfProfile(float[]? profile, int binSize, float plotX, float plotWidth, float baseline, in ValueAxis axis)
	{
		if (profile == null || profile.Length < 1)
		{
			return [];
		}
		int count = profile.Length;
		binSize = Math.Max(1, binSize);
		var bars = new List<(float Left, float Right, float Top)>();
		float Edge(double sample) => count > 1 ? (float)(plotX + Math.Clamp(sample / (count - 1.0), 0.0, 1.0) * plotWidth) : plotX + (sample <= 0.0 ? 0f : plotWidth);
		for (int first = 0; first < count; first += binSize)
		{
			int last = Math.Min(count, first + binSize) - 1;
			float value = profile[first];
			if (float.IsFinite(value))
			{
				bars.Add((Edge(first - 0.5), Edge(last + 0.5), axis.ToPixel(value)));
			}
		}
		return Outline(bars, baseline);
	}

	/// <summary>
	/// A counting detector's series as a histogram's outline: a bar per step (sample i belongs to step i + 1, as in
	/// <see cref="SeriesPoints"/>), from half a step before it to half a step after; with more steps than half the pixel
	/// columns, a bar per two columns as high as the most detections of a step within them (the height a bar per step would
	/// reach there). The bars are a pixel apart (<see cref="Outline"/>).
	/// </summary>
	private static Vector2[] HistogramOfSeries(float[]? values, int count, float plotX, float plotWidth, double xMin, double xMax, float baseline, in ValueAxis axis)
	{
		if (values == null || count < 1 || xMax <= xMin)
		{
			return [];
		}
		int firstIndex = Math.Max(0, (int)Math.Floor(xMin) - 1);
		int lastIndex = Math.Min(count - 1, (int)Math.Ceiling(xMax));
		if (lastIndex < firstIndex)
		{
			return [];
		}
		double xScale = plotWidth / (xMax - xMin);
		float X(double step) => (float)Math.Clamp(plotX + (step - xMin) * xScale, plotX, plotX + plotWidth);
		var bars = new List<(float Left, float Right, float Top)>();
		// a bar per step while each is two pixels wide or more (a pixel of it and the gap), else a bar per two pixel columns
		int columns = Math.Max(1, (int)plotWidth / 2);
		if (lastIndex - firstIndex + 1 <= columns)
		{
			for (int i = firstIndex; i <= lastIndex; i++)
			{
				if (float.IsFinite(values[i]))
				{
					bars.Add((X(i + 0.5), X(i + 1.5), axis.ToPixel(values[i])));
				}
			}
		}
		else
		{
			// one bar per pixel column: the steps whose centres fall in it, their highest count
			double stepsPerColumn = (xMax - xMin) / columns;
			for (int column = 0; column < columns; column++)
			{
				double from = xMin + column * stepsPerColumn, to = from + stepsPerColumn;
				int a = Math.Max(firstIndex, (int)Math.Ceiling(from) - 1), b = Math.Min(lastIndex, (int)Math.Ceiling(to) - 2);
				float top = float.NaN;
				for (int i = a; i <= b; i++)
				{
					if (float.IsFinite(values[i]) && !(values[i] <= top))
					{
						top = values[i];
					}
				}
				if (float.IsFinite(top))
				{
					bars.Add((plotX + 2 * column, plotX + 2 * column + 2, axis.ToPixel(top)));
				}
			}
		}
		return Outline(bars, baseline);
	}

	/// <summary>The space between two bars of a histogram, in pixels.</summary>
	public const float BarGap = 1f;

	/// <summary>
	/// The outline of bars left to right: up from <paramref name="baseline"/> at the first bar's left edge, along each bar's top,
	/// down to the baseline where a gap separates two bars and back up at the next, and down at the last bar's right edge.
	/// </summary>
	private static Vector2[] Outline(List<(float Left, float Right, float Top)> bars, float baseline)
	{
		var points = new List<Vector2>(bars.Count * 4);
		for (int i = 0; i < bars.Count; i++)
		{
			(float left, float right, float top) = bars[i];
			// a pixel's gap after every bar two pixels wide or more (2026-12-01, Jeroen's request: separate pillars), so no two bars
			// meet, the edges on whole pixels so the gaps come out clean; a narrower bar would vanish, and keeps its width
			if (MathF.Round(right) - MathF.Round(left) >= 2f)
			{
				left = MathF.Round(left);
				right = MathF.Round(right) - BarGap;
				bars[i] = (left, right, top);
			}
			bool joined = i > 0 && Math.Abs(bars[i - 1].Right - left) < 0.01f;
			if (!joined)
			{
				if (i > 0)
				{
					points.Add(new Vector2(bars[i - 1].Right, baseline));
				}
				points.Add(new Vector2(left, baseline));
			}
			points.Add(new Vector2(left, top));
			points.Add(new Vector2(right, top));
		}
		if (bars.Count > 0)
		{
			points.Add(new Vector2(bars[^1].Right, baseline));
		}
		return [.. points];
	}

	/// <summary>
	/// Reduces values[first..] to one vertical min/max segment per pixel column: column c covers the values
	/// from first + c × visible / columns on; the long arithmetic keeps c × visible inside the range for
	/// long runs. Columns without a finite value are skipped.
	/// </summary>
	private static void BinColumns(float[] values, int first, int visible, int last, int columns, float plotX, in ValueAxis axis, List<Vector2> points)
	{
		for (int column = 0; column < columns; column++)
		{
			int binStart = first + (int)((long)column * visible / columns);
			int binEnd = first + (int)((long)(column + 1) * visible / columns) - 1;
			if (binEnd < binStart)
			{
				binEnd = binStart;
			}
			if (Extent(values, binStart, Math.Min(binEnd, last), out float binMin, out float binMax))
			{
				float px = plotX + column + 0.5f;
				points.Add(new Vector2(px, axis.ToPixel(binMin)));
				points.Add(new Vector2(px, axis.ToPixel(binMax)));
			}
		}
	}
}
