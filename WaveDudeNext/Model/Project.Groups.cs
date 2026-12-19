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

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace WaveDudeNext.Model;

/// <summary>
/// The project's groups (2026-12-08, Jeroen's request): the list, what keeps the members' names of their groups in step,
/// and the operations on groups. The members name their group; the project follows a group's rename by repointing them
/// (as a colour scheme's rename repoints the layers), puts a group's centre on its members' centroid when a member joins or
/// leaves it by an edit of its Group, and tells a group that its mixed on/off may read differently. Removing a group, which
/// only <see cref="Remove(ItemGroup)"/> does, takes its members out of it; a list emptied and refilled (an undo step) changes
/// no member and no centre.
/// </summary>
public sealed partial class Project
{
	/// <summary>Each group's last known name, so a rename can repoint the members that named the old one.</summary>
	private readonly Dictionary<ItemGroup, string> _groupNames = new(ReferenceEqualityComparer.Instance);
	/// <summary>The member lists and members watched for a change of their group or their on/off.</summary>
	private readonly HashSet<INotifyCollectionChanged> _memberLists = [];
	private readonly HashSet<IGroupMember> _members = new(ReferenceEqualityComparer.Instance);
	/// <summary>Above 0 while the project itself sets members' groups, which then recentres nothing by itself.</summary>
	private int _regrouping;

	/// <summary>Every source, part and probe of the project, in tree order.</summary>
	public IEnumerable<IGroupMember> GroupMembers() => Sources.Cast<IGroupMember>().Concat(Parts).Concat(Probes);

	/// <summary>The group named <paramref name="name"/> (without case), or null.</summary>
	public ItemGroup? GroupNamed(string? name) => string.IsNullOrEmpty(name) ? null : Groups.FirstOrDefault(group => ItemGroups.Matches(group, name));

	/// <summary>The group <paramref name="member"/> belongs to, or null.</summary>
	public ItemGroup? GroupOf(IGroupMember member) => GroupNamed(member.Group);

	/// <summary>The members of <paramref name="group"/>: the sources, parts and probes that name it, in tree order.</summary>
	public IEnumerable<IGroupMember> MembersOf(ItemGroup group) => GroupMembers().Where(member => ItemGroups.Matches(group, member.Group));

	/// <summary>Puts the centre of <paramref name="group"/> on its members' centroid, without moving anything else; nothing for a group without members.</summary>
	public void Recentre(ItemGroup group)
	{
		if (ItemGroups.Centroid(MembersOf(group)) is (int x, int y))
		{
			group.SetCentre(x, y);
		}
	}

	/// <summary>
	/// Appends a new group named "Group n" with the first free n, puts <paramref name="members"/> into it (out of any group
	/// they were in) and its centre on their centroid, or at (<paramref name="x"/>, <paramref name="y"/>) without members.
	/// </summary>
	public ItemGroup AddGroup(IEnumerable<IGroupMember> members, int x = 0, int y = 0)
	{
		var group = new ItemGroup { Name = NumberedName("Group", Groups.Select(g => g.Name)) };
		group.SetCentre(x, y);
		Groups.Add(group);
		SetGroup(members, group);
		return group;
	}

	/// <summary>
	/// Puts <paramref name="members"/> into <paramref name="group"/>, or out of any group with null; the centres of the group
	/// and of every group a member left are put on their members' centroid.
	/// </summary>
	public void SetGroup(IEnumerable<IGroupMember> members, ItemGroup? group)
	{
		string name = group?.Name ?? "";
		var touched = new HashSet<ItemGroup>(ReferenceEqualityComparer.Instance);
		if (group != null)
		{
			touched.Add(group);
		}
		_regrouping++;
		try
		{
			foreach (IGroupMember member in members.ToList())
			{
				if (GroupOf(member) is { } old)
				{
					touched.Add(old);
				}
				member.Group = name;
			}
		}
		finally
		{
			_regrouping--;
		}
		foreach (ItemGroup changed in touched)
		{
			Recentre(changed);
			changed.RaiseEnabledChanged();
		}
	}

