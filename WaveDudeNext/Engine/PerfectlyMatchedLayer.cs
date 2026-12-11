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
/// The perfectly matched layer of <see cref="Model.EdgeMode.PerfectlyMatched"/> edges (2026-12-06, Jeroen's request): the rim
/// outside the canvas, which otherwise damps the velocity (<see cref="SceneData.ApplyRim"/>), takes the wave in as stretched
/// space instead, so it reflects far less at any angle. The unsplit second-order form of Grote and Sim (2010):
/// <c>u_tt + (ζx + ζy)·u_t + ζx·ζy·u = L u + ∇·ψ</c>, <c>ψ_t = −diag(ζx, ζy)·ψ + K·c²·(ζy − ζx, ζx − ζy)·∇u</c>, L the engine's own
/// stencil (so a wave meets no change of stencil where it enters the layer) and K its scale (the 9-point stencil is
/// 0.316 of the Laplacian, the 4th-order one the Laplacian itself). ζ rises with the cube of the depth from 0 at the half
/// point between canvas and rim to <c>(order + 1)·√K·ln(1/R)/(2·thickness)</c> at the wall, R = <see cref="Reflection"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each sub-step takes three passes over the rim's cells (<see cref="CellCount"/> of them, numbered by <see cref="Cell"/>):
/// <see cref="UpdateMemory"/> advances ψ (x at the half point right of a cell, y below it) from the present field;
/// <see cref="ComputeNext"/> computes the rim's next field into a buffer of its own from the present and previous field;
/// then the engine's ordinary sub-step runs over the whole grid, and <see cref="Scatter"/> writes the rim's values over
/// what it made there. The ordinary step, with its nonlinear, dispersive and gain cells, is unchanged; whatever a material
/// cell continued into the rim does there is overwritten. In the rim the 4th-order stencil falls back to the 5-point one
/// (where the engine's step takes the 9-point one, which at its scale of 0.316 made the layer unstable), the 9-point
/// stencil is the 9-point one throughout. The ring beyond the rim is a wall (0), which nothing reaches.
/// </para>
/// <para>
/// Measured on 2026-12-06 against a reference grid too large to reflect, a pulse from a canvas of 240 px, three
/// frequencies (0.15, 0.45 and 1.0 rad a step) at the centre and 12 px from the edge, the largest field difference on the
/// canvas over the run as a share of the largest field on its edge. 9-point: 0.003 to 1.4 % with a 32-cell layer, where the
/// 32 px rim with open edges gave 0.16 to 30 % and a 64 px one 0.04 to 16 %. 4th order: 0.002 to 0.84 % against 0.35 to 49 %.
/// The CPU, the OpenCL and the WebGPU engine compute the same operations from the same coefficients (<see cref="Packed"/>).
/// </para>
/// </remarks>
public sealed class PerfectlyMatchedLayer
{
	/// <summary>The power of ζ's rise with the depth: 3 reflected less than 2 at every frequency measured.</summary>
	public const double Order = 3.0;

	/// <summary>The reflection the profile is designed for at normal incidence in the continuous equation: 1e-6, of 1e-4, 1e-6 and 1e-8 the best at every frequency measured on a 32-cell layer.</summary>
	public const double Reflection = 1e-6;

	/// <summary>The 9-point stencil's scale against the Laplacian: its edge weight plus twice its corner weight.</summary>
	public const double NinePointScale = 0.316;

	/// <summary>
	/// The cells of the grid beyond each side of the canvas for a damping edge: with a perfectly matched layer its thickness
	/// outside the canvas whatever the sign (the layer is never inside the picture), otherwise the rim of a negative edge.
	/// </summary>
	/// <param name="dampingEdge">The scene's damping edge in pixels.</param>
	/// <param name="perfectlyMatched">Whether the edges are a perfectly matched layer.</param>
	public static int RimOf(int dampingEdge, bool perfectlyMatched) => perfectlyMatched ? Math.Abs(dampingEdge) : Math.Max(0, -dampingEdge);

