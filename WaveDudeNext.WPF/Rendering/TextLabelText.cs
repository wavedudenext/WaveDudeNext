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
using System.Windows;
using System.Windows.Media;
using WaveDudeNext.Model;

namespace WaveDudeNext.WPF.Rendering;

/// <summary>
/// A <see cref="TextLabelPart"/>'s text laid out by WPF (2026-12-11), the one layout the preview, the export and the
/// label's box share: the label's font family (WPF's own fallback where it is not installed), weight and slant, its lines
/// centred on one another. Measured at the label's size in canvas pixels for its box (<see cref="Install"/>); drawn at any
/// scale by <see cref="Draw"/>, centred on the label's position and turned by its angle. Any thread that owns the result.
/// </summary>
public static class TextLabelText
{
	/// <summary>Makes <see cref="TextLabelPart.Measurer"/> WPF's measure. Once, at the application's start.</summary>
	public static void Install() => TextLabelPart.Measurer = label =>
	{
		FormattedText text = Format(label, label.GuardedSize, Brushes.White);
		return (text.WidthIncludingTrailingWhitespace, text.Height);
	};

	/// <summary>The family's names of the installed fonts, sorted, for the form's choice.</summary>
	public static IReadOnlyList<string> InstalledFamilies { get; } =
		[.. Fonts.SystemFontFamilies.Select(family => family.Source).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)];

	/// <summary>The label's text at <paramref name="emSize"/> pixels in <paramref name="brush"/>, the lines centred.</summary>
	public static FormattedText Format(TextLabelPart label, double emSize, Brush brush)
	{
		var typeface = new Typeface(new FontFamily(label.FontFamily), label.IsItalic ? FontStyles.Italic : FontStyles.Normal,
			label.IsBold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
		var text = new FormattedText(label.Text.Replace("\r", ""), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, emSize, brush, 1.0)
		{
			TextAlignment = TextAlignment.Center,
		};
		// centred lines need a width to centre in: the widest line's, so the block's left edge stays at 0
		text.MaxTextWidth = Math.Max(1.0, text.WidthIncludingTrailingWhitespace);
		return text;
	}

	/// <summary>
	/// Draws the label's text with <paramref name="scale"/> drawing units per canvas pixel, its centre at
	/// <paramref name="centre"/>, turned counter-clockwise by the label's angle, in its colour.
	/// </summary>
	public static void Draw(DrawingContext dc, TextLabelPart label, Point centre, double scale)
	{
		Brush brush = Frozen(label.Color);
		FormattedText text = Format(label, label.GuardedSize * scale, brush);
		double reach = label.EffectReach * scale;
		switch (label.Effect)
		{
			case TextLabelEffect.DropShadow:
				// the copy down and to the right on the picture, whatever the label's angle
				FormattedText shadow = Format(label, label.GuardedSize * scale, Frozen(label.EffectColor));
				DrawAt(dc, label, shadow, new Point(centre.X + reach, centre.Y + reach));
				break;
			case TextLabelEffect.Outline:
				// a line twice the reach wide along the glyphs' edges, its inner half under the text
				Geometry glyphs = text.BuildGeometry(new Point(centre.X - text.MaxTextWidth / 2.0, centre.Y - text.Height / 2.0));
				var pen = new Pen(Frozen(label.EffectColor), 2.0 * reach) { LineJoin = PenLineJoin.Round };
				pen.Freeze();
				dc.PushTransform(new RotateTransform(-label.Angle, centre.X, centre.Y));
				dc.DrawGeometry(null, pen, glyphs);
				dc.Pop();
				break;
		}
		DrawAt(dc, label, text, centre);
	}

	/// <summary>The text centred on <paramref name="centre"/>, turned about it by the label's angle.</summary>
	private static void DrawAt(DrawingContext dc, TextLabelPart label, FormattedText text, Point centre)
	{
		dc.PushTransform(new RotateTransform(-label.Angle, centre.X, centre.Y));
		dc.DrawText(text, new Point(centre.X - text.MaxTextWidth / 2.0, centre.Y - text.Height / 2.0));
		dc.Pop();
	}

	private static SolidColorBrush Frozen(WaveDudeNext.Rendering.Rgb color)
	{
		var brush = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
		brush.Freeze();
		return brush;
	}
}
