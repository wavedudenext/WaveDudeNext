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
using WaveDudeNext.Rendering;

namespace WaveDudeNext.Model;

/// <summary>The face of a <see cref="TextLabelPart"/>'s font.</summary>
public enum TextLabelStyle
{
	/// <summary>Upright, normal weight.</summary>
	Regular,
	/// <summary>Upright, bold.</summary>
	Bold,
	/// <summary>Slanted, normal weight.</summary>
	Italic,
	/// <summary>Slanted, bold.</summary>
	BoldItalic,
}

/// <summary>What is drawn around a <see cref="TextLabelPart"/>'s text, in its <see cref="TextLabelPart.EffectColor"/>.</summary>
public enum TextLabelEffect
{
	/// <summary>The text alone.</summary>
	None,
	/// <summary>A copy of the text behind it, down and to the right on the picture.</summary>
	DropShadow,
	/// <summary>A line around every character.</summary>
	Outline,
}

/// <summary>
/// A text label on the pictures (2026-12-11, Jeroen's design): a line of <see cref="Text"/> in a font of the user's choice,
/// centred on (X, Y) and turned by the angle as a part is, drawn over both preview pictures and, when
/// <see cref="InExport"/>, into the exported frames, in its own <see cref="Color"/>. It is no optical element: nothing of
/// it is painted into the scene (<see cref="OpticalPart.IsPainted"/>), so an edit of it leaves a run as it is
/// (<see cref="ProjectChange.AffectsSimulation"/>). It sits in the parts list so that it is added, moved, turned, grouped,
/// copied and undone as the parts are; its <see cref="OpticalPart.Name"/> is a hidden one ("Text label 1") that the program
/// uses to tell the items apart (Jeroen's choice), and the tree and the forms show the text. Sizes are canvas pixels, so
/// the text keeps its size relative to the scene in the preview and in an export.
/// </summary>
public sealed class TextLabelPart : OpticalPart
{
	/// <summary>The text of a new label.</summary>
	public const string DefaultText = "Text";
	/// <summary>The font family of a new label.</summary>
	public const string DefaultFontFamily = "Segoe UI";
	/// <summary>Default <see cref="CharacterSize"/> in canvas pixels.</summary>
	public const double DefaultCharacterSize = 50.0;
	/// <summary>Least <see cref="CharacterSize"/> in canvas pixels.</summary>
	public const double MinCharacterSize = 2.0;
	/// <summary>Largest <see cref="CharacterSize"/> in canvas pixels.</summary>
	public const double MaxCharacterSize = 2000.0;
	/// <summary>Default <see cref="Color"/>: white.</summary>
	public const string DefaultColorText = "#FFFFFF";
	/// <summary>Default <see cref="EffectColor"/>: white.</summary>
	public const string DefaultEffectColorText = "#FFFFFF";
	/// <summary>The outline's width and the shadow's offset as a share of the character size.</summary>
	public const double EffectShare = 0.06;

	private TextLabelEffect _effect;
	private Rgb _effectColor = new(255, 255, 255);
	private string _text = DefaultText;
	private string _fontFamily = DefaultFontFamily;
	private double _characterSize = DefaultCharacterSize;
	private TextLabelStyle _fontStyle;
	private Rgb _color = new(255, 255, 255);
	private bool _inExport = true;

	/// <summary>
	/// Measures a label's text as the application draws it: its width and height in canvas pixels, unrotated. Set once by
	/// each application at its start (the text's metrics are its framework's); null leaves an estimate from the character
	/// count (<see cref="Size"/>), which is all a head without a text engine, such as the library's checks, gets. UI thread.
	/// </summary>
	public static Func<TextLabelPart, (double Width, double Height)>? Measurer { get; set; }

	/// <inheritdoc/>
	public override string NameStem => "Text label";

	/// <summary>A label paints nothing into the scene: it is drawn over the pictures alone.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public override bool IsPainted => false;

	/// <inheritdoc/>
	[XmlIgnore]
	[Browsable(false)]
	public override string Caption => Text;

	/// <summary>The text shown; may be several lines.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultText)]
	[Category("General")]
	[Description("The text shown on the pictures.")]
	public string Text
	{
		get => _text;
		set
		{
			if (SetProperty(ref _text, value ?? ""))
			{
				OnPropertyChanged(nameof(Caption));
			}
		}
	}

	/// <summary>Whether the label is drawn into the exported frames as well as over the preview (on for a new label, Jeroen's choice).</summary>
	[XmlAttribute]
	[DefaultValue(true)]
	[Category("General")]
	[DisplayName("In the export")]
	[Description("Draw the label into exported videos and pictures as well as over the preview.")]
	public bool InExport
	{
		get => _inExport;
		set => SetProperty(ref _inExport, value);
	}

	/// <summary>The font family's name, one of those installed; where it is missing the application's default font stands in.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultFontFamily)]
	[Category("Font")]
	[DisplayName("Font type")]
	[Description("The font family of the text. Where the font is not installed, the program's own font is used.")]
	public string FontFamily
	{
		get => _fontFamily;
		set => SetProperty(ref _fontFamily, value ?? "");
	}

	/// <summary>The font's size in canvas pixels (its em size), so the text scales with the picture.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultCharacterSize)]
	[Range(MinCharacterSize, MaxCharacterSize)]
	[Category("Font")]
	[DisplayName("Character size")]
	[Description("The size of the characters in canvas pixels, so the text keeps its size relative to the scene in the preview and in an export.")]
	public double CharacterSize
	{
		get => _characterSize;
		set => SetProperty(ref _characterSize, value);
	}

