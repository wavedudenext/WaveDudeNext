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

namespace WaveDudeNext.Model;

/// <summary>
/// A multi-slit (Jeroen's request, 2026-11-30): a plate of <see cref="Length"/> along the axis and <see cref="Width"/>
/// across, cut through by <see cref="Slits"/> slits across the axis, each <see cref="SlitWidth"/> pixels wide, their
/// centres <see cref="SlitSpacing"/> apart and centred on the part's position (an odd count keeps the middle slit there,
/// an even one straddles it). What is left of the plate are the bars between the slits; a slit reaching past the plate's
/// edge cuts it off there. The bars are of one material, a <see cref="ShapePart"/>'s; a new multi-slit is a double slit in
/// an absorbing plate of index 1 whose absorption rises over 8 pixels (<see cref="PrepareNew"/>), so it blocks the wave
/// without the reflection of a mirror. The coating of <see cref="CoatedPart"/> is not used.
/// </summary>
public sealed class MultiSlitPart : ShapePart
{
	/// <summary>Default <see cref="Length"/> in pixels: the plate's thickness.</summary>
	public const int DefaultLength = 40;
	/// <summary>Default <see cref="Width"/> in pixels.</summary>
	public const int DefaultWidth = 300;
	/// <summary>Default <see cref="Slits"/>: a double slit.</summary>
	public const int DefaultSlits = 2;
	/// <summary>Most <see cref="Slits"/>.</summary>
	public const int MaxSlits = 1000;
	/// <summary>Default <see cref="SlitWidth"/> in pixels.</summary>
	public const int DefaultSlitWidth = 10;
	/// <summary>Default <see cref="SlitSpacing"/> in pixels.</summary>
	public const int DefaultSlitSpacing = 50;
	/// <summary>Smallest <see cref="SlitSpacing"/>: room for a slit of a pixel and a bar of a pixel.</summary>
	public const int MinSlitSpacing = 2;
	/// <summary>The absorption a new multi-slit has, as the blue channel (255 since 2026-12-02, Jeroen's choice; 128 before).</summary>
	public const int NewAbsorption = 255;
	/// <summary>The absorption ramp a new multi-slit has, in pixels (4 since 2026-12-02; 8 before).</summary>
	public const int NewAbsorptionRamp = 4;
	/// <summary>A new multi-slit's <see cref="Length"/>, the plate's thickness (2026-12-02, Jeroen's choice).</summary>
	public const int NewLength = 30;
	/// <summary>A new multi-slit's <see cref="Width"/>.</summary>
	public const int NewWidth = 500;
	/// <summary>A new multi-slit's <see cref="SlitWidth"/>.</summary>
	public const int NewSlitWidth = 15;
	/// <summary>A new multi-slit's <see cref="SlitSpacing"/>.</summary>
	public const int NewSlitSpacing = 100;

	private int _length = DefaultLength;
	private int _width = DefaultWidth;
	private int _slits = DefaultSlits;
	private int _slitWidth = DefaultSlitWidth;
	private int _slitSpacing = DefaultSlitSpacing;

	/// <inheritdoc/>
	public override string NameStem => "Multi-slit";

	/// <summary>The plate's thickness along the axis in pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultLength)]
	[Range(1, int.MaxValue)]
	[Category("Shape")]
	[Description("The plate's thickness along the axis in pixels.")]
	public int Length
	{
		get => _length;
		set => SetProperty(ref _length, value);
	}

	/// <summary>The plate's extent across the axis in pixels.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultWidth)]
	[Range(1, int.MaxValue)]
	[Category("Shape")]
	[Description("The plate's extent across the axis in pixels.")]
	public int Width
	{
		get => _width;
		set => SetProperty(ref _width, value);
	}

	/// <summary>Number of slits, 1 to <see cref="MaxSlits"/>.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSlits)]
	[Range(1, MaxSlits)]
	[Category("Slits")]
	[Description("Number of slits. Two make a double slit; an odd count keeps the middle slit on the part's position.")]
	public int Slits
	{
		get => _slits;
		set => SetProperty(ref _slits, value);
	}

	/// <summary>Width of each slit across the axis in pixels, 1 to <see cref="MaxSlitWidth"/> (a bound that depends on the spacing, so no <c>[Range]</c>).</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSlitWidth)]
	[Category("Slits")]
	[DisplayName("Slit width")]
	[Description("Width of each slit across the axis in pixels, at most the spacing less a pixel.")]
	public int SlitWidth
	{
		get => _slitWidth;
		set => SetProperty(ref _slitWidth, value);
	}