	/// <summary>Builds the layer of a grid of <paramref name="width"/> × <paramref name="height"/> cells.</summary>
	/// <param name="width">Grid width in cells, the rim included.</param>
	/// <param name="height">Grid height in cells.</param>
	/// <param name="thickness">Cells of the layer on each side (the scene's <see cref="SceneData.Rim"/>), at least 1.</param>
	/// <param name="subSteps">The engine's sub-steps a step.</param>
	/// <param name="fourthOrder">Whether the engine uses the 4th-order stencil.</param>
	public PerfectlyMatchedLayer(int width, int height, int thickness, int subSteps, bool fourthOrder)
	{
		Width = width;
		Height = height;
		Thickness = thickness;
		FourthOrder = fourthOrder;
		Mult = 1f / (subSteps * subSteps);
		double scale = fourthOrder ? 1.0 : NinePointScale;
		Scale = (float)scale * Mult;
		double top = (Order + 1.0) * Math.Sqrt(scale) * Math.Log(1.0 / Reflection) / (2.0 * thickness) / subSteps;
		ColumnZ = new float[width];
		ColumnZHalf = new float[width];
		ColumnE = new float[width];
		ColumnG = new float[width];
		RowZ = new float[height];
		RowZHalf = new float[height];
		RowE = new float[height];
		RowG = new float[height];
		Fill(width, thickness, top, ColumnZ, ColumnZHalf, ColumnE, ColumnG);
		Fill(height, thickness, top, RowZ, RowZHalf, RowE, RowG);
		CellCount = 2 * thickness * width + 2 * thickness * (height - 2 * thickness);
	}

	/// <summary>ζ·Δt at the cells, at the half points to their right (below), e^(−ζ·Δt) there and (1 − e)/(ζ·Δt) there (1 for ζ = 0), along one axis.</summary>
	private static void Fill(int n, int thickness, double top, float[] z, float[] zHalf, float[] e, float[] g)
	{
		for (int i = 0; i < n; i++)
		{
			double cell = top * Math.Pow(Depth(i, n, thickness), Order);
			double half = top * Math.Pow(Depth(i + 0.5, n, thickness), Order);
			z[i] = (float)cell;
			zHalf[i] = (float)half;
			double decay = Math.Exp(-half);
			e[i] = (float)decay;
			g[i] = half > 0.0 ? (float)((1.0 - decay) / half) : 1f;
		}
	}

	/// <summary>How far into the layer a position lies, 0 at the half point between canvas and rim to 1 at the wall's half point; 0 on the canvas.</summary>
	private static double Depth(double position, int n, int thickness)
	{
		double into = position < thickness ? thickness - 0.5 - position : position - (n - 1 - thickness) - 0.5;
		return Math.Clamp(into / thickness, 0.0, 1.0);
	}

	/// <summary>Grid width in cells.</summary>
	public int Width { get; }

	/// <summary>Grid height in cells.</summary>
	public int Height { get; }

	/// <summary>Cells of the layer on each side.</summary>
	public int Thickness { get; }

	/// <summary>Whether the engine uses the 4th-order stencil (the layer then the 5-point one at its outer ring).</summary>
	public bool FourthOrder { get; }

	/// <summary>The sub-step's c² scale, 1/subSteps².</summary>
	public float Mult { get; }

	/// <summary>The stencil's scale times <see cref="Mult"/>: K·Δt², with which ψ takes the gradient.</summary>
	public float Scale { get; }

	/// <summary>The cells of the rim: its top and bottom rows whole, then the sides of the rows between.</summary>
	public int CellCount { get; }

	/// <summary>ζ·Δt of a sub-step at each column's cells.</summary>
	public float[] ColumnZ { get; }

	/// <summary>ζ·Δt at each column's half point to the right.</summary>
	public float[] ColumnZHalf { get; }