	/// <summary>Regular, bold, italic or bold italic.</summary>
	[XmlAttribute]
	[DefaultValue(TextLabelStyle.Regular)]
	[Category("Font")]
	[DisplayName("Font style")]
	[Description("Regular, bold, italic or bold italic.")]
	public TextLabelStyle FontStyle
	{
		get => _fontStyle;
		set => SetProperty(ref _fontStyle, value);
	}

	/// <summary>The text's colour, in the preview and in the export alike.</summary>
	[XmlIgnore]
	[Category("Font")]
	[DisplayName("Font colour")]
	[Description("The colour of the text, in the preview and in the export alike.")]
	public Rgb Color
	{
		get => _color;
		set => SetProperty(ref _color, value);
	}

	/// <summary>The colour as <c>#RRGGBB</c>, the XML attribute.</summary>
	[XmlAttribute("Color")]
	[DefaultValue(DefaultColorText)]
	[Browsable(false)]
	public string ColorText
	{
		get => Color.ToString();
		set => Color = Rgb.Parse(value);
	}

	/// <summary>None, a drop shadow or an outline, in <see cref="EffectColor"/> (2026-12-11, Jeroen's request).</summary>
	[XmlAttribute]
	[DefaultValue(TextLabelEffect.None)]
	[Category("Font")]
	[DisplayName("Effect")]
	[Description("A drop shadow or an outline around the text, in the effect colour; none by default.")]
	public TextLabelEffect Effect
	{
		get => _effect;
		set => SetProperty(ref _effect, value);
	}

	/// <summary>The colour of the shadow or the outline, white by default.</summary>
	[XmlIgnore]
	[Category("Font")]
	[DisplayName("Effect colour")]
	[Description("The colour of the drop shadow or the outline.")]
	public Rgb EffectColor
	{
		get => _effectColor;
		set => SetProperty(ref _effectColor, value);
	}

	/// <summary>The effect's colour as <c>#RRGGBB</c>, the XML attribute.</summary>
	[XmlAttribute("EffectColor")]
	[DefaultValue(DefaultEffectColorText)]
	[Browsable(false)]
	public string EffectColorText
	{
		get => EffectColor.ToString();
		set => EffectColor = Rgb.Parse(value);
	}

	/// <summary>The outline's width outside the characters, and the shadow's offset, in canvas pixels: a share of the character size.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double EffectReach => Math.Max(1.0, GuardedSize * EffectShare);

	/// <summary>Whether the style is bold.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsBold => FontStyle is TextLabelStyle.Bold or TextLabelStyle.BoldItalic;

	/// <summary>Whether the style is italic.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public bool IsItalic => FontStyle is TextLabelStyle.Italic or TextLabelStyle.BoldItalic;

	/// <summary>The character size guarded as the painters guard it: within its range, the default for a value that is not finite.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public double GuardedSize => double.IsFinite(CharacterSize) ? Math.Clamp(CharacterSize, MinCharacterSize, MaxCharacterSize) : DefaultCharacterSize;

	/// <summary>
	/// The text's box in canvas pixels, unrotated: the application's measure (<see cref="Measurer"/>), else an estimate of
	/// 0.55 of the size a character and 1.25 of it a line; never smaller than the size a side. UI thread.
	/// </summary>
	[XmlIgnore]
	[Browsable(false)]
	public (double Width, double Height) Size
	{
		get
		{
			double size = GuardedSize;
			(double width, double height) = Measurer?.Invoke(this) ?? Estimate(size);
			return (Math.Max(size, width), Math.Max(size, height));
		}
	}

	private (double Width, double Height) Estimate(double size)
	{
		string[] lines = Text.Split('\n');
		return (lines.Max(line => line.TrimEnd('\r').Length) * 0.55 * size, lines.Length * 1.25 * size);
	}

	/// <inheritdoc/>
	public override double AxisReach => Size.Width / 2.0;

	/// <summary>The box around the text, centred on the label's position.</summary>
	public override (double X, double Y)[] Outline()
	{
		(double width, double height) = Size;
		double w = width / 2.0, h = height / 2.0;
		return [(-w, -h), (w, -h), (w, h), (-w, h)];
	}

	/// <summary>Scales the character size by <paramref name="factor"/>, rounded to tenths of a pixel and kept in its range (the size grip's drag).</summary>
	public void ScaleSize(double factor)
	{
		if (double.IsFinite(factor) && factor > 0.0)
		{
			CharacterSize = Math.Round(Math.Clamp(GuardedSize * factor, MinCharacterSize, MaxCharacterSize), 1);
		}
	}

	/// <inheritdoc/>
	public override void Normalize()
	{
		base.Normalize();
		Text ??= "";
		FontFamily = string.IsNullOrWhiteSpace(FontFamily) ? DefaultFontFamily : FontFamily.Trim();
		CharacterSize = GuardedSize;
		if (!Enum.IsDefined(FontStyle))
		{
			FontStyle = TextLabelStyle.Regular;
		}
		if (!Enum.IsDefined(Effect))
		{
			Effect = TextLabelEffect.None;
		}
	}

	/// <summary>The text, as the tree shows it.</summary>
	public override string ToString() => Text;

	/// <inheritdoc/>
	public override OpticalPart Clone() => ShallowClone<TextLabelPart>();
}
