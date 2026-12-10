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
/// Per-pixel simulation input derived from a scene image: squared wave speed (<see cref="C2"/>,
/// <c>(1 / refractive index)^2</c>; the time step is 1), damping factor (<see cref="D"/>, the factor on the
/// velocity: 1 = no damping, 0 = the wave is stopped) and the positions / levels of image-defined sources
/// (the value of the green channel sets the frequency).
/// The rules are those of the Python classes <c>StaticImageScene</c>, <c>StaticRefractiveIndex</c> and
/// <c>StaticDampening</c>: red channel = refractive index * 100 (clamped to 1..10 as in Wave Dude 2D, whose help says
/// values below 100 are set to 100; the Python clamped at 0.9, 2026-10-18; red 0 is a mirror, see
/// <see cref="MirrorRefractiveIndex"/>), green = every pixel
/// above 0 is a sinusoidal source whose level is the green value, blue = damping strength (0 = none,
/// 255 = full; stored as <c>D = 1 - blue / 255</c>), damping edge = a border of the given thickness with
/// damping factor <c>sqrt(i / thickness)</c> at i pixels from the edge.
/// Created by the run on its worker from the decoded scene pixels (<see cref="FromBgra"/>) or
/// <see cref="Empty"/> and then copied into the padded grids of <see cref="WaveSimulator"/> /
/// <see cref="GpuWaveSimulator"/>. The arrays are row-major (<c>y * Width + x</c>) without padding and are
/// not modified after construction, so any thread may read them. The grid may be larger than the canvas: a
/// negative damping edge puts the absorbing band in a rim of <see cref="Rim"/> cells outside the canvas, which the
/// engines simulate and never show (2026-10-19, the user's request: waves leave the picture, no visible margin);
/// the canvas then starts at (<see cref="Rim"/>, <see cref="Rim"/>) of the grid, the rim continues the canvas's
/// edge cells, and <see cref="OpenEdges"/> says whether the ring beyond the grid absorbs or reflects.
/// </summary>
public sealed class SceneData
{
	/// <summary>
	/// The refractive index of a scene pixel with a red value of 0: Jeroen's rule from Wave Dude 2D V0.30 (2026-10-18). Such a
	/// pixel is a mirror, a wall no wave gets through (a source placed inside one crawls); a closed outline of them is a
	/// cavity that keeps a wave for ever. Red values below 90 were never usable, so nothing else changes.
	/// </summary>
	public const double MirrorRefractiveIndex = 1000.0;

	private SceneData(int w, int h, int rim, bool openEdges, float[] c2, float[] d, int[] srcX, int[] srcY, byte[] srcLevel, float[]? chi2, float[]? chi3, DispersionCells? dispersion = null,
		GainCells? gain = null, bool perfectlyMatched = false)
	{
		PerfectlyMatched = perfectlyMatched;
		Lorentz = dispersion?.Strength;
		DispersionCode = dispersion?.Code;
		DispersionLines = dispersion?.Lines ?? [];
		GainCode = gain?.Code;
		GainMedia = gain?.Media ?? [];
		GainSeed = gain?.Seed ?? 0U;
		Width = w;
		Height = h;
		Rim = rim;
		OpenEdges = openEdges;
		C2 = c2;
		D = d;
		SourceX = srcX;
		SourceY = srcY;
		SourceLevel = srcLevel;
		Chi2 = chi2;
		Chi3 = chi3;
	}

	/// <summary>
	/// The χ⁽²⁾ coefficient per cell of the grid (row-major like <see cref="C2"/>), or null for a linear scene: the
	/// nonlinear parts' polarisation χ·u² added to n²·u (2026-11-18).
	/// </summary>
	public float[]? Chi2 { get; }

	/// <summary>The χ⁽³⁾ coefficient per cell (polarisation χ·u³), or null; see <see cref="Chi2"/>.</summary>
	public float[]? Chi3 { get; }

	/// <summary>Whether the scene has nonlinear cells, for which every engine compiles or takes its nonlinear step.</summary>
	public bool IsNonlinear => Chi2 != null || Chi3 != null;

	/// <summary>
	/// The Lorentz strength Δε of each cell of the grid (row-major like <see cref="C2"/>; 2026-11-30), 0 for a cell without
	/// dispersion, or null for a scene without a dispersive part. A dispersive cell's <see cref="C2"/> is 1/ε∞, the
	/// instantaneous part of its permittivity, and the engines add the polarisation P of P″ + γP′ + ω₀²P = Δε·ω₀²·u, ω₀ and γ
	/// being its line's (<see cref="DispersionCode"/>, <see cref="DispersionLines"/>), to ε∞·u (<see cref="DispersiveMaterial"/>).
	/// </summary>
	public float[]? Lorentz { get; }