	/// <summary>Removes <paramref name="group"/>, its members left in place and in no group; false when it was not in the project.</summary>
	public bool Remove(ItemGroup group)
	{
		if (!Groups.Contains(group))
		{
			return false;
		}
		_regrouping++;
		try
		{
			foreach (IGroupMember member in MembersOf(group).ToList())
			{
				member.Group = "";
			}
		}
		finally
		{
			_regrouping--;
		}
		return Groups.Remove(group);
	}

	/// <summary>Inserts an empty copy of <paramref name="group"/> right after it, named "&lt;name&gt; copy", its centre and rotation the same, and returns the copy.</summary>
	public ItemGroup Duplicate(ItemGroup group)
	{
		ItemGroup copy = group.Clone();
		copy.Name = CopyName(group.Name, Groups.Select(g => g.Name));
		Groups.Insert(Groups.IndexOf(group) + 1, copy);
		return copy;
	}

	/// <summary>The room left between a group and its copy by <see cref="DuplicateWithMembers"/>, in canvas pixels.</summary>
	public const int GroupCopyGap = 32;

	/// <summary>
	/// Duplicates <paramref name="group"/> with its members (2026-12-10, Jeroen's request): an empty copy as
	/// <see cref="Duplicate(ItemGroup)"/> makes, a copy of every member right after its original put into it, and the copy
	/// moved beside the original within a canvas of <paramref name="width"/> × <paramref name="height"/> pixels
	/// (<see cref="CopyOffset"/>). Returns the group's copy and each member with its copy, in tree order.
	/// </summary>
	public (ItemGroup Copy, IReadOnlyList<(IGroupMember Original, IGroupMember Copy)> Members) DuplicateWithMembers(ItemGroup group, int width, int height)
	{
		List<IGroupMember> members = [.. MembersOf(group)];
		ItemGroup copy = Duplicate(group);
		var pairs = new List<(IGroupMember Original, IGroupMember Copy)>();
		_regrouping++;
		try
		{
			foreach (IGroupMember member in members)
			{
				IGroupMember? duplicate = member switch
				{
					Source source => Duplicate(source),
					OpticalPart part => Duplicate(part),
					Probe probe => Duplicate(probe),
					_ => null,
				};
				if (duplicate != null)
				{
					duplicate.Group = copy.Name;
					pairs.Add((member, duplicate));
				}
			}
		}
		finally
		{
			_regrouping--;
		}
		(int dx, int dy) = CopyOffset(members, width, height);
		Movable.MoveAll([copy, .. pairs.Select(pair => pair.Copy)], dx, dy);
		copy.RaiseEnabledChanged();
		return (copy, pairs);
	}

	/// <summary>
	/// Where a copy of <paramref name="members"/> goes, as a move from the originals: beside them by their extent
	/// (<see cref="ItemGroups.ExtentOf"/>) and <see cref="GroupCopyGap"/>, to the right, else to the left, below or above,
	/// the first that keeps the whole extent inside a canvas of <paramref name="width"/> × <paramref name="height"/> pixels;
	/// when none does, the one of the four that the canvas lets go farthest with every member's position kept inside
	/// (<see cref="Movable.Limit"/>), so the copy does not lie right on the original wherever there is room to move.
	/// </summary>
	public static (int Dx, int Dy) CopyOffset(IReadOnlyCollection<IGroupMember> members, int width, int height)
	{
		if (members.Count == 0 || width <= 0 || height <= 0)
		{
			return (0, 0);
		}
		double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
		foreach (IGroupMember member in members)
		{
			(double x0, double y0, double x1, double y1) = ItemGroups.ExtentOf(member);
			minX = Math.Min(minX, x0);
			minY = Math.Min(minY, y0);
			maxX = Math.Max(maxX, x1);
			maxY = Math.Max(maxY, y1);
		}
		int across = (int)Math.Ceiling(maxX - minX) + GroupCopyGap;
		int down = (int)Math.Ceiling(maxY - minY) + GroupCopyGap;
		(int Dx, int Dy)[] candidates = [(across, 0), (-across, 0), (0, down), (0, -down)];
		foreach ((int dx, int dy) in candidates)
		{
			if (minX + dx >= 0 && maxX + dx <= width - 1 && minY + dy >= 0 && maxY + dy <= height - 1)
			{
				return (dx, dy);
			}
		}
		(int Dx, int Dy) best = (0, 0);
		foreach ((int dx, int dy) in candidates)
		{
			(int lx, int ly) = Movable.Limit(members, dx, dy, width, height);
			if (Math.Abs(lx) + Math.Abs(ly) > Math.Abs(best.Dx) + Math.Abs(best.Dy))
			{
				best = (lx, ly);
			}
		}
		return best;
	}

