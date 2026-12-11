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
/// An item that can belong to an <see cref="ItemGroup"/>: a source, an optical part or a probe. It names its group by the
/// group's name (<see cref="Group"/>), "" for none; the project keeps the names in step when a group is renamed.
/// </summary>
public interface IGroupMember : IMovable, INamed
{
	/// <summary>The name of the group the item belongs to, "" for none.</summary>
	string Group { get; set; }
}

/// <summary>
/// A named set of sources, optical parts and probes that move and turn together, as a group of shapes does in a drawing
/// program (2026-12-08, Jeroen's request and choices). The members name the group (<see cref="IGroupMember.Group"/>); the
/// group itself holds its name, a centre (<see cref="X"/>, <see cref="Y"/>) and the rotation it has been turned by
/// (<see cref="Angle"/>). The centre is stored: it is put on the members' centroid when the group is made or a member joins
/// or leaves it (<see cref="Project.Recentre"/>), moves with the group, and stays where it is when a member is moved alone,
/// so turning the group never drifts. Setting <see cref="X"/> or <see cref="Y"/> while the group is in a project moves every
/// member along; setting <see cref="Angle"/> turns them about the centre (<see cref="GroupTurn"/>). <see cref="Enabled"/> is
/// the members' own Enabled (a probe's Active): ticked when all are on, cleared when all are off, null when they differ;
/// setting it sets every member. A group has no nested groups. UI thread, like the rest of the model.
/// </summary>
public sealed class ItemGroup : ObservableObject, INamed, IMovable
{
	private string _name = "";
	private int _x;
	private int _y;
	private double _angle;
	/// <summary>False while the centre or the angle is set without moving the members (<see cref="SetCentre"/>, <see cref="SetAngle"/>).</summary>
	private bool _cascade = true;
	/// <summary>The turn the last change of <see cref="Angle"/> made, which the next one goes on with while the members are as it left them.</summary>
	private GroupTurn? _turn;

	/// <summary>The project the group is in, set by the project while the group is in its list; null otherwise (a group being read, or on the clipboard).</summary>
	[XmlIgnore]
	[Browsable(false)]
	internal Project? Owner { get; set; }

	/// <summary>Name shown in the project tree and beside the group's centre; unique among the project's groups, compared without case.</summary>
	[XmlAttribute]
	[Category("General")]
	[Description("Name shown in the project tree and beside the group's centre; unique within the project.")]
	public string Name
	{
		get => _name;
		set => SetProperty(ref _name, value);
	}

	/// <summary>
	/// The members' own Enabled (a probe's Active): true when every member is on, false when every member is off or the group
	/// has none, null when they differ. Setting true or false sets every member; nothing of it is stored.
	/// </summary>
	[XmlIgnore]
	[Category("General")]
	[Description("Switches every member of the group on or off; shows a mixed state when they differ.")]
	public bool? Enabled
	{
		get
		{
			bool any = false;
			bool on = false;
			bool off = false;
			foreach (IGroupMember member in Members)
			{
				any = true;
				if (ItemGroups.IsEnabled(member))
				{
					on = true;
				}
				else
				{
					off = true;
				}
			}
			return !any ? false : on && off ? null : on;
		}
		set
		{
			if (value is not bool enabled)
			{
				return;
			}
			foreach (IGroupMember member in Members.ToList())
			{
				ItemGroups.SetEnabled(member, enabled);
			}
			OnPropertyChanged();
		}
	}

	/// <summary>X of the group's centre in canvas pixels, the point it turns about. Setting it moves every member by the change.</summary>
	[XmlAttribute]
	[Range(0, int.MaxValue)]
	[Category("Position")]
	[DisplayName("Centre x")]
	[Description("X of the group's centre in canvas pixels, the point it turns about. A change moves every member along.")]
	public int X
	{
		get => _x;
		set
		{
			int dx = value - _x;
			if (SetProperty(ref _x, value) && _cascade && Owner != null)
			{
				Movable.MoveAll(Members.ToList(), dx, 0);
			}
		}
	}

	/// <summary>Y of the group's centre in canvas pixels, the point it turns about. Setting it moves every member by the change.</summary>
	[XmlAttribute]
	[Range(0, int.MaxValue)]
	[Category("Position")]
	[DisplayName("Centre y")]
	[Description("Y of the group's centre in canvas pixels, the point it turns about. A change moves every member along.")]
	public int Y
	{
		get => _y;
		set
		{
			int dy = value - _y;
			if (SetProperty(ref _y, value) && _cascade && Owner != null)
			{
				Movable.MoveAll(Members.ToList(), 0, dy);
			}
		}
	}

