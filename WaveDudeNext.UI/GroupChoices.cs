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
using WaveDudeNext.Model;

namespace WaveDudeNext.UI;

/// <summary>The "no group" entry of a member's Group box (<see cref="GroupChoices"/>): its <see cref="Name"/> is "", what a member in no group names.</summary>
public sealed class NoGroup
{
	/// <summary>The one entry.</summary>
	public static NoGroup Instance { get; } = new();

	private NoGroup()
	{
	}

	/// <summary>"", the group name of a member in none.</summary>
	public string Name => "";
}

/// <summary>
/// What a source's, part's or probe's Group box offers (2026-12-08): <see cref="NoGroup"/> first, then the project's groups,
/// kept in step with the project's list. The box selects by the entries' Name against the member's <see cref="IGroupMember.Group"/>,
/// so a renamed group stays selected (the project repoints its members). UI thread.
/// </summary>
public sealed class GroupChoices : ObservableCollection<object>
{
	/// <summary>One list per project list, so every form of a project shares one and none is left subscribed per form.</summary>
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ObservableCollection<ItemGroup>, GroupChoices> Cache = [];

	private readonly ObservableCollection<ItemGroup> _groups;

	/// <summary>The choices for the project whose groups are <paramref name="groups"/>, made once per list.</summary>
	public static GroupChoices For(ObservableCollection<ItemGroup> groups) => Cache.GetValue(groups, list => new GroupChoices(list));

	/// <param name="groups">The project's groups, followed for the life of the list.</param>
	private GroupChoices(ObservableCollection<ItemGroup> groups)
	{
		_groups = groups;
		Refill();
		groups.CollectionChanged += OnGroupsChanged;
	}

	/// <summary>
	/// Follows the project's list entry by entry, so a box whose member is in a group that stays keeps its selection (a
	/// reset of the whole list would make a bound box lose it and write that back); a reset of the project's list (an undo
	/// step) refills.
	/// </summary>
	private void OnGroupsChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		switch (e.Action)
		{
			case NotifyCollectionChangedAction.Add when e.NewItems != null:
				for (int i = 0; i < e.NewItems.Count; i++)
				{
					Insert(e.NewStartingIndex + 1 + i, e.NewItems[i]!);
				}
				break;
			case NotifyCollectionChangedAction.Remove when e.OldItems != null:
				for (int i = 0; i < e.OldItems.Count; i++)
				{
					RemoveAt(e.OldStartingIndex + 1);
				}
				break;
			case NotifyCollectionChangedAction.Move:
				Move(e.OldStartingIndex + 1, e.NewStartingIndex + 1);
				break;
			default:
				Refill();
				break;
		}
	}

	private void Refill()
	{
		ClearItems();
		Add(NoGroup.Instance);
		foreach (ItemGroup group in _groups)
		{
			Add(group);
		}
	}
}
