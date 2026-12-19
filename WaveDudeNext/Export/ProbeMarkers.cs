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

using WaveDudeNext.Model;

namespace WaveDudeNext.Export;

/// <summary>
/// The probe markers of an exported frame, in the author's style (his <c>ProbeOverlay.DrawMarkerPixels</c>):
/// a cross at a probe point, two crosses and the connecting line for a line probe (for a correlation detector longer
/// crosses and a faint two-headed arrow in place of the line, 2026-12-07), each stroke drawn twice,
/// black with a radius of 2 under white with a radius of 1, arms of max(6, height / 120) pixels. The
/// labels ("1", or "1A" and "1B") need a font and are drawn by the application (<c>ProbeGraphPainter</c>)
/// at the position <see cref="LabelOrigin(int, int, int, Probe)"/> gives, bold Segoe UI at <see cref="FontSize"/> pixels with a
/// drop shadow. Any thread.
/// </summary>
public static class ProbeMarkers
{
	private const int Black = unchecked((int)0xFF000000);
	private const int White = unchecked((int)0xFFFFFFFF);

	/// <summary>Arm length of a cross for a frame height, in pixels.</summary>
	public static int ArmLength(int height) => Math.Max(6, height / 120);

	/// <summary>Label height for a frame height, in pixels.</summary>
	public static float FontSize(int height) => Math.Max(12f, height / 60f);

	/// <summary>
	/// Arm length of a probe's crosses for a frame height, in pixels: <see cref="ArmLength(int)"/>, half again as long for a
	/// correlation detector's two points (2026-12-07, Jeroen's request, as the preview draws them larger).
	/// </summary>
	public static int ArmLength(int height, Probe probe) => probe.IsCorrelation ? ArmLength(height) * 3 / 2 : ArmLength(height);

	/// <summary>Opacity of a correlation detector's arrow, as in the preview.</summary>
	public const float CorrelationArrowOpacity = 0.35f;

	/// <summary>Top-left corner of the label of the cross at (<paramref name="x"/>, <paramref name="y"/>): above and to the right, as the author placed it.</summary>
	public static (int X, int Y) LabelOrigin(int x, int y, int height) => LabelOrigin(x, y, height, ArmLength(height));

	/// <summary>Top-left corner of the label of <paramref name="probe"/>'s cross at (<paramref name="x"/>, <paramref name="y"/>), clear of its arms (<see cref="ArmLength(int, Probe)"/>).</summary>
	public static (int X, int Y) LabelOrigin(int x, int y, int height, Probe probe) => LabelOrigin(x, y, height, ArmLength(height, probe));

	private static (int X, int Y) LabelOrigin(int x, int y, int height, int arm) =>
		(x + arm + 2, y - arm - (int)Math.Round(FontSize(height) * 1.4f));

	/// <summary>Draws the strokes of one probe's marker into a packed BGRA32 frame.</summary>
	/// <param name="pixels">The frame, width × height, modified in place.</param>
	/// <param name="width">Frame width in pixels.</param>
	/// <param name="height">Frame height in pixels.</param>
	/// <param name="probe">The probe; its positions are canvas pixels, the frame's.</param>
	public static void DrawStrokes(Span<int> pixels, int width, int height, Probe probe)
	{
		int arm = ArmLength(height, probe);
		bool line = probe.Kind == ProbeKind.Line;
		bool arrow = line && probe.IsCorrelation;
		if (arrow)
		{
			CorrelationArrow(pixels, width, height, probe, arm);
		}
		for (int pass = 0; pass <= 1; pass++)
		{
			int color = pass == 0 ? Black : White;
			int radius = pass == 0 ? 2 : 1;
			if (line && !arrow)
			{
				ThickLine(pixels, width, height, probe.AX, probe.AY, probe.BX, probe.BY, color, radius);
			}
			Cross(pixels, width, height, probe.AX, probe.AY, arm, color, radius);
			if (line)
			{
				Cross(pixels, width, height, probe.BX, probe.BY, arm, color, radius);
			}
		}
	}

	/// <summary>The label text of a probe end: the 1-based number, with "A"/"B" for a line probe's ends.</summary>
	public static string Label(int number, bool line, bool endB) => line ? number + (endB ? "B" : "A") : number.ToString(System.Globalization.CultureInfo.InvariantCulture);

