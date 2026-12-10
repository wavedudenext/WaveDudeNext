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

namespace WaveDudeNext.Runs;

/// <summary>
/// A decoded scene image as 32-bit BGRA pixels, the UI-independent input of <see cref="RunSpec"/>: the
/// application decodes the file (WPF with <c>BitmapDecoder</c>) and hands the bytes over; the run turns them
/// into <see cref="Engine.SceneData"/> on its worker. Immutable; the array must not be modified after
/// construction.
/// </summary>
/// <param name="Width">Image width in pixels (= canvas width).</param>
/// <param name="Height">Image height in pixels (= canvas height).</param>
/// <param name="StrideBytes">Bytes per row, at least 4 × <paramref name="Width"/>.</param>
/// <param name="Bgra">Pixel bytes, B, G, R, A per pixel, <paramref name="Height"/> rows of <paramref name="StrideBytes"/>.</param>
public sealed record ScenePixels(int Width, int Height, int StrideBytes, byte[] Bgra)
{
	/// <summary>
	/// The χ⁽²⁾ coefficient per pixel (row-major, <see cref="Width"/> × <see cref="Height"/>) painted by the nonlinear parts, or
	/// null when the scene has none; an image carries no such channel. Not modified after construction.
	/// </summary>
	public float[]? Chi2 { get; init; }

	/// <summary>The χ⁽³⁾ coefficient per pixel, as <see cref="Chi2"/>.</summary>
	public float[]? Chi3 { get; init; }

	/// <summary>
	/// The dispersive material of each pixel (row-major, <see cref="Width"/> × <see cref="Height"/>; 2026-11-30): 0 for none, k for
	/// <see cref="DispersiveMaterials"/>[k − 1], painted by the dispersive parts; null when the scene has none. Not modified after construction.
	/// </summary>
	public byte[]? Dispersion { get; init; }

	/// <summary>The materials <see cref="Dispersion"/> names, at most 255; null with it.</summary>
	public Engine.DispersiveMaterial[]? DispersiveMaterials { get; init; }

	/// <summary>
	/// The gain medium of each pixel (row-major, <see cref="Width"/> × <see cref="Height"/>; 2026-11-30): 0 for none, k for
	/// <see cref="GainMedia"/>[k − 1], painted by the gain parts; null when the scene has none. Not modified after construction.
	/// </summary>
	public byte[]? Gain { get; init; }

	/// <summary>The gain media <see cref="Gain"/> names, at most 255; null with it.</summary>
	public Engine.GainMaterial[]? GainMedia { get; init; }
}