	/// <summary>The line of each cell of the grid (row-major like <see cref="C2"/>; 2026-12-03): 0 for none, k for <see cref="DispersionLines"/>[k − 1]; null with <see cref="Lorentz"/>.</summary>
	public byte[]? DispersionCode { get; }

	/// <summary>The lines <see cref="DispersionCode"/> names (2026-12-03, a line per dispersive part): the resonance ω₀ and the damping γ in radians per step; empty without them.</summary>
	public (double Resonance, double Damping)[] DispersionLines { get; }

	/// <summary>Whether the scene has dispersive cells, for which every engine keeps the polarisation and the GPU engines compile their dispersive step.</summary>
	public bool IsDispersive => Lorentz != null;

	/// <summary>
	/// The gain medium of each cell of the grid (row-major like <see cref="C2"/>; 2026-11-30): 0 for none, k for
	/// <see cref="GainMedia"/>[k − 1]; null for a scene without a gain part. The engines keep a gain polarisation and an inversion
	/// in each such cell (<see cref="GainMaterial"/>).
	/// </summary>
	public byte[]? GainCode { get; }

	/// <summary>The gain media <see cref="GainCode"/> names, at most 255; empty without them.</summary>
	public GainMaterial[] GainMedia { get; }

	/// <summary>The seed of the gain media's spontaneous emission, derived from the project's seed (<see cref="Runs.RunSpec.GainSeed"/>); 0 without them.</summary>
	public uint GainSeed { get; }

	/// <summary>Whether the scene has gain cells, for which every engine keeps their state and the GPU engines compile their gain step.</summary>
	public bool IsGain => GainCode != null;

	/// <summary>The dispersive cells' strengths, their lines' numbers and the lines, carried together into the constructor.</summary>
	private sealed record DispersionCells(float[] Strength, byte[] Code, (double Resonance, double Damping)[] Lines);

	/// <summary>A gain map, its media and its seed, carried together into the constructor.</summary>
	private sealed record GainCells(byte[] Code, GainMaterial[] Media, uint Seed);

	/// <summary>Cells of the grid beyond each side of the canvas (a damping edge outside the canvas); 0 when the grid is the canvas.</summary>
	public int Rim { get; }

	/// <summary>Whether the ring beyond the grid lets a wave leave (Mur's first-order condition) rather than reflecting it.</summary>
	public bool OpenEdges { get; }

	/// <summary>
	/// Whether the rim is a perfectly matched layer (<see cref="PerfectlyMatchedLayer"/>, 2026-12-06) rather than a damped band: then
	/// <see cref="Rim"/> is at least 1, <see cref="D"/> is not lowered in it, and the ring beyond is a wall.
	/// </summary>
	public bool PerfectlyMatched { get; }

	/// <summary>Width of the canvas in cells: <see cref="Width"/> less the rim on both sides.</summary>
	public int CanvasWidth => Width - 2 * Rim;

	/// <summary>Height of the canvas in cells.</summary>
	public int CanvasHeight => Height - 2 * Rim;

	/// <summary>Number of image-defined source pixels (length of <see cref="SourceX"/>, <see cref="SourceY"/> and <see cref="SourceLevel"/>).</summary>
	public int SourceCount => SourceX.Length;