	/// <summary>
	/// The rotation the group has been turned by, in degrees, counter-clockwise on the screen, in (-180, 180]. Setting it
	/// turns every member about the centre by the change: their positions, and their own angles where they have one (a
	/// part's angle, a beam's direction, a composite source's grid; a line probe's two ends).
	/// </summary>
	[XmlAttribute]
	[DefaultValue(0.0)]
	[Range(-180.0, 180.0, MinimumIsExclusive = true)]
	[Category("Position")]
	[DisplayName("Rotation")]
	[Description("The rotation of the group in degrees, counter-clockwise. A change turns every member about the centre.")]
	public double Angle
	{
		get => _angle;
		set
		{
			double wrapped = ItemGroups.Wrap(value);
			if (_cascade && Owner != null)
			{
				if (wrapped != _angle)
				{
					// a run of changes (the arrow keys on the lever or in the rotation box) turns from where the run began, as
					// long as nothing else has moved the members or the centre since: turned a degree at a time from the
					// rounded positions, a member near the centre would never move (2026-12-08); the turn sets the angle quietly
					if (_turn is not { IsUntouched: true })
					{
						_turn = new GroupTurn(this);
					}
					_turn.Apply(wrapped - _turn.StartAngle);
				}
				return;
			}
			SetProperty(ref _angle, wrapped);
		}
	}

	/// <summary>The members: the sources, parts and probes of the project that name this group, in tree order; none outside a project.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public IEnumerable<IGroupMember> Members => Owner?.MembersOf(this) ?? [];

	/// <summary>None: the centre does not limit a move of the group, its members do.</summary>
	[XmlIgnore]
	[Browsable(false)]
	public IEnumerable<(int X, int Y)> Anchors => [];

	/// <summary>Moves the centre alone by the delta (the members are moved with it by whoever moves the group, <see cref="Movable.MoveAll"/>).</summary>
	public void MoveBy(int dx, int dy) => SetCentre(_x + dx, _y + dy);

	/// <summary>Puts the centre at (<paramref name="x"/>, <paramref name="y"/>) without moving the members.</summary>
	public void SetCentre(int x, int y)
	{
		_cascade = false;
		try
		{
			X = x;
			Y = y;
		}
		finally
		{
			_cascade = true;
		}
	}

	/// <summary>Sets the rotation without turning the members (a turn in progress sets it from its start, <see cref="GroupTurn"/>).</summary>
	public void SetAngle(double degrees)
	{
		_cascade = false;
		try
		{
			Angle = degrees;
		}
		finally
		{
			_cascade = true;
		}
	}

	/// <summary>Tells a view that <see cref="Enabled"/> may read differently: a member was switched, joined or left.</summary>
	internal void RaiseEnabledChanged() => OnPropertyChanged(nameof(Enabled));

	/// <summary>Clamps the centre into the canvas's quadrant and the rotation into (-180, 180], without moving anything else.</summary>
	public void Normalize()
	{
		Name ??= "";
		SetCentre(Math.Max(0, _x), Math.Max(0, _y));
		SetAngle(_angle);
	}

	/// <summary>A copy with the same name, centre and rotation, in no project and without change subscribers.</summary>
	public ItemGroup Clone()
	{
		ItemGroup copy = ShallowClone<ItemGroup>();
		copy.Owner = null;
		copy._cascade = true;
		copy._turn = null;
		return copy;
	}

	/// <summary>The name, for display in the project tree.</summary>
	public override string ToString() => Name;
}

/// <summary>
/// One turn of a group about its centre, from the members as they were when it began (2026-12-08): a drag of the group's
/// rotation lever applies the angle so far to the start positions at every step, so the whole-pixel rounding of the
/// positions never builds up during a drag. Positions turn about the centre; a part's angle, a beam's direction and a
/// composite source's grid angle turn with them; a line probe's two ends turn; a point source and a point probe only move.
/// UI thread.
/// </summary>
public sealed class GroupTurn
{
	private readonly ItemGroup _group;
	private readonly double _startAngle;
	private readonly (IGroupMember Member, int X1, int Y1, int X2, int Y2, double Angle)[] _start;

	/// <summary>Takes the members of <paramref name="group"/> as they are now, and its centre, as the turn's start.</summary>
	public GroupTurn(ItemGroup group)
	{
		_group = group;
		_startAngle = group.Angle;
		_start = [.. group.Members.Select(Capture)];
		_after = _start;
		_centre = (group.X, group.Y);
	}