	/// <summary>ψx's decay over a sub-step at each column's half point.</summary>
	public float[] ColumnE { get; }

	/// <summary>ψx's gain factor (1 − e)/(ζ·Δt) at each column's half point.</summary>
	public float[] ColumnG { get; }

	/// <summary>ζ·Δt at each row's cells.</summary>
	public float[] RowZ { get; }

	/// <summary>ζ·Δt at each row's half point below.</summary>
	public float[] RowZHalf { get; }

	/// <summary>ψy's decay at each row's half point.</summary>
	public float[] RowE { get; }

	/// <summary>ψy's gain factor at each row's half point.</summary>
	public float[] RowG { get; }

	/// <summary>
	/// The tables in one array for a GPU buffer: <see cref="ColumnZ"/>, <see cref="ColumnZHalf"/>, <see cref="ColumnE"/> and
	/// <see cref="ColumnG"/> of <see cref="Width"/> floats each, then the four row tables of <see cref="Height"/> floats.
	/// </summary>
	public float[] Packed()
	{
		int w = Width;
		int h = Height;
		float[] packed = new float[4 * w + 4 * h];
		ColumnZ.CopyTo(packed, 0);
		ColumnZHalf.CopyTo(packed, w);
		ColumnE.CopyTo(packed, 2 * w);
		ColumnG.CopyTo(packed, 3 * w);
		RowZ.CopyTo(packed, 4 * w);
		RowZHalf.CopyTo(packed, 4 * w + h);
		RowE.CopyTo(packed, 4 * w + 2 * h);
		RowG.CopyTo(packed, 4 * w + 3 * h);
		return packed;
	}

	/// <summary>The grid cell of the rim's <paramref name="k"/>-th cell: the top rows, the bottom rows, then the two sides of each row between, left first.</summary>
	/// <param name="k">0 to <see cref="CellCount"/> − 1.</param>
	/// <param name="x">Its column, 0 to <see cref="Width"/> − 1.</param>
	/// <param name="y">Its row, 0 to <see cref="Height"/> − 1.</param>
	public void Cell(int k, out int x, out int y)
	{
		int w = Width;
		int t = Thickness;
		int band = t * w;
		if (k < band)
		{
			y = k / w;
			x = k - y * w;
			return;
		}
		k -= band;
		if (k < band)
		{
			int row = k / w;
			y = Height - t + row;
			x = k - row * w;
			return;
		}
		k -= band;
		int across = 2 * t;
		int side = k / across;
		int c = k - side * across;
		y = t + side;
		x = c < t ? c : w - across + c;
	}

	/// <summary>
	/// Advances ψ over a sub-step from the present field <paramref name="u"/>, at every rim cell: ψx at the half point to its
	/// right, <c>ψx ← e·ψx + (K·Δt²·c²·(ζy − ζx½)·g)·(u[i + 1] − u[i])</c>, and ψy at the half point below likewise.
	/// </summary>
	/// <param name="u">The present field, padded (<paramref name="stride"/> floats a row).</param>
	/// <param name="c2">c² per cell, padded.</param>
	/// <param name="psiX">ψx per cell, padded.</param>
	/// <param name="psiY">ψy per cell, padded.</param>
	/// <param name="stride">Row pitch of the padded arrays.</param>
	public void UpdateMemory(float[] u, float[] c2, float[] psiX, float[] psiY, int stride)
	{
		Parallel.For(0, Chunks, chunk =>
		{
			(int from, int to) = ChunkRange(chunk);
			for (int k = from; k < to; k++)
			{
				Cell(k, out int x, out int y);
				int i = (y + 1) * stride + x + 1;
				float uc = u[i];
				float cc = c2[i];
				float kx = Scale * cc * (RowZ[y] - ColumnZHalf[x]) * ColumnG[x];
				float ky = Scale * cc * (ColumnZ[x] - RowZHalf[y]) * RowG[y];
				psiX[i] = ColumnE[x] * psiX[i] + kx * (u[i + 1] - uc);
				psiY[i] = RowE[y] * psiY[i] + ky * (u[i + stride] - uc);
			}
		});
	}