	/// <summary>Distance between the centres of neighbouring slits in pixels: the period of the slits.</summary>
	[XmlAttribute]
	[DefaultValue(DefaultSlitSpacing)]
	[Range(MinSlitSpacing, int.MaxValue)]
	[Category("Slits")]
	[DisplayName("Slit spacing")]
	[Description("Distance between the centres of neighbouring slits in pixels: the period of the slits.")]
	public int SlitSpacing
	{
		get => _slitSpacing;
		set
		{
			if (SetProperty(ref _slitSpacing, value))
			{
				OnPropertyChanged(nameof(MaxSlitWidth));
			}
		}
	}

	/// <summary>The largest <see cref="SlitWidth"/>: the spacing less a pixel, so a bar stays between two slits.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public int MaxSlitWidth => Math.Max(1, Math.Max(MinSlitSpacing, SlitSpacing) - 1);

	/// <summary>
	/// The bars left of the plate, as intervals (Y0 &lt; Y1) across the axis in the part frame, from −y' to +y': the plate's
	/// extent less every slit, values guarded as the painter guards them. Empty when the slits take the whole plate.
	/// </summary>
	public (double Y0, double Y1)[] Bars()
	{
		double half = Math.Max(1, Width) / 2.0;
		int slits = Math.Clamp(Slits, 1, MaxSlits);
		double spacing = Math.Max(MinSlitSpacing, SlitSpacing);
		double slit = Math.Clamp(SlitWidth, 1, MaxSlitWidth) / 2.0;
		var bars = new List<(double, double)>(slits + 1);
		double start = -half;
		for (int i = 0; i < slits; i++)
		{
			double centre = (i - (slits - 1) / 2.0) * spacing;
			double end = Math.Min(half, centre - slit);
			if (end > start)
			{
				bars.Add((start, end));
			}
			start = Math.Max(start, centre + slit);
		}
		if (half > start)
		{
			bars.Add((start, half));
		}
		return [.. bars];
	}

	/// <summary>
	/// A new multi-slit absorbs: index 1, the absorption rising over a few pixels (the user's choice, 2026-11-30); since
	/// 2026-12-02 (Jeroen's choice) a double slit of <see cref="NewSlitWidth"/> px slits <see cref="NewSlitSpacing"/> px apart in a
	/// plate <see cref="NewLength"/> thick and <see cref="NewWidth"/> wide, the absorption full over <see cref="NewAbsorptionRamp"/> px.
	/// Set on a part the menu makes, not as the file's defaults, which a file left out of it would change.
	/// </summary>
	public override void PrepareNew()
	{
		RefractiveIndex = MinIndex;
		Absorption = NewAbsorption;
		AbsorptionRamp = NewAbsorptionRamp;
		Length = NewLength;
		Width = NewWidth;
		Slits = DefaultSlits;
		SlitWidth = NewSlitWidth;
		SlitSpacing = NewSlitSpacing;
	}

	/// <summary>The plate's rectangle, slits not cut: the reach of the rotation handle and the grip's corner.</summary>
	public override (double X, double Y)[] Vertices()
	{
		double l = Math.Max(1, Length) / 2.0;
		double w = Math.Max(1, Width) / 2.0;
		return [(-l, -w), (l, -w), (l, w), (-l, w)];
	}

	/// <summary>Each bar's rectangle, so the drawn outline shows the slits.</summary>
	public override (double X, double Y)[][] OutlineFigures()
	{
		double l = Math.Max(1, Length) / 2.0;
		return [.. Bars().Select(bar => new (double X, double Y)[] { (-l, bar.Y0), (l, bar.Y0), (l, bar.Y1), (-l, bar.Y1) })];
	}

	/// <inheritdoc/>
	public override void Normalize()
	{
		base.Normalize();
		Length = Math.Max(1, Length);
		Width = Math.Max(1, Width);
		Slits = Math.Clamp(Slits, 1, MaxSlits);
		SlitSpacing = Math.Max(MinSlitSpacing, SlitSpacing);
		SlitWidth = Math.Clamp(SlitWidth, 1, MaxSlitWidth);
	}

	/// <inheritdoc/>
	public override OpticalPart Clone() => ShallowClone<MultiSlitPart>();
}