	/// <summary>
	/// A correlation detector's two points joined by a faint two-headed arrow (2026-12-07, Jeroen's request, as in the
	/// preview): a white line of 1 px over a black one of 3 px, blended at <see cref="CorrelationArrowOpacity"/> once per
	/// pixel, stopping short of the crosses by their arm and a gap; left out where the points nearly touch.
	/// </summary>
	private static void CorrelationArrow(Span<int> pixels, int width, int height, Probe probe, int arm)
	{
		double dx = probe.BX - probe.AX;
		double dy = probe.BY - probe.AY;
		double length = Math.Sqrt(dx * dx + dy * dy);
		double gap = arm + Math.Max(4, arm / 2);
		double head = Math.Max(6, arm * 2 / 3);
		if (length < 2 * gap + 2 * head)
		{
			return;
		}
		double ux = dx / length;
		double uy = dy / length;
		double sx = probe.AX + ux * gap;
		double sy = probe.AY + uy * gap;
		double ex = probe.BX - ux * gap;
		double ey = probe.BY - uy * gap;
		double wing = head * 0.6;
		(double X0, double Y0, double X1, double Y1)[] strokes =
		[
			(sx, sy, ex, ey),
			(sx, sy, sx + ux * head - uy * wing, sy + uy * head + ux * wing),
			(sx, sy, sx + ux * head + uy * wing, sy + uy * head - ux * wing),
			(ex, ey, ex - ux * head - uy * wing, ey - uy * head + ux * wing),
			(ex, ey, ex - ux * head + uy * wing, ey - uy * head - ux * wing),
		];
		// each pixel once, the halo's first, so overlapping strokes do not build the blend up
		var halo = new HashSet<int>();
		var core = new HashSet<int>();
		foreach ((double x0, double y0, double x1, double y1) in strokes)
		{
			Stamp(halo, width, height, x0, y0, x1, y1, 1);
			Stamp(core, width, height, x0, y0, x1, y1, 0);
		}
		halo.ExceptWith(core);
		foreach (int i in halo)
		{
			pixels[i] = Blend(pixels[i], Black, CorrelationArrowOpacity);
		}
		foreach (int i in core)
		{
			pixels[i] = Blend(pixels[i], White, CorrelationArrowOpacity);
		}
	}

	/// <summary>The pixels of a line of (2 × <paramref name="radius"/> + 1) pixels' thickness, clipped to the frame.</summary>
	private static void Stamp(HashSet<int> into, int width, int height, double x0, double y0, double x1, double y1, int radius)
	{
		int steps = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
		for (int i = 0; i <= steps; i++)
		{
			double t = steps == 0 ? 0 : (double)i / steps;
			int x = (int)Math.Round(x0 + (x1 - x0) * t);
			int y = (int)Math.Round(y0 + (y1 - y0) * t);
			for (int yy = Math.Max(0, y - radius); yy <= Math.Min(height - 1, y + radius); yy++)
			{
				for (int xx = Math.Max(0, x - radius); xx <= Math.Min(width - 1, x + radius); xx++)
				{
					into.Add(yy * width + xx);
				}
			}
		}
	}

	/// <summary><paramref name="over"/> laid over an opaque BGRA32 pixel at <paramref name="alpha"/>.</summary>
	private static int Blend(int under, int over, float alpha)
	{
		int Channel(int shift) => (int)MathF.Round(((under >> shift) & 0xFF) + ((((over >> shift) & 0xFF) - ((under >> shift) & 0xFF)) * alpha));
		return (int)(0xFF000000u | (uint)(Channel(16) << 16) | (uint)(Channel(8) << 8) | (uint)Channel(0));
	}

	private static void Cross(Span<int> pixels, int width, int height, int x, int y, int arm, int color, int radius)
	{
		ThickLine(pixels, width, height, x - arm, y, x + arm, y, color, radius);
		ThickLine(pixels, width, height, x, y - arm, x, y + arm, color, radius);
	}

	/// <summary>A line of (2 × <paramref name="radius"/> + 1) pixels' thickness, stamped point by point, clipped to the frame.</summary>
	public static void ThickLine(Span<int> pixels, int width, int height, int x0, int y0, int x1, int y1, int color, int radius)
	{
		int dx = Math.Abs(x1 - x0);
		int dy = Math.Abs(y1 - y0);
		int steps = Math.Max(dx, dy);
		for (int i = 0; i <= steps; i++)
		{
			int x = steps == 0 ? x0 : x0 + (int)Math.Round((x1 - x0) * (double)i / steps);
			int y = steps == 0 ? y0 : y0 + (int)Math.Round((y1 - y0) * (double)i / steps);
			for (int yy = Math.Max(0, y - radius); yy <= Math.Min(height - 1, y + radius); yy++)
			{
				for (int xx = Math.Max(0, x - radius); xx <= Math.Min(width - 1, x + radius); xx++)
				{
					pixels[yy * width + xx] = color;
				}
			}
		}
	}
}
