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

using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using WaveDudeNext.Model;
using WaveDudeNext.UI;

namespace WaveDudeNext.App.Controls;

/// <summary>
/// The Group box of a source's, part's or probe's form (2026-12-08): its items are <see cref="GroupChoices"/>, and
/// <see cref="GroupName"/>, bound two-way to the member's <see cref="IGroupMember.Group"/>, is what it shows and what a
/// choice writes. Not <c>SelectedValue</c>: its items come through a binding to the properties pane that resolves after
/// the member's, and Avalonia clears the selection when they arrive, which the two-way binding wrote back into the member,
/// so showing a member's form took it out of its group. Here the selection follows the name whenever the name or the items
/// change, and only a choice the user makes is written back. UI thread.
/// </summary>
public sealed class GroupComboBox : ComboBox
{
	/// <summary>The group the member is in, "" for none.</summary>
	public static readonly StyledProperty<string?> GroupNameProperty =
		AvaloniaProperty.Register<GroupComboBox, string?>(nameof(GroupName), defaultBindingMode: BindingMode.TwoWay);

	/// <summary>True while the selection is set from <see cref="GroupName"/>, so the change is not written back.</summary>
	private bool _syncing;

	/// <summary>Follows the items as they change: a group added, removed or renamed.</summary>
	public GroupComboBox() => ((INotifyCollectionChanged)Items).CollectionChanged += (_, _) => Sync();

	/// <summary>The theme of a plain combo box.</summary>
	protected override Type StyleKeyOverride => typeof(ComboBox);

	/// <summary>The group the member is in, "" for none; bound two-way to the member's Group.</summary>
	public string? GroupName
	{
		get => GetValue(GroupNameProperty);
		set => SetValue(GroupNameProperty, value);
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == GroupNameProperty)
		{
			Sync();
		}
		else if (change.Property == SelectedItemProperty && !_syncing)
		{
			// a choice of the user's; a selection cleared by new items is no choice
			string? chosen = change.NewValue switch
			{
				ItemGroup group => group.Name,
				NoGroup => "",
				_ => null,
			};
			if (chosen is null)
			{
				Sync();
			}
			else if (!string.Equals(chosen, GroupName ?? "", StringComparison.Ordinal))
			{
				SetCurrentValue(GroupNameProperty, chosen);
			}
		}
	}

	/// <summary>Selects the entry of <see cref="GroupName"/>: the group of that name, else "no group".</summary>
	private void Sync()
	{
		string name = GroupName ?? "";
		object? match = Items.FirstOrDefault(item => item is ItemGroup group && ItemGroups.Matches(group, name))
			?? (name.Length == 0 ? Items.OfType<NoGroup>().FirstOrDefault() : null);
		if (ReferenceEquals(SelectedItem, match))
		{
			return;
		}
		_syncing = true;
		try
		{
			SelectedItem = match;
		}
		finally
		{
			_syncing = false;
		}
	}
}