	/// <summary>The members as the last <see cref="Apply"/> left them (as they were at the start before one).</summary>
	private (IGroupMember Member, int X1, int Y1, int X2, int Y2, double Angle)[] _after;

	/// <summary>The centre the turn goes about.</summary>
	private readonly (int X, int Y) _centre;

	/// <summary>The group's rotation when the turn began.</summary>
	public double StartAngle => _startAngle;

	/// <summary>
	/// True while the group has the same members and centre as at the start and each member is where the last
	/// <see cref="Apply"/> put it, so applying another angle goes on from the same start.
	/// </summary>
	public bool IsUntouched
	{
		get
		{
			if ((_group.X, _group.Y) != _centre)
			{
				return false;
			}
			IGroupMember[] members = [.. _group.Members];
			if (members.Length != _after.Length)
			{
				return false;
			}
			for (int i = 0; i < members.Length; i++)
			{
				if (!ReferenceEquals(members[i], _after[i].Member) || Capture(members[i]) != _after[i])
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>A member's position and own angle, what a turn changes.</summary>
	private static (IGroupMember Member, int X1, int Y1, int X2, int Y2, double Angle) Capture(IGroupMember member) => member switch
	{
		Source source => (member, source.X, source.Y, 0, 0, source.LeverAngle),
		OpticalPart part => (member, part.X, part.Y, 0, 0, part.Angle),
		Probe probe => (member, probe.AX, probe.AY, probe.BX, probe.BY, 0.0),
		_ => (member, 0, 0, 0, 0, 0.0),
	};

	/// <summary>Turns every member by <paramref name="degrees"/> from where it was at the start (counter-clockwise on the screen) and sets the group's rotation to its start plus that.</summary>
	public void Apply(double degrees)
	{
		double cx = _group.X;
		double cy = _group.Y;
		double radians = degrees * Math.PI / 180.0;
		double cos = Math.Cos(radians);
		double sin = Math.Sin(radians);
		(int X, int Y) Turn(int x, int y)
		{
			double ox = x - cx;
			double oy = y - cy;
			return ((int)Math.Round(cx + ox * cos + oy * sin, MidpointRounding.AwayFromZero), (int)Math.Round(cy + oy * cos - ox * sin, MidpointRounding.AwayFromZero));
		}
		// the parts last, as a group move does: a source on a gate's input follows the gate by itself
		foreach ((IGroupMember member, int x1, int y1, int x2, int y2, double angle) in _start.OrderBy(entry => entry.Member is OpticalPart ? 1 : 0))
		{
			switch (member)
			{
				case Source source:
				{
					(source.X, source.Y) = Turn(x1, y1);
					if (source.HasLever)
					{
						source.LeverAngle = angle + degrees;
					}
					break;
				}
				case OpticalPart part:
				{
					(part.X, part.Y) = Turn(x1, y1);
					part.Angle = ItemGroups.Wrap(angle + degrees);
					break;
				}
				case Probe probe:
				{
					(probe.AX, probe.AY) = Turn(x1, y1);
					if (probe.Kind == ProbeKind.Line)
					{
						(probe.BX, probe.BY) = Turn(x2, y2);
					}
					break;
				}
			}
		}
		_group.SetAngle(_startAngle + degrees);
		_after = [.. _start.Select(entry => Capture(entry.Member))];
	}

	/// <summary>Puts every member and the group's rotation back where they were at the start (a cancelled drag).</summary>
	public void Cancel() => Apply(0.0);
}

/// <summary>What groups need of their members, and of a selection being moved. Pure functions over the model; UI thread.</summary>
public static class ItemGroups
{
	/// <summary>A member's own on/off: a source's or part's Enabled, a probe's Active.</summary>
	public static bool IsEnabled(IGroupMember member) => member switch
	{
		Source source => source.Enabled,
		OpticalPart part => part.Enabled,
		Probe probe => probe.Active,
		_ => false,
	};

	/// <summary>Sets a member's own on/off: a source's or part's Enabled, a probe's Active.</summary>
	public static void SetEnabled(IGroupMember member, bool enabled)
	{
		switch (member)
		{
			case Source source:
				source.Enabled = enabled;
				break;
			case OpticalPart part:
				part.Enabled = enabled;
				break;
			case Probe probe:
				probe.Active = enabled;
				break;
		}
	}

	/// <summary>The point a member counts at for its group's centroid: a source's or part's position, a line probe's midpoint, a point probe's point.</summary>
	public static (double X, double Y) CentreOf(IGroupMember member) => member switch
	{
		Probe { Kind: ProbeKind.Line } probe => ((probe.AX + probe.BX) / 2.0, (probe.AY + probe.BY) / 2.0),
		Probe probe => (probe.AX, probe.AY),
		Source source => (source.X, source.Y),
		OpticalPart part => (part.X, part.Y),
		_ => (0.0, 0.0),
	};

	/// <summary>
	/// The canvas rectangle a member covers, in canvas pixels, a bound and not necessarily tight: a part's outline as drawn,
	/// a composite source's grid (half its diagonal about the centre, whatever its turn), a line probe's two ends, else the
	/// member's point.
	/// </summary>
	public static (double MinX, double MinY, double MaxX, double MaxY) ExtentOf(IGroupMember member)
	{
		switch (member)
		{
			case OpticalPart part:
			{
				double minX = part.X, minY = part.Y, maxX = part.X, maxY = part.Y;
				foreach ((double X, double Y)[] figure in part.OutlineFigures())
				{
					foreach ((double x, double y) in figure)
					{
						(double cx, double cy) = part.ToCanvas(x, y);
						minX = Math.Min(minX, cx);
						minY = Math.Min(minY, cy);
						maxX = Math.Max(maxX, cx);
						maxY = Math.Max(maxY, cy);
					}
				}
				return (minX, minY, maxX, maxY);
			}
			case Source { Array: { } array } source:
			{
				double reach = Math.Sqrt(Math.Pow((array.SizeX - 1) / 2.0 * array.SpacingX, 2) + Math.Pow((array.SizeY - 1) / 2.0 * array.SpacingY, 2));
				return (source.X - reach, source.Y - reach, source.X + reach, source.Y + reach);
			}
			case Probe { Kind: ProbeKind.Line } probe:
				return (Math.Min(probe.AX, probe.BX), Math.Min(probe.AY, probe.BY), Math.Max(probe.AX, probe.BX), Math.Max(probe.AY, probe.BY));
			default:
			{
				(double x, double y) = CentreOf(member);
				return (x, y, x, y);
			}
		}
	}

	/// <summary>The centroid of <paramref name="members"/> rounded to whole pixels; null for none.</summary>
	public static (int X, int Y)? Centroid(IEnumerable<IGroupMember> members)
	{
		double sumX = 0.0;
		double sumY = 0.0;
		int count = 0;
		foreach (IGroupMember member in members)
		{
			(double x, double y) = CentreOf(member);
			sumX += x;
			sumY += y;
			count++;
		}
		return count == 0 ? null : ((int)Math.Round(sumX / count, MidpointRounding.AwayFromZero), (int)Math.Round(sumY / count, MidpointRounding.AwayFromZero));
	}

	/// <summary>
	/// What moves when <paramref name="items"/> are moved (2026-12-08, Jeroen's choice: a member dragged or nudged moves its
	/// whole group): the items, every member of a group one of them belongs to, and those groups themselves (their centres
	/// move along), each once. <paramref name="groups"/> are the project's groups.
	/// </summary>
	public static List<IMovable> WithGroups(IEnumerable<object> items, IEnumerable<ItemGroup>? groups)
	{
		var result = new List<IMovable>();
		var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
		void Add(IMovable movable)
		{
			if (seen.Add(movable))
			{
				result.Add(movable);
			}
		}
		ItemGroup[] all = groups?.ToArray() ?? [];
		foreach (object item in items)
		{
			if (item is ItemGroup own)
			{
				Add(own);
				foreach (IGroupMember member in own.Members)
				{
					Add(member);
				}
				continue;
			}
			if (item is not IMovable movable)
			{
				continue;
			}
			Add(movable);
			if (item is IGroupMember { Group.Length: > 0 } grouped && all.FirstOrDefault(group => Matches(group, grouped.Group)) is { } group)
			{
				Add(group);
				foreach (IGroupMember member in group.Members)
				{
					Add(member);
				}
			}
		}
		return result;
	}

	/// <summary>Whether <paramref name="group"/> is the one named <paramref name="name"/> (names compared without case, as everywhere).</summary>
	public static bool Matches(ItemGroup group, string? name) =>
		!string.IsNullOrEmpty(name) && string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase);

	/// <summary>Brings an angle in degrees into (-180, 180]; a non-finite value becomes 0.</summary>
	public static double Wrap(double degrees)
	{
		if (!double.IsFinite(degrees))
		{
			return 0.0;
		}
		if (degrees <= -180.0 || degrees > 180.0)
		{
			degrees -= 360.0 * Math.Ceiling((degrees - 180.0) / 360.0);
		}
		return degrees;
	}
}
