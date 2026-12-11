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

using WaveDudeNext.Model;

namespace LibraryCheck;

internal static partial class Program
{
	/// <summary>
	/// Groups (2026-12-08, Jeroen's request and choices): a group made from items takes their centroid as its centre; it is
	/// saved and read back with its members; moving its centre moves them, turning it turns their positions and their own angles
	/// about the centre and a turn applied from its start never drifts; Enabled is the members' own, mixed when they differ; a
	/// rename repoints the members and a taken name is numbered; a member leaving recentres the group; copies of a whole group
	/// form a group of their own on a paste and a duplicate, a partial copy stays in the group or, in another project, in
	/// none; an undo step written back moves no centre; a member's group changes nothing a run computes.
	/// </summary>
	private static void CheckGroups()
	{
		Console.WriteLine("--- groups (ItemGroup)");
		var project = new Project { Seed = 5 };
		Source source = project.AddSource(100, 100);
		source.Kind = SourceKind.GaussianBeam;
		source.Direction = 10.0;
		Source point = project.AddSource(300, 100);
		OpticalPart lens = project.AddPart(typeof(LensPart), 200, 200);
		lens.Angle = 20.0;
		Probe probe = project.AddProbe(100, 300);
		probe.Kind = ProbeKind.Line;
		probe.BX = 300;
		probe.BY = 300;
		Source outsider = project.AddSource(500, 500);
		ItemGroup group = project.AddGroup([source, point, lens, probe]);
		// centroid of (100,100), (300,100), (200,200) and the probe's midpoint (200,300): (200, 175)
		Check(group.Name == "Group 1" && project.Groups.Count == 1 && group.X == 200 && group.Y == 175 && group.Angle == 0.0,
			$"a new group is named 'Group 1' and centred on its members' centroid ({group.X}, {group.Y})");
		Check(group.Members.Count() == 4 && outsider.Group == "" && project.GroupOf(lens) == group, "its members name it, the others none");

		// file
		using (var stream = new MemoryStream())
		{
			project.Save(stream);
			string xml = System.Text.Encoding.UTF8.GetString(stream.ToArray());
			stream.Position = 0;
			Project back = Project.Load(stream);
			ItemGroup? read = back.Groups.SingleOrDefault();
			Check(xml.Contains("<Group Name=\"Group 1\" X=\"200\" Y=\"175\"") && xml.Contains("Group=\"Group 1\"") && !xml.Contains("Group=\"\""),
				"the file holds the group's element and its members' Group attribute, nothing for an item in none");
			Check(read != null && read.Members.Count() == 4 && read.X == 200 && read.Y == 175 && back.Sources[2].Group == "", "the group and its members load back");
		}

		// move
		group.X += 10;
		group.Y -= 5;
		Check(source.X == 110 && source.Y == 95 && lens.X == 210 && probe.AX == 110 && probe.BX == 310 && probe.BY == 295 && outsider.X == 500 && group.X == 210 && group.Y == 170,
			"moving the group's centre moves every member, and no other item");
		List<IMovable> moving = ItemGroups.WithGroups([point], project.Groups);
		Check(moving.Count == 5 && moving.Contains(group) && moving.Contains(lens) && moving.Contains(probe),
			"a member moved moves its whole group, centre included (" + moving.Count + " movables)");
		Movable.MoveAll(moving, -10, 5);
		Check(source.X == 100 && source.Y == 100 && group.X == 200 && group.Y == 175, "a group move by MoveAll takes the centre along");

		// turn
		group.Angle = 90.0;
		// (100,100) about (200,175), a quarter turn counter-clockwise on the screen: (125, 275)
		Check(source.X == 125 && source.Y == 275 && Math.Abs(source.Direction - 100.0) < 1e-9 && lens.X == 225 && lens.Y == 175 && Math.Abs(lens.Angle - 110.0) < 1e-9,
			$"a quarter turn turns the positions about the centre and the beam's direction and the lens's angle with them (source at {source.X}, {source.Y})");
		Check(probe.AX == 325 && probe.AY == 275 && probe.BX == 325 && probe.BY == 75 && point.X == 125 && point.Y == 75 && group.Angle == 90.0,
			"a line probe's two ends turn, a point source only moves, the group's rotation reads 90");
		group.Angle = 0.0;
		Check(source.X == 100 && source.Y == 100 && lens.X == 200 && lens.Y == 200 && Math.Abs(lens.Angle - 20.0) < 1e-9 && Math.Abs(source.Direction - 10.0) < 1e-9 && probe.BY == 300,
			"turning back puts everything where it was");
		var turn = new GroupTurn(group);
		for (int degrees = 1; degrees <= 360; degrees += 7)
		{
			turn.Apply(degrees);
		}
		turn.Cancel();
		Check(source.X == 100 && point.X == 300 && lens.Y == 200 && probe.AX == 100 && probe.BX == 300 && group.Angle == 0.0,
			"a drag's turn applied from its start 52 times and cancelled drifts by nothing");
		var wrapping = new GroupTurn(group);
		wrapping.Apply(190.0);
		Check(group.Angle == -170.0 && Math.Abs(lens.Angle - (-170.0 + 20.0)) < 1e-9, "the rotation and the members' angles wrap into (-180, 180]");
		wrapping.Cancel();
		for (int step = 0; step < 90; step++)
		{
			group.Angle += 1.0;
		}
		Check(source.X == 125 && source.Y == 275 && lens.X == 225 && lens.Y == 175 && probe.BY == 75 && group.Angle == 90.0,
			$"ninety turns of a degree each (the arrow keys) make a quarter turn ({source.X}, {source.Y})");
		source.X += 1;
		group.Angle = 0.0;
		Check(source.X == 100 && source.Y == 101 && lens.X == 200 && lens.Y == 200 && group.Angle == 0.0,
			$"a member moved between two turns turns from where it is now ({source.X}, {source.Y})");
		source.Y -= 1;

		// enabled
		Check(group.Enabled == true, "every member on: the group reads on");
		probe.Active = false;
		Check(group.Enabled == null, "members that differ: the group reads mixed");
		group.Enabled = false;
		Check(!source.Enabled && !point.Enabled && !lens.Enabled && !probe.Active && outsider.Enabled && group.Enabled == false,
			"switching the group off switches every member off, a probe's Active included, and no other item");
		group.Enabled = true;
		Check(source.Enabled && probe.Active, "and on again");

		// names
		ItemGroup second = project.AddGroup([outsider]);
		Check(second.Name == "Group 2" && second.X == 500, "a second group gets the next number");
		second.Name = "Lenses";
		Check(outsider.Group == "Lenses" && second.Members.Single() == outsider, "a rename repoints the members");
		second.Name = "group 1";
		Check(second.Name == "group 1 2" && outsider.Group == "group 1 2" && group.Members.Count() == 4,
			$"a taken name is numbered ('{second.Name}'), the members following, the other group untouched");
		second.Name = "  ";
		Check(second.Name == "group 1 2", "a blank name goes back");

		// leaving and joining
		point.Group = "";
		Check(group.Members.Count() == 3 && group.X == 167 && group.Y == 200, $"a member leaving by its own edit recentres the group ({group.X}, {group.Y})");
		point.Group = "Group 1";
		Check(group.X == 200 && group.Y == 175, "and joining again");
		lens.X += 30;
		Check(group.X == 200, "a member moved alone leaves the centre where it is");
		lens.X -= 30;

		// clipboard: a whole group, a part of one, another project
		string whole = ProjectClipboard.Write(project, [source, point, lens, probe]);
		Check(whole.Contains("<Group Name=\"Group 1\""), "copying every member of a group copies the group with them");
		IReadOnlyList<object> pasted = ProjectClipboard.Paste(project, ProjectClipboard.Read(whole)!, null);
		ItemGroup? pastedGroup = pasted.OfType<ItemGroup>().SingleOrDefault();
		Check(pastedGroup != null && pastedGroup.Name == "Group 1 copy" && pastedGroup.Members.Count() == 4 && group.Members.Count() == 4 && pastedGroup.X == group.X,
			"pasted into its own project, the copies form a group of their own ('Group 1 copy'), the original keeps its four");
		string partial = ProjectClipboard.Write(project, [lens]);
		Check(!partial.Contains("<Group "), "copying a part of a group copies no group");
		pasted = ProjectClipboard.Paste(project, ProjectClipboard.Read(partial)!, null);
		Check(pasted.Single() is OpticalPart { Group: "Group 1" } && group.Members.Count() == 5, "a partial copy pasted joins the group");
		var other = new Project();
		pasted = ProjectClipboard.Paste(other, ProjectClipboard.Read(partial)!, null);
		Check(pasted.Single() is OpticalPart { Group: "" } && other.Groups.Count == 0, "pasted into a project without that group, it is in none");
		pasted = ProjectClipboard.Paste(other, ProjectClipboard.Read(whole)!, null);
		Check(other.Groups.SingleOrDefault() is { Name: "Group 1" } otherGroup && otherGroup.Members.Count() == 4, "a whole group pasted into another project keeps its name and members");
		ProjectClipboard.PlaceAt(pasted, 50, 50, 1000, 1000);
		Check(other.Groups[0].X == 200 - 50 && other.Sources[0].X == 50, "a drop places the pasted group's centre with its members");

		// duplicate
		var dup = new Project();
		Source a = dup.AddSource(10, 10);
		Source b = dup.AddSource(30, 10);
		Source c = dup.AddSource(50, 10);
		ItemGroup ab = dup.AddGroup([a, b]);
		dup.AddGroup([c]);
		Source a2 = dup.Duplicate(a);
		Source b2 = dup.Duplicate(b);
		Source c2 = dup.Duplicate(c);
		IReadOnlyList<ItemGroup> made = dup.RegroupCopies([(a, a2), (b, b2)]);
		Check(made.Count == 1 && made[0].Name == "Group 1 copy" && a2.Group == "Group 1 copy" && b2.Group == "Group 1 copy" && ab.Members.Count() == 2,
			"duplicating a whole group makes a new group of the copies");
		made = dup.RegroupCopies([]);
		Check(made.Count == 0 && c2.Group == "Group 2", "a copy of a member alone stays in the original group");

		// duplicate a group with its members (2026-12-10): beside the original, inside the canvas
		var whole2 = new Project();
		Source w1 = whole2.AddSource(100, 100);
		Probe w2 = whole2.AddProbe(150, 140);
		w2.Kind = ProbeKind.Line;
		w2.BX = 180;
		w2.BY = 140;
		OpticalPart free = whole2.AddPart(typeof(LensPart), 400, 400);
		ItemGroup wg = whole2.AddGroup([w1, w2]);
		(int gx, int gy) = (wg.X, wg.Y);
		(ItemGroup wc, IReadOnlyList<(IGroupMember Original, IGroupMember Copy)> wm) = whole2.DuplicateWithMembers(wg, 640, 480);
		// extent 100..180 across: 80 and the gap to the right
		int shift = 80 + Project.GroupCopyGap;
		Check(wc.Name == "Group 1 copy" && wm.Count == 2 && wc.Members.Count() == 2 && wg.Members.Count() == 2 && whole2.Sources.Count == 2 && whole2.Probes.Count == 2 && whole2.Parts.Count == 1,
			"a group duplicated with its members: a copy of each member in the copy, the original's members and the other items unchanged");
		Check(wc.X == gx + shift && wc.Y == gy && wm[0].Copy is Source { X: var sx, Y: 100 } && sx == 100 + shift && wm[1].Copy is Probe { AX: var ax, BX: var bx } && ax == 150 + shift && bx == 180 + shift
			&& w1.X == 100 && w2.AX == 150 && wg.X == gx && free.X == 400,
			$"the copy lies to the right of the original by its width and the gap ({wc.X - gx}, {wc.Y - gy})");
		Check(whole2.Sources[1] == wm[0].Copy && whole2.Probes[1] == wm[1].Copy && whole2.Groups[1] == wc, "each copy right after its original, the group's after its group");
		Check(Project.CopyOffset([w1, w2], 250, 480) == (0, 40 + Project.GroupCopyGap), $"no room on the right nor the left: below ({Project.CopyOffset([w1, w2], 250, 480)})");
		w1.X = 200;
		w2.AX = 250;
		w2.BX = 280;
		Check(Project.CopyOffset([w1, w2], 300, 480) == (-shift, 0), $"no room on the right: to the left ({Project.CopyOffset([w1, w2], 300, 480)})");
		var corner = new Project();
		Source k1 = corner.AddSource(20, 20);
		Probe k2 = corner.AddProbe(20, 60);
		k2.Kind = ProbeKind.Line;
		k2.BX = 120;
		k2.BY = 60;
		// extent 20..120 by 20..60: on 200 × 100 nothing fits whole: the farthest the positions can go, 79 to the right
		Check(Project.CopyOffset([k1, k2], 200, 100) == (79, 0), $"no room anywhere: as far as the canvas lets every position go ({Project.CopyOffset([k1, k2], 200, 100)})");
		(double e0, double e1, double e2, double e3) = ItemGroups.ExtentOf(free);
		Check(e0 < 400 && e2 > 400 && e1 < 400 && e3 > 400, $"a part's extent is its outline ({e0:F0}, {e1:F0}) to ({e2:F0}, {e3:F0})");

		// removing
		Check(dup.Remove(ab) && a.Group == "" && b.Group == "" && dup.Groups.Count == 2, "removing a group leaves its members in none");

		// undo: a list refilled moves no centre
		var undo = new Project();
		Source u1 = undo.AddSource(0, 0);
		Source u2 = undo.AddSource(100, 0);
		ItemGroup ug = undo.AddGroup([u1, u2]);
		u2.X = 200;
		var history = new ProjectHistory(undo);
		u1.X = 10;
		history.Record();
		Check(history.Undo() && undo.Groups[0].X == 50 && undo.Sources[0].X == 0 && undo.Groups[0].Members.Count() == 2,
			$"an undo writes the group back with its centre as it was, not on the centroid ({undo.Groups[0].X})");
		Check(!ReferenceEquals(undo.Groups[0], ug) && undo.Groups[0].Members.Count() == 2, "the restored group finds its members");

		// what a run computes
		Check(!new ProjectChange(source, nameof(IGroupMember.Group)).AffectsSimulation && !new ProjectChange(group, nameof(ItemGroup.X)).AffectsSimulation
			&& !new ProjectChange(project.Groups, null).AffectsSimulation && new ProjectChange(source, nameof(Source.X)).AffectsSimulation,
			"a member's group and the group itself change nothing a run computes; the members' own moves do");
	}
}
