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

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml.MarkupExtensions;
using WaveDudeNext.App.Commands;
using WaveDudeNext.Model;

namespace WaveDudeNext.App.Controls;

/// <summary>
/// The Group submenu of the pictures' and the tree's context menus (2026-12-08, Jeroen's design; the WPF head's
/// <c>GroupMenu</c>): "+ New group", then the project's groups, then "No group", acting on the selection or the row the
/// menu opened on. The project's groups are put in each time the submenu opens, the group the selection is in checked;
/// each such entry carries its group as its parameter and in its <see cref="Control.Tag"/>, so a menu that hands its
/// entries the row (the tree's) leaves it alone. A group's name is shown as it is. UI thread.
/// </summary>
public static class GroupMenu
{
	/// <summary>Marks the entries put in at an opening, which the next opening takes out again.</summary>
	private const string Dynamic = "GroupMenu.Dynamic";

	/// <summary>
	/// Makes the submenu. <paramref name="project"/>, <paramref name="selection"/> and <paramref name="commands"/> are asked
	/// at each opening: the project shown, the selected items and the window's commands.
	/// </summary>
	/// <param name="project">The project shown.</param>
	/// <param name="selection">The selected items.</param>
	/// <param name="commands">The window's commands.</param>
	/// <param name="current">The current item, the target of "Edit within group" where the menu hands its entries no row.</param>
	/// <param name="editing">The member being edited within its group, which ticks "Edit within group" when it is the target.</param>
	public static MenuItem Create(Func<Project?> project, Func<IEnumerable<object>> selection, Func<AppCommands> commands, Func<object?> current, Func<IGroupMember?> editing)
	{
		var menu = new MenuItem();
		menu[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("MenuGroup");
		MenuIcon.SetDrawing(menu, "Group");
		AutomationProperties.SetAutomationId(menu, "ContextGroup");
		var add = new MenuItem();
		add[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("MenuNewGroup");
		AutomationProperties.SetAutomationId(add, "ContextNewGroup");
		var none = new MenuItem();
		none[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("MenuNoGroup");
		AutomationProperties.SetAutomationId(none, "ContextNoGroup");
		// a member edited on its own within its group (2026-12-10), ticked while it is
		var edit = new MenuItem { ToggleType = MenuItemToggleType.CheckBox };
		edit[!HeaderedSelectingItemsControl.HeaderProperty] = new DynamicResourceExtension("MenuEditInGroup");
		AutomationProperties.SetAutomationId(edit, "ContextEditInGroup");
		menu.Items.Add(add);
		menu.Items.Add(new Separator());
		menu.Items.Add(none);
		menu.Items.Add(new Separator());
		menu.Items.Add(edit);
		// the commands now, so the fixed entries are enabled as they should be before the submenu opens
		menu.AttachedToVisualTree += (_, _) => SetCommands();
		menu.SubmenuOpened += (_, e) =>
		{
			if (!ReferenceEquals(e.Source, menu))
			{
				return;
			}
			SetCommands();
			Fill(menu, project(), selection(), commands());
			IGroupMember? member = editing();
			edit.IsChecked = member != null && ReferenceEquals(member, edit.CommandParameter ?? current());
		};
		return menu;

		void SetCommands()
		{
			AppCommands c = commands();
			add.Command = c.NewGroup;
			none.Command = c.LeaveGroup;
			edit.Command = c.EditInGroup;
		}
	}

	/// <summary>Puts the project's groups in behind the first separator, each a JoinGroup entry with the group as its parameter.</summary>
	private static void Fill(MenuItem menu, Project? project, IEnumerable<object> selection, AppCommands commands)
	{
		for (int i = menu.Items.Count - 1; i >= 0; i--)
		{
			if (menu.Items[i] is Control { Tag: var tag } && (Equals(tag, Dynamic) || tag is ItemGroup))
			{
				menu.Items.RemoveAt(i);
			}
		}
		if (project is null || project.Groups.Count == 0)
		{
			return;
		}
		string[] names = [.. selection.OfType<IGroupMember>().Select(member => member.Group).Distinct(StringComparer.OrdinalIgnoreCase)];
		int at = menu.Items.IndexOf(menu.Items.OfType<Separator>().FirstOrDefault()) + 1;
		if (at <= 0)
		{
			return;
		}
		foreach (ItemGroup group in project.Groups)
		{
			bool member = names.Length == 1 && ItemGroups.Matches(group, names[0]);
			var entry = new MenuItem
			{
				Tag = group,
				Header = new TextBlock { Text = group.Name },
				Command = commands.JoinGroup,
				CommandParameter = group,
				ToggleType = MenuItemToggleType.CheckBox,
				IsChecked = member,
			};
			AutomationProperties.SetAutomationId(entry, "ContextGroup:" + group.Name);
			AutomationProperties.SetName(entry, group.Name);
			menu.Items.Insert(at++, entry);
		}
		menu.Items.Insert(at, new Separator { Tag = Dynamic });
	}
}
