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

using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using WaveDudeNext.Model;

namespace WaveDudeNext.App.Rendering;

/// <summary>
/// A <see cref="TextLabelPart"/>'s text laid out by Avalonia (2026-12-11), as the WPF head's class of this name: the
/// label's font family (Avalonia's default where it is not installed), weight and slant, its lines centred on one another;
/// measured at the label's size in canvas pixels for its box (<see cref="Install"/>), drawn at any scale by
/// <see cref="Draw"/>, centred on the label's position and turned by its angle. The export draws with Skia
/// (<c>Platform.TextLabelPainter</c>) by the same rules.
/// </summary>
public static class TextLabelText
{
	private static IReadOnlyList<string>? _families;

	/// <summary>Makes <see cref="TextLabelPart.Measurer"/> Avalonia's measure. Once, after the platform is set up.</summary>
	public static void Install() => TextLabelPart.Measurer = label =>
	{
		FormattedText text = Format(label, label.GuardedSize, Brushes.White);
		return (text.WidthIncludingTrailingWhitespace, text.Height);
	};

	/// <summary>The family's names of the installed fonts, sorted, for the form's choice; read at the first ask.</summary>
	public static IReadOnlyList<string> InstalledFamilies => _families ??=
		[.. FontManager.Current.SystemFonts.Select(family => family.Name).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)];

	/// <summary>The label's text at <paramref name="emSize"/> pixels in <paramref name="brush"/>, the lines centred.</summary>
	public static FormattedText Format(TextLabelPart label, double emSize, IBrush brush)
	{
		var typeface = new Typeface(new FontFamily(label.FontFamily), label.IsItalic ? FontStyle.Italic : FontStyle.Normal,
			label.IsBold ? FontWeight.Bold : FontWeight.Normal);
		var text = new FormattedText(label.Text.Replace("\r", ""), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, emSize, brush)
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
		FormattedText text = Format(label, label.GuardedSize * scale, BrushOf(label.Color));
		double reach = label.EffectReach * scale;
		switch (label.Effect)
		{
			case TextLabelEffect.DropShadow:
				// the copy down and to the right on the picture, whatever the label's angle
				DrawAt(dc, label, Format(label, label.GuardedSize * scale, BrushOf(label.EffectColor)), new Point(centre.X + reach, centre.Y + reach));
				break;
			case TextLabelEffect.Outline:
				// a line twice the reach wide along the glyphs' edges, its inner half under the text
				if (text.BuildGeometry(new Point(centre.X - text.MaxTextWidth / 2.0, centre.Y - text.Height / 2.0)) is { } glyphs)
				{
					using (dc.PushTransform(Turn(label, centre)))
					{
						dc.DrawGeometry(null, new Pen(BrushOf(label.EffectColor), 2.0 * reach, lineJoin: PenLineJoin.Round), glyphs);
					}
				}
				break;
		}
		DrawAt(dc, label, text, centre);
	}

	/// <summary>The text centred on <paramref name="centre"/>, turned about it by the label's angle.</summary>
	private static void DrawAt(DrawingContext dc, TextLabelPart label, FormattedText text, Point centre)
	{
		using (dc.PushTransform(Turn(label, centre)))
		{
			dc.DrawText(text, new Point(centre.X - text.MaxTextWidth / 2.0, centre.Y - text.Height / 2.0));
		}
	}

	/// <summary>The label's angle counter-clockwise about <paramref name="centre"/>.</summary>
	private static Matrix Turn(TextLabelPart label, Point centre) =>
		Matrix.CreateTranslation(-centre.X, -centre.Y) * Matrix.CreateRotation(-label.Angle * Math.PI / 180.0) * Matrix.CreateTranslation(centre.X, centre.Y);

	private static IBrush BrushOf(WaveDudeNext.Rendering.Rgb color) => new ImmutableSolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
}