	/// <summary>Moves the group so that it ends up at <paramref name="index"/>; false when nothing changed.</summary>
	public bool Move(ItemGroup group, int index) => Move(Groups, group, index);

	/// <summary>
	/// After a duplicate of several items (2026-12-08, Jeroen's choice): where every member of a group was among the
	/// originals, the copies of those members form a new group, a copy of the original ("Group 1 copy", the same centre and
	/// rotation) inserted after it; a copy of a member of a group not wholly copied stays in the original group. Returns the
	/// new groups.
	/// </summary>
	/// <param name="pairs">Each original with its copy, the copy in the project already.</param>
	public IReadOnlyList<ItemGroup> RegroupCopies(IReadOnlyList<(IGroupMember Original, IGroupMember Copy)> pairs)
	{
		var originals = new HashSet<IGroupMember>(pairs.Select(pair => pair.Original), ReferenceEqualityComparer.Instance);
		var copies = new HashSet<IGroupMember>(pairs.Select(pair => pair.Copy), ReferenceEqualityComparer.Instance);
		var created = new List<ItemGroup>();
		foreach (ItemGroup group in Groups.ToList())
		{
			List<IGroupMember> members = [.. MembersOf(group).Where(member => !copies.Contains(member))];
			if (members.Count == 0 || !members.All(originals.Contains))
			{
				continue;
			}
			ItemGroup copy = Duplicate(group);
			created.Add(copy);
			_regrouping++;
			try
			{
				foreach ((IGroupMember original, IGroupMember duplicate) in pairs)
				{
					if (ItemGroups.Matches(group, original.Group))
					{
						duplicate.Group = copy.Name;
					}
				}
			}
			finally
			{
				_regrouping--;
			}
			copy.RaiseEnabledChanged();
		}
		return created;
	}

	// ---------------------------------------------------------------- following the groups and their members

	private void HookGroups(ObservableCollection<ItemGroup>? groups)
	{
		if (groups == null)
		{
			return;
		}
		groups.CollectionChanged += OnGroupsChanged;
		foreach (ItemGroup group in groups)
		{
			TrackGroup(group);
		}
	}

	private void UnhookGroups(ObservableCollection<ItemGroup>? groups)
	{
		if (groups == null)
		{
			return;
		}
		groups.CollectionChanged -= OnGroupsChanged;
		foreach (ItemGroup group in groups)
		{
			UntrackGroup(group);
		}
	}

	private void TrackGroup(ItemGroup group)
	{
		if (_groupNames.TryAdd(group, group.Name))
		{
			group.Owner = this;
			group.PropertyChanged += OnGroupChanged;
		}
	}

	private void UntrackGroup(ItemGroup group)
	{
		if (_groupNames.Remove(group))
		{
			group.PropertyChanged -= OnGroupChanged;
			if (ReferenceEquals(group.Owner, this))
			{
				group.Owner = null;
			}
		}
	}

