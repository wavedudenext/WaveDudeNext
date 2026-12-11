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

using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WaveDudeNext.Model;

namespace WaveDudeNext.WPF.Rendering;

/// <summary>
/// Draws the project's text labels into exported frames (2026-12-11, Jeroen's design): every enabled label whose
/// <see cref="TextLabelPart.InExport"/> is on, its text in its own font, size and colour exactly as the preview lays it
/// out (<see cref="TextLabelText"/>), with no halo, in canvas pixels, which are the frame's (exports are at full
/// resolution). The labels do not change during an export, so they are rendered once, on the export's own thread at
/// the first frame, into a premultiplied layer whose covered pixels are blended over each frame, as the source markers
/// are. Built on the UI thread from copies of the labels, so edits during the export change nothing.
/// </summary>
public sealed class TextLabelPainter
{
	private readonly TextLabelPart[] _labels;
	private readonly int _width;
	private readonly int _height;
	private (int Index, int Bgra)[]? _covered;

	/// <param name="project">The project whose labels are drawn.</param>
	/// <param name="width">Frame width in pixels.</param>
	/// <param name="height">Frame height in pixels.</param>
	public TextLabelPainter(Project project, int width, int height)
	{
		_labels = [.. project.Parts.OfType<TextLabelPart>().Where(label => label.Enabled && label.InExport && label.Text.Length > 0).Select(label => (TextLabelPart)label.Clone())];
		_width = width;
		_height = height;
	}

	/// <summary>Whether there is anything to draw.</summary>
	public bool IsEmpty => _labels.Length == 0;

	/// <summary>Draws the labels over one frame (packed BGRA32, the frame's size). Export thread.</summary>
	public void Paint(Memory<int> pixels)
	{
		_covered ??= Render();
		Span<int> frame = pixels.Span;
		foreach ((int index, int bgra) in _covered)
		{
			int a = (bgra >> 24) & 0xFF;
			int inverse = 255 - a;
			int argb = frame[index];
			int b = (bgra & 0xFF) + ((argb & 0xFF) * inverse + 127) / 255;
			int g = ((bgra >> 8) & 0xFF) + (((argb >> 8) & 0xFF) * inverse + 127) / 255;
			int r = ((bgra >> 16) & 0xFF) + (((argb >> 16) & 0xFF) * inverse + 127) / 255;
			frame[index] = unchecked((int)0xFF000000) | (Math.Min(255, r) << 16) | (Math.Min(255, g) << 8) | Math.Min(255, b);
		}
	}

	/// <summary>Renders every label once and keeps the pixels it covers with their premultiplied colour. Export thread (an STA).</summary>
	private (int Index, int Bgra)[] Render()
	{
		var visual = new DrawingVisual();
		using (DrawingContext dc = visual.RenderOpen())
		{
			foreach (TextLabelPart label in _labels)
			{
				TextLabelText.Draw(dc, label, new Point(label.X, label.Y), 1.0);
			}
		}
		var bitmap = new RenderTargetBitmap(_width, _height, 96, 96, PixelFormats.Pbgra32);
		bitmap.Render(visual);
		int[] layer = new int[_width * _height];
		bitmap.CopyPixels(layer, _width * 4, 0);
		var covered = new List<(int, int)>();
		for (int i = 0; i < layer.Length; i++)
		{
			if (((layer[i] >> 24) & 0xFF) != 0)
			{
				covered.Add((i, layer[i]));
			}
		}
		return [.. covered];
	}
}