	/// <summary>
	/// The rim's field after the sub-step, into <paramref name="next"/> (one float per rim cell, in <see cref="Cell"/>'s order):
	/// <c>(2u − (1 − a)·uPrev + L·c²·Δt² − b·u + ∇·ψ) / (1 + a)</c>, a = (ζx + ζy)·Δt/2, b = ζx·ζy·Δt², the divergence the
	/// differences of ψ at the cell's two half points.
	/// </summary>
	/// <param name="u">The present field, padded.</param>
	/// <param name="uPrev">The previous field, padded.</param>
	/// <param name="c2">c² per cell, padded.</param>
	/// <param name="psiX">ψx per cell, padded, as <see cref="UpdateMemory"/> left it.</param>
	/// <param name="psiY">ψy per cell, padded.</param>
	/// <param name="stride">Row pitch.</param>
	/// <param name="next">The rim's next field, <see cref="CellCount"/> floats.</param>
	public void ComputeNext(float[] u, float[] uPrev, float[] c2, float[] psiX, float[] psiY, int stride, float[] next)
	{
		int w = Width;
		int h = Height;
		bool fourth = FourthOrder;
		float mult = Mult;
		Parallel.For(0, Chunks, chunk =>
		{
			(int from, int to) = ChunkRange(chunk);
			for (int k = from; k < to; k++)
			{
				Cell(k, out int x, out int y);
				int i = (y + 1) * stride + x + 1;
				float uc = u[i];
				float lap;
				if (fourth)
				{
					lap = x >= 1 && x <= w - 2 && y >= 1 && y <= h - 2
						? (-1.0f / 12.0f) * (u[i - 2] + u[i + 2] + u[i - 2 * stride] + u[i + 2 * stride])
							+ (4.0f / 3.0f) * (u[i - 1] + u[i + 1] + u[i - stride] + u[i + stride])
							- 5.0f * uc
						: (u[i - 1] + u[i + 1] + u[i - stride] + u[i + stride]) - 4.0f * uc;
				}
				else
				{
					lap = 0.066f * (u[i - stride - 1] + u[i - stride + 1] + u[i + stride - 1] + u[i + stride + 1])
						+ 0.184f * (u[i - 1] + u[i + 1] + u[i - stride] + u[i + stride]) - uc;
				}
				float zx = ColumnZ[x];
				float zy = RowZ[y];
				float a = (zx + zy) * 0.5f;
				float b = zx * zy;
				float div = (psiX[i] - psiX[i - 1]) + (psiY[i] - psiY[i - stride]);
				next[k] = ((2.0f * uc - (1.0f - a) * uPrev[i]) + lap * c2[i] * mult - b * uc + div) / (1.0f + a);
			}
		});
	}

	/// <summary>Writes the rim's next field (<see cref="ComputeNext"/>) over the ordinary sub-step's result.</summary>
	/// <param name="next">The rim's next field.</param>
	/// <param name="field">The field the sub-step wrote, padded.</param>
	/// <param name="stride">Row pitch.</param>
	public void Scatter(float[] next, float[] field, int stride)
	{
		Parallel.For(0, Chunks, chunk =>
		{
			(int from, int to) = ChunkRange(chunk);
			for (int k = from; k < to; k++)
			{
				Cell(k, out int x, out int y);
				field[(y + 1) * stride + x + 1] = next[k];
			}
		});
	}

	/// <summary>The pieces the CPU passes split the rim into.</summary>
	private int Chunks => Math.Max(1, Math.Min(Environment.ProcessorCount * 4, CellCount / 2048));

	/// <summary>The rim cells of one piece.</summary>
	private (int From, int To) ChunkRange(int chunk) => ((int)((long)CellCount * chunk / Chunks), (int)((long)CellCount * (chunk + 1) / Chunks));
}