	/// <summary>
	/// Decodes 32-bit BGRA pixels (byte order B, G, R, A per pixel, rows <paramref name="strideBytes"/> apart)
	/// into per-pixel squared speed and damping factor and, when <paramref name="useSources"/> is set, collects
	/// every pixel with green &gt; 0 as a source whose level is that green value, in row-major order. Finally
	/// fades the damping in a border of <paramref name="dampingEdge"/> pixels (see <see cref="ApplyBorder"/>).
	/// </summary>
	/// <param name="bgra">Pixel bytes; at least <paramref name="height"/> rows of <paramref name="strideBytes"/>.</param>
	/// <param name="width">Canvas width in pixels.</param>
	/// <param name="height">Canvas height in pixels.</param>
	/// <param name="strideBytes">Bytes per row (at least 4 × <paramref name="width"/>).</param>
	/// <param name="useSources">Collect green pixels as sources; otherwise the source arrays are empty.</param>
	/// <param name="dampingEdge">Thickness of the absorbing border in pixels: positive inside the canvas, negative outside it (the rim), 0 for none.</param>
	/// <param name="openEdges">Whether the ring beyond the grid absorbs a wave rather than reflecting it.</param>
	/// <param name="chi2">The χ⁽²⁾ coefficient per canvas pixel (row-major, <paramref name="width"/> × <paramref name="height"/>), or null; copied.</param>
	/// <param name="chi3">The χ⁽³⁾ coefficient per canvas pixel, or null; copied.</param>
	/// <param name="dispersion">The dispersive material of each canvas pixel, 0 for none and k for <paramref name="materials"/>[k − 1], or null (see <see cref="ApplyDispersion"/>).</param>
	/// <param name="materials">The materials <paramref name="dispersion"/> names.</param>
	/// <param name="frequencyScale">The simulation's frequency scale, which places the lines (<see cref="DispersiveMaterial.Line"/>).</param>
	/// <param name="gain">The gain medium of each canvas pixel, 0 for none and k for <paramref name="gainMedia"/>[k − 1], or null (see <see cref="GainCode"/>); copied, a mirror pixel's cleared.</param>
	/// <param name="gainMedia">The media <paramref name="gain"/> names.</param>
	/// <param name="gainSeed">The seed of the media's spontaneous emission (<see cref="GainSeed"/>).</param>
	/// <param name="perfectlyMatched">Whether the damping edge's thickness is a perfectly matched layer outside the canvas (<see cref="PerfectlyMatched"/>).</param>
	public static SceneData FromBgra(ReadOnlySpan<byte> bgra, int width, int height, int strideBytes, bool useSources, int dampingEdge, bool openEdges = false, float[]? chi2 = null, float[]? chi3 = null,
		byte[]? dispersion = null, DispersiveMaterial[]? materials = null, double frequencyScale = 2.0, byte[]? gain = null, GainMaterial[]? gainMedia = null, uint gainSeed = 0U, bool perfectlyMatched = false)
	{
		float[] c2 = new float[width * height];
		float[] d = new float[width * height];
		var sourceX = new List<int>();
		var sourceY = new List<int>();
		var sourceLevel = new List<byte>();
		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<byte> row = bgra.Slice(y * strideBytes, width * 4);
			for (int x = 0; x < width; x++)
			{
				int offset = x * 4;
				int blue = row[offset];
				int green = row[offset + 1];
				int red = row[offset + 2];
				double refractiveIndex = red == 0 ? MirrorRefractiveIndex : Math.Clamp(red / 100.0, 1.0, 10.0);
				double speed = 1.0 / refractiveIndex;
				int index = y * width + x;
				c2[index] = (float)(speed * speed);
				d[index] = (float)(1.0 - blue / 255.0);
				if (useSources && green > 0)
				{
					sourceX.Add(x);
					sourceY.Add(y);
					sourceLevel.Add((byte)green);
				}
			}
		}
		bool nonlinear = chi2 != null || chi3 != null;
		float[]? ownChi2 = nonlinear ? (float[]?)chi2?.Clone() ?? new float[width * height] : null;
		float[]? ownChi3 = nonlinear ? (float[]?)chi3?.Clone() ?? new float[width * height] : null;
		DispersionCells? dispersionCells = dispersion != null && materials is { Length: > 0 } ? ApplyDispersion(bgra, width, height, strideBytes, c2, dispersion, materials, frequencyScale) : null;
		GainCells? gainCells = gain != null && gainMedia is { Length: > 0 } ? ApplyGain(bgra, width, height, strideBytes, gain, gainMedia, gainSeed) : null;
		return WithRim(width, height, dampingEdge, openEdges, c2, d, sourceX.ToArray(), sourceY.ToArray(), sourceLevel.ToArray(), ownChi2, ownChi3, dispersionCells, gainCells, perfectlyMatched);
	}

	/// <summary>
	/// The gain cells of the canvas (2026-11-30): the painted map copied, a code beyond the media or on a mirror pixel (red 0) made
	/// 0, and the media whose coupling is 0 (a gain of 1) dropped from the cells too, so an engine has work only where a medium
	/// amplifies. Null when no cell is left.
	/// </summary>
	private static GainCells? ApplyGain(ReadOnlySpan<byte> bgra, int width, int height, int strideBytes, byte[] gain, GainMaterial[] media, uint seed)
	{
		byte[] code = new byte[width * height];
		bool any = false;
		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<byte> row = bgra.Slice(y * strideBytes, width * 4);
			for (int x = 0; x < width; x++)
			{
				int index = y * width + x;
				int medium = gain[index];
				if (medium == 0 || medium > media.Length || row[x * 4 + 2] == 0 || !media[medium - 1].IsActive)
				{
					continue;
				}
				code[index] = (byte)medium;
				any = true;
			}
		}
		return any ? new GainCells(code, media, seed) : null;
	}

	/// <summary>
	/// The Lorentz strength and the line of every canvas pixel a dispersive part marked, with its c² made 1/ε∞ (2026-11-30; a
	/// line per material since 2026-12-03): the pixel's red is its index n at the material's reference level, as painted, and the
	/// pixel gets the material's dispersion in the measure its permittivity is the glass's, w = (n² − 1)/(n₁² − 1) clamped to 0..1
	/// (n₁ the material's index there): Δε = w·Δε₁ and ε∞ = n² − Δε·f₁ (<see cref="DispersiveMaterial.Fit"/>, f₁ the line's real
	/// factor at the reference level, 0 at an anomalous line's centre), so the body is the material, an edge pixel or the
	/// coating's band, whose index lies between the glass's and the medium's, a mix of glass and vacuum, and ε∞ stays at 1 or
	/// more wherever the material's own does. A mirror pixel (red 0) has none, nor a material without a line. Null when no pixel has any.
	/// </summary>
	private static DispersionCells? ApplyDispersion(ReadOnlySpan<byte> bgra, int width, int height, int strideBytes, float[] c2, byte[] dispersion, DispersiveMaterial[] materials, double frequencyScale)
	{
		var fits = new (double Strength, double Reference, double Glass)[materials.Length];
		var lines = new (double Resonance, double Damping)[materials.Length];
		for (int m = 0; m < materials.Length; m++)
		{
			(_, double strength, double reference) = materials[m].Fit(frequencyScale);
			(double, double)? line = materials[m].Line(frequencyScale);
			lines[m] = line ?? (0.0, 0.0);
			fits[m] = (line != null ? strength : 0.0, reference, materials[m].Index * materials[m].Index - 1.0);
		}
		float[] lorentz = new float[width * height];
		byte[] codes = new byte[width * height];
		bool any = false;
		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<byte> row = bgra.Slice(y * strideBytes, width * 4);
			for (int x = 0; x < width; x++)
			{
				int index = y * width + x;
				int code = dispersion[index];
				int red = row[x * 4 + 2];
				if (code == 0 || code > materials.Length || red == 0)
				{
					continue;
				}
				(double strength, double reference, double glass) = fits[code - 1];
				double n = Math.Clamp(red / 100.0, 1.0, 10.0);
				double share = glass > 0.0 ? Math.Clamp((n * n - 1.0) / glass, 0.0, 1.0) : 0.0;
				double cellStrength = share * strength;
				if (cellStrength <= 0.0)
				{
					continue;
				}
				double infinity = Math.Max(1.0, n * n - cellStrength * reference);
				c2[index] = (float)(1.0 / infinity);
				lorentz[index] = (float)cellStrength;
				codes[index] = (byte)code;
				any = true;
			}
		}
		return any ? new DispersionCells(lorentz, codes, lines) : null;
	}

	/// <summary>
	/// The scene as the engines take it: for a damping edge inside the canvas the canvas itself with the band applied; for one
	/// outside it a grid grown by that many cells on each side, the rim continuing the canvas's edge cells, with the band in
	/// the rim, and the sources moved into grid coordinates. For a perfectly matched layer the grid grows by the edge's
	/// thickness whatever its sign and no band is applied: the layer is the engines' (<see cref="PerfectlyMatchedLayer"/>).
	/// </summary>
	private static SceneData WithRim(int width, int height, int dampingEdge, bool openEdges, float[] c2, float[] d, int[] sourceX, int[] sourceY, byte[] sourceLevel, float[]? chi2 = null, float[]? chi3 = null,
		DispersionCells? dispersion = null, GainCells? gain = null, bool perfectlyMatched = false)
	{
		int rim = PerfectlyMatchedLayer.RimOf(dampingEdge, perfectlyMatched);
		// a perfectly matched layer of no thickness is the wall behind it
		perfectlyMatched &= rim > 0;
		if (rim == 0)
		{
			ApplyBorder(d, width, height, dampingEdge);
			return new SceneData(width, height, 0, openEdges, c2, d, sourceX, sourceY, sourceLevel, chi2, chi3, dispersion, gain);
		}
		int gridWidth = width + 2 * rim;
		int gridHeight = height + 2 * rim;
		float[] gridC2 = Grow(c2, width, height, rim);
		float[] gridD = Grow(d, width, height, rim);
		if (!perfectlyMatched)
		{
			ApplyRim(gridD, gridWidth, gridHeight, rim);
		}
		for (int i = 0; i < sourceX.Length; i++)
		{
			sourceX[i] += rim;
			sourceY[i] += rim;
		}
		// the rim continues the canvas's edge cells, a crystal at the edge included, as it does the index
		return new SceneData(gridWidth, gridHeight, rim, openEdges, gridC2, gridD, sourceX, sourceY, sourceLevel,
			chi2 != null ? Grow(chi2, width, height, rim) : null, chi3 != null ? Grow(chi3, width, height, rim) : null,
			dispersion != null ? dispersion with { Strength = Grow(dispersion.Strength, width, height, rim), Code = Grow(dispersion.Code, width, height, rim) } : null,
			gain != null ? gain with { Code = Grow(gain.Code, width, height, rim) } : null, perfectlyMatched);
	}

	/// <summary>A <paramref name="w"/> × <paramref name="h"/> array embedded in one grown by <paramref name="rim"/> cells on each side, the rim repeating the nearest edge cell.</summary>
	private static T[] Grow<T>(T[] values, int w, int h, int rim)
	{
		int gw = w + 2 * rim;
		int gh = h + 2 * rim;
		var grid = new T[gw * gh];
		for (int gy = 0; gy < gh; gy++)
		{
			int y = Math.Clamp(gy - rim, 0, h - 1);
			for (int gx = 0; gx < gw; gx++)
			{
				int x = Math.Clamp(gx - rim, 0, w - 1);
				grid[gy * gw + gx] = values[y * w + x];
			}
		}
		return grid;
	}

	/// <summary>
	/// Creates a uniform, user defined <paramref name="w"/> x <paramref name="h"/> scene without sources: the
	/// speed is derived from <paramref name="refractiveIndex"/> (clamped to 1..10) and the damping
	/// factor is 1 (none) everywhere except in the <paramref name="dampingEdge"/> border.
	/// </summary>
	/// <param name="w">Canvas width in pixels.</param>
	/// <param name="h">Canvas height in pixels.</param>
	/// <param name="dampingEdge">Thickness of the absorbing border in pixels: positive inside the canvas, negative outside it (the rim), 0 for none.</param>
	/// <param name="refractiveIndex">Background refractive index (1.0 by default, the same rule as a scene image's red channel: index = red / 100).</param>
	/// <param name="openEdges">Whether the ring beyond the grid absorbs a wave rather than reflecting it.</param>
	/// <param name="perfectlyMatched">Whether the damping edge's thickness is a perfectly matched layer outside the canvas (<see cref="PerfectlyMatched"/>).</param>
	public static SceneData Empty(int w, int h, int dampingEdge, double refractiveIndex = 1.0, bool openEdges = false, bool perfectlyMatched = false)
	{
		float speed = (float)(1.0 / Math.Clamp(refractiveIndex, 1.0, 10.0));
		float[] c2 = new float[w * h];
		float[] d = new float[w * h];
		Array.Fill(c2, speed * speed);
		Array.Fill(d, 1f);
		return WithRim(w, h, dampingEdge, openEdges, c2, d, [], [], [], perfectlyMatched: perfectlyMatched);
	}

	/// <summary>
	/// Counts the pixels with green &gt; 0, i.e. the number of sources <see cref="FromBgra"/> would collect.
	/// Used on the UI thread before a run to warn when image sources are enabled but the image contains none.
	/// </summary>
	/// <param name="bgra">Pixel bytes as for <see cref="FromBgra"/>.</param>
	/// <param name="width">Canvas width in pixels.</param>
	/// <param name="height">Canvas height in pixels.</param>
	/// <param name="strideBytes">Bytes per row.</param>
	public static int CountSources(ReadOnlySpan<byte> bgra, int width, int height, int strideBytes)
	{
		int count = 0;
		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<byte> row = bgra.Slice(y * strideBytes, width * 4);
			for (int x = 0; x < width; x++)
			{
				if (row[x * 4 + 1] > 0)
				{
					count++;
				}
			}
		}
		return count;
	}

	/// <summary>
	/// The damping of a rim outside the canvas: the loss of velocity per step rises with the square of the depth, from
	/// nothing at the canvas's edge to a half at the outer ring (2026-10-22, the user's choice). Measured against a
	/// reference canvas so wide that nothing returns from its edges: on Jeroen's Example 3 (an emitter array 185 px from
	/// the edge, a wave under three cells long with the 4th-order stencil, where the stencil's speed is far from what the
	/// open ring assumes and the ring reflects almost everything) a 64 px rim with this ramp lets 0.09 % of the edge
	/// amplitude back, 0.03 % at 128 px; the linear ramp to a tenth it replaces let 1 % back, visible in the beam, and
	/// Jeroen's square-root band inside the canvas 1.4 %. The ramp was chosen linear and mild on 2026-10-19 from a
	/// long-wave pulse on a small canvas, where the open ring (<see cref="OpenEdges"/>) does the work and a rim damped to a
	/// standstill sent 1 % back from its own jump; the quadratic ramp keeps that case within the same bounds.
	/// </summary>
	/// <param name="d">Damping array of the whole grid, row-major, modified in place.</param>
	/// <param name="w">Grid width in cells.</param>
	/// <param name="h">Grid height in cells.</param>
	/// <param name="rim">Cells of the rim on each side.</param>
	internal static void ApplyRim(float[] d, int w, int h, int rim)
	{
		for (int i = 0; i < rim; i++)
		{
			// i cells from the outer ring: (rim - i) / rim of the way into the rim, half of its square lost per step
			double into = (double)(rim - i) / rim;
			float factor = (float)(1.0 - 0.5 * into * into);
			for (int x = i; x <= w - 1 - i; x++)
			{
				d[i * w + x] = factor;
				d[(h - 1 - i) * w + x] = factor;
			}
			for (int y = i; y <= h - 1 - i; y++)
			{
				d[y * w + i] = factor;
				d[y * w + w - 1 - i] = factor;
			}
		}
	}

	/// <summary>
	/// Damping edge, as in <c>StaticDampening</c>: overwrites the damping factor in a frame of
	/// <paramref name="thickness"/> pixels (capped at half the smaller side) around the edge of the
	/// <paramref name="w"/> x <paramref name="h"/> grid with <c>sqrt(i / thickness)</c>, where i is the
	/// distance from the edge, so the outermost ring stops the wave completely and the factor rises to 1
	/// inside. Does nothing for a thickness of 0 or less.
	/// </summary>
	/// <param name="d">Damping array, row-major, modified in place.</param>
	/// <param name="w">Grid width in pixels.</param>
	/// <param name="h">Grid height in pixels.</param>
	/// <param name="thickness">Requested border thickness in pixels.</param>
	internal static void ApplyBorder(float[] d, int w, int h, int thickness)
	{
		int border = Math.Min(thickness, Math.Min(w, h) / 2);
		if (border <= 0)
		{
			return;
		}
		for (int i = 0; i < border; i++)
		{
			float factor = (float)Math.Sqrt((double)i / border);
			for (int x = i; x <= w - 1 - i; x++)
			{
				d[i * w + x] = factor;
				d[(h - 1 - i) * w + x] = factor;
			}
			for (int y = i; y <= h - 1 - i; y++)
			{
				d[y * w + i] = factor;
				d[y * w + (w - 1 - i)] = factor;
			}
		}
	}

	/// <summary>Canvas width in pixels.</summary>
	public int Width { get; }

	/// <summary>Canvas height in pixels.</summary>
	public int Height { get; }

	/// <summary>Squared wave speed per pixel (<c>1 / n^2</c> for refractive index n, so 1 for n = 1), row-major.</summary>
	public float[] C2 { get; }

	/// <summary>Damping factor per pixel, 0..1 where 1 = no damping, row-major.</summary>
	public float[] D { get; }

	/// <summary>X canvas coordinate of each image-defined source pixel; parallel to <see cref="SourceY"/> and <see cref="SourceLevel"/>.</summary>
	public int[] SourceX { get; }

	/// <summary>Y canvas coordinate of each image-defined source pixel.</summary>
	public int[] SourceY { get; }

	/// <summary>Green channel value (1..255) of each image-defined source pixel; the engines treat it as the source's level.</summary>
	public byte[] SourceLevel { get; }
}
