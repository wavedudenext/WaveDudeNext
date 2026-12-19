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

namespace WaveDudeNext.UI.Rendering;

/// <summary>
/// Where a group's handle is drawn on a picture (2026-12-10, Jeroen's request and choice): the group turns about its
/// centre, the members' centroid, which often lies on a member, so the handle with its name is drawn at the nearest spot
/// whose footprint is clear of every item's handle and name and of the other groups' handles; the turning point stays
/// where it is. The rotation handle keeps its lever's direction, the rotation, and goes out along it until it is clear. All in the overlay's own coordinates (device-independent pixels, y down), since the names have a fixed
/// size on the screen whatever the picture's scale. Pure; any thread.
/// </summary>
public static class GroupHandlePlacement
{
	/// <summary>The space kept between a handle's footprint and anything else, in pixels.</summary>
	public const double Margin = 2.0;

	/// <summary>The distance between two rings of candidate spots, and about the distance between two spots on a ring, in pixels.</summary>
	private const double Step = 4.0;

	/// <summary>The farthest a handle is moved from its turning point, in pixels; beyond it the handle stays on the turning point.</summary>
	public const double MostReach = 240.0;

	/// <summary>An axis-aligned rectangle in the overlay's coordinates.</summary>
	/// <param name="Left">Left edge.</param>
	/// <param name="Top">Top edge.</param>
	/// <param name="Right">Right edge.</param>
	/// <param name="Bottom">Bottom edge.</param>
	public readonly record struct Box(double Left, double Top, double Right, double Bottom)
	{
		/// <summary>A box of <paramref name="width"/> × <paramref name="height"/> centred on (<paramref name="x"/>, <paramref name="y"/>).</summary>
		public static Box Around(double x, double y, double width, double height) => new(x - width / 2, y - height / 2, x + width / 2, y + height / 2);

		/// <summary>Whether the two boxes share any area, this one grown by <paramref name="margin"/> on every side.</summary>
		public bool Overlaps(Box other, double margin = 0.0) =>
			Left - margin < other.Right && other.Left < Right + margin && Top - margin < other.Bottom && other.Top < Bottom + margin;

		/// <summary>Whether <paramref name="inner"/> lies wholly inside this box.</summary>
		public bool Contains(Box inner) => inner.Left >= Left && inner.Right <= Right && inner.Top >= Top && inner.Bottom <= Bottom;
	}

	/// <summary>
	/// What a handle at (<paramref name="x"/>, <paramref name="y"/>) covers: its own box, and its name centred below it at
	/// <paramref name="labelOffset"/> from its centre (where the overlays draw a group's name).
	/// </summary>
	public static (Box Handle, Box Label) Footprint(double x, double y, double handleWidth, double handleHeight, double labelWidth, double labelHeight, double labelOffset) =>
		(Box.Around(x, y, handleWidth, handleHeight), new Box(x - labelWidth / 2, y + labelOffset, x + labelWidth / 2, y + labelOffset + labelHeight));

	/// <summary>
	/// Where a group's rotation handle goes: on the lever from the turning point (<paramref name="pivotX"/>,
	/// <paramref name="pivotY"/>) at <paramref name="degrees"/> counter-clockwise (y down), at the least reach from
	/// <paramref name="leastReach"/> on, in steps of <see cref="Step"/>, at which a handle of <paramref name="width"/> ×
	/// <paramref name="height"/> keeps <see cref="Margin"/> from every one of <paramref name="obstacles"/>, so the lever's
	/// direction still shows the rotation; at <paramref name="leastReach"/> when none up to <see cref="MostReach"/> is clear
	/// or the handle would leave <paramref name="bounds"/> first.
	/// </summary>
	public static (double X, double Y) FindLeverEnd(double pivotX, double pivotY, double degrees, double width, double height, double leastReach, IReadOnlyList<Box> obstacles, Box bounds)
	{
		double radians = degrees * Math.PI / 180.0;
		double cos = Math.Cos(radians);
		double sin = Math.Sin(radians);
		for (double reach = leastReach; reach <= leastReach + MostReach; reach += Step)
		{
			double x = pivotX + reach * cos;
			double y = pivotY - reach * sin;
			Box handle = Box.Around(x, y, width, height);
			if (!bounds.Contains(handle))
			{
				break;
			}
			if (!obstacles.Any(obstacle => handle.Overlaps(obstacle, Margin)))
			{
				return (x, y);
			}
		}
		return (pivotX + leastReach * cos, pivotY - leastReach * sin);
	}

	/// <summary>
	/// The spot nearest (<paramref name="pivotX"/>, <paramref name="pivotY"/>) whose footprint (<see cref="Footprint"/>)
	/// keeps <see cref="Margin"/> from every one of <paramref name="obstacles"/> and whose handle lies inside
	/// <paramref name="bounds"/>: the turning point itself when it is clear, else the first clear spot on rings
	/// <see cref="Step"/> apart, each walked from straight up clockwise; the turning point when none within
	/// <see cref="MostReach"/> is clear.
	/// </summary>
	public static (double X, double Y) Find(double pivotX, double pivotY, double handleWidth, double handleHeight, double labelWidth, double labelHeight, double labelOffset, IReadOnlyList<Box> obstacles, Box bounds)
	{
		bool Clear(double x, double y)
		{
			(Box handle, Box label) = Footprint(x, y, handleWidth, handleHeight, labelWidth, labelHeight, labelOffset);
			if (!bounds.Contains(handle))
			{
				return false;
			}
			foreach (Box obstacle in obstacles)
			{
				if (handle.Overlaps(obstacle, Margin) || (labelWidth > 0 && label.Overlaps(obstacle, Margin)))
				{
					return false;
				}
			}
			return true;
		}
		if (Clear(pivotX, pivotY))
		{
			return (pivotX, pivotY);
		}
		for (double radius = Step; radius <= MostReach; radius += Step)
		{
			int count = Math.Max(8, (int)Math.Ceiling(2 * Math.PI * radius / Step));
			for (int i = 0; i < count; i++)
			{
				double turn = 2 * Math.PI * i / count;
				double x = pivotX + radius * Math.Sin(turn);
				double y = pivotY - radius * Math.Cos(turn);
				if (Clear(x, y))
				{
					return (x, y);
				}
			}
		}
		return (pivotX, pivotY);
	}
}
