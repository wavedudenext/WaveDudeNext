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
//   Mark <mark@pab-ai.com>, co-author of the AvaloniaUI port
//
// WaveDude Next is free software: you can redistribute it and/or modify it under
// the terms of the GNU General Public License as published by the Free Software
// Foundation, either version 3 of the License, or (at your option) any later
// version. It is distributed WITHOUT ANY WARRANTY. See the LICENSE.md file or
// <https://www.gnu.org/licenses/>.

using SkiaSharp;
using WaveDudeNext.Model;

namespace WaveDudeNext.App.Platform;

/// <summary>
/// Draws the project's text labels into exported frames with Skia (2026-12-11, Jeroen's design), as the WPF head's
/// painter of this name: every enabled label whose <see cref="TextLabelPart.InExport"/> is on, its text in its own font,
/// size and colour, the lines centred on one another and the block centred on the label's position, turned by its angle,
/// with no halo, in canvas pixels, which are the frame's. Rendered once, at the first frame, into a premultiplied layer
/// whose covered pixels are blended over each frame, as the source markers are. Built from copies of the labels, so edits
/// during the export change nothing. Any thread.
/// </summary>
public sealed class TextLabelPainter
{
	private readonly TextLabelPart[] _labels;
	private readonly int _width;
	private readonly int _height;
	private readonly Lazy<(int Index, int Bgra)[]> _covered;

	/// <param name="project">The project whose labels are drawn.</param>
	/// <param name="width">Frame width in pixels.</param>
	/// <param name="height">Frame height in pixels.</param>
	public TextLabelPainter(Project project, int width, int height)
	{
		_labels = [.. project.Parts.OfType<TextLabelPart>().Where(label => label.Enabled && label.InExport && label.Text.Length > 0).Select(label => (TextLabelPart)label.Clone())];
		_width = width;
		_height = height;
		_covered = new Lazy<(int Index, int Bgra)[]>(Render, LazyThreadSafetyMode.ExecutionAndPublication);
	}

	/// <summary>Whether there is anything to draw.</summary>
	public bool IsEmpty => _labels.Length == 0;

	/// <summary>Draws the labels over one frame (packed BGRA32, the frame's size).</summary>
	public void Paint(Memory<int> pixels)
	{
		Span<int> frame = pixels.Span;
		foreach ((int index, int bgra) in _covered.Value)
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

	/// <summary>Renders every label once and keeps the pixels it covers with their premultiplied colour.</summary>
	private (int Index, int Bgra)[] Render()
	{
		using var bitmap = new SKBitmap(_width, _height, SKColorType.Bgra8888, SKAlphaType.Premul);
		using (var canvas = new SKCanvas(bitmap))
		{
			canvas.Clear(SKColors.Transparent);
			foreach (TextLabelPart label in _labels)
			{
				Draw(canvas, label);
			}
		}
		ReadOnlySpan<int> layer = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(bitmap.GetPixelSpan());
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

	/// <summary>One label: its lines, each centred on the block's middle, the block centred on the label and turned by its angle.</summary>
	private static void Draw(SKCanvas canvas, TextLabelPart label)
	{
		var style = new SKFontStyle(label.IsBold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal,
			label.IsItalic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
		using SKTypeface typeface = SKTypeface.FromFamilyName(label.FontFamily, style) ?? SKTypeface.FromFamilyName(null, style);
		using var font = new SKFont(typeface, (float)label.GuardedSize) { Subpixel = true, Edging = SKFontEdging.Antialias };
		using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(label.Color.R, label.Color.G, label.Color.B) };
		var effectColor = new SKColor(label.EffectColor.R, label.EffectColor.G, label.EffectColor.B);
		float reach = (float)label.EffectReach;
		string[] lines = label.Text.Replace("\r", "").Split('\n');
		switch (label.Effect)
		{
			case TextLabelEffect.DropShadow:
				// the copy down and to the right on the picture, whatever the label's angle
				using (var shadow = new SKPaint { IsAntialias = true, Color = effectColor })
				{
					DrawLines(canvas, label, lines, font, shadow, reach);
				}
				break;
			case TextLabelEffect.Outline:
				// a line twice the reach wide along the glyphs' edges, its inner half under the text
				using (var outline = new SKPaint { IsAntialias = true, Color = effectColor, Style = SKPaintStyle.Stroke, StrokeWidth = 2f * reach, StrokeJoin = SKStrokeJoin.Round })
				{
					DrawLines(canvas, label, lines, font, outline, 0f);
				}
				break;
		}
		DrawLines(canvas, label, lines, font, paint, 0f);
	}

	/// <summary>The lines centred on the label moved by <paramref name="offset"/> on the picture, turned about it by the label's angle.</summary>
	private static void DrawLines(SKCanvas canvas, TextLabelPart label, string[] lines, SKFont font, SKPaint paint, float offset)
	{
		float spacing = font.Spacing;
		float ascent = -font.Metrics.Ascent;
		float top = -lines.Length * spacing / 2f;
		canvas.Save();
		canvas.Translate((float)label.X + offset, (float)label.Y + offset);
		canvas.RotateDegrees((float)-label.Angle);
		for (int i = 0; i < lines.Length; i++)
		{
			canvas.DrawText(lines[i], 0f, top + i * spacing + ascent, SKTextAlign.Center, font, paint);
		}
		canvas.Restore();
	}
}