	private void OnGroupsChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (e.Action == NotifyCollectionChangedAction.Reset)
		{
			foreach (ItemGroup group in _groupNames.Keys.ToList())
			{
				UntrackGroup(group);
			}
			foreach (ItemGroup group in _groups)
			{
				TrackGroup(group);
			}
			return;
		}
		foreach (ItemGroup group in e.OldItems?.OfType<ItemGroup>() ?? [])
		{
			UntrackGroup(group);
		}
		foreach (ItemGroup group in e.NewItems?.OfType<ItemGroup>() ?? [])
		{
			TrackGroup(group);
		}
	}

	/// <summary>A group was renamed: every member that named it names it by its new name, so it stays in the group.</summary>
	private void OnGroupChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName != nameof(ItemGroup.Name) || sender is not ItemGroup group || !_groupNames.TryGetValue(group, out string? oldName))
		{
			return;
		}
		string newName = group.Name;
		// a group's name is unique within the project (Jeroen's rule): a blank name goes back, a taken one gets a number
		string allowed = string.IsNullOrWhiteSpace(newName) && !string.IsNullOrWhiteSpace(oldName)
			? oldName
			: UniqueGroupName(newName, group);
		if (!string.Equals(allowed, newName, StringComparison.Ordinal))
		{
			// the nested change repoints the members
			group.Name = allowed;
			return;
		}
		_groupNames[group] = newName;
		if (string.Equals(oldName, newName, StringComparison.Ordinal) || string.IsNullOrEmpty(oldName))
		{
			return;
		}
		_regrouping++;
		try
		{
			foreach (IGroupMember member in GroupMembers().Where(member => string.Equals(member.Group, oldName, StringComparison.OrdinalIgnoreCase)).ToList())
			{
				member.Group = newName;
			}
		}
		finally
		{
			_regrouping--;
		}
	}

	/// <summary><paramref name="name"/> when no other group than <paramref name="group"/> has it (without case), else "name 2", "name 3", … the first free.</summary>
	private string UniqueGroupName(string name, ItemGroup group)
	{
		var taken = Groups.Where(other => !ReferenceEquals(other, group)).Select(other => other.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
		if (!taken.Contains(name))
		{
			return name;
		}
		for (int n = 2; ; n++)
		{
			string candidate = $"{name} {n}";
			if (!taken.Contains(candidate))
			{
				return candidate;
			}
		}
	}

	/// <summary>(Re)subscribes to the three member lists and their items.</summary>
	private void HookMembers()
	{
		foreach (INotifyCollectionChanged list in _memberLists)
		{
			list.CollectionChanged -= OnMembersChanged;
		}
		_memberLists.Clear();
		foreach (IGroupMember member in _members)
		{
			((INotifyPropertyChanged)member).PropertyChanged -= OnMemberChanged;
		}
		_members.Clear();
		foreach (INotifyCollectionChanged? list in (INotifyCollectionChanged?[])[_sources, _parts, _probes])
		{
			if (list != null && _memberLists.Add(list))
			{
				list.CollectionChanged += OnMembersChanged;
			}
		}
		foreach (IGroupMember member in GroupMembers())
		{
			TrackMember(member);
		}
	}

	private void TrackMember(IGroupMember member)
	{
		if (_members.Add(member))
		{
			((INotifyPropertyChanged)member).PropertyChanged += OnMemberChanged;
		}
	}

	private void UntrackMember(IGroupMember member)
	{
		if (_members.Remove(member))
		{
			((INotifyPropertyChanged)member).PropertyChanged -= OnMemberChanged;
		}
	}

	/// <summary>Members came or went: the lists are followed, and every group's mixed on/off may read differently. No centre moves.</summary>
	private void OnMembersChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (e.Action == NotifyCollectionChangedAction.Reset)
		{
			HookMembers();
		}
		else
		{
			foreach (IGroupMember member in e.OldItems?.OfType<IGroupMember>() ?? [])
			{
				UntrackMember(member);
			}
			foreach (IGroupMember member in e.NewItems?.OfType<IGroupMember>() ?? [])
			{
				TrackMember(member);
			}
		}
		foreach (ItemGroup group in _groups)
		{
			group.RaiseEnabledChanged();
		}
	}

	/// <summary>
	/// A member was switched (its group's mixed on/off follows), or joined or left a group by an edit of its own (the
	/// form's Group box): both groups' centres go on their members' centroids.
	/// </summary>
	private void OnMemberChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (sender is not IGroupMember member)
		{
			return;
		}
		if (e.PropertyName is nameof(Source.Enabled) or nameof(Probe.Active))
		{
			GroupOf(member)?.RaiseEnabledChanged();
			return;
		}
		if (e.PropertyName != nameof(IGroupMember.Group) || _regrouping > 0)
		{
			return;
		}
		string? oldName = (e as PropertyValueChangedEventArgs)?.OldValue as string;
		foreach (ItemGroup? group in (ItemGroup?[])[GroupNamed(oldName), GroupOf(member)])
		{
			if (group != null)
			{
				Recentre(group);
				group.RaiseEnabledChanged();
			}
		}
	}
}
