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

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WaveDudeNext.Model;
using WaveDudeNext.WPF.Commands;

namespace WaveDudeNext.WPF.Controls;

/// <summary>
/// The Group submenu of the pictures' and the tree's context menus (2026-12-08, Jeroen's design): "+ New group", then the
/// project's groups, then "No group", acting on the selection. The two fixed entries and the separator between them are the
/// markup's; with <c>GroupMenu.Fill="True"</c> on the submenu the project's groups are put between them each time it opens,
/// the group the selection is in checked, and "Edit within group" behind them checked while its member is being edited on its
/// own (2026-12-10). A group's name is shown as it is: an underscore in it is no access key. UI thread.
/// </summary>
public static class GroupMenu
{
	/// <summary>Marks the entries this class put in, so the next opening takes them out again.</summary>
	private static readonly object Dynamic = new();

	/// <summary>Whether the submenu lists the project's groups between its first and last entries when it opens.</summary>
	public static readonly DependencyProperty FillProperty = DependencyProperty.RegisterAttached(
		"Fill", typeof(bool), typeof(GroupMenu), new PropertyMetadata(false, OnFillChanged));

	/// <summary>Gets <see cref="FillProperty"/>.</summary>
	public static bool GetFill(DependencyObject element) => (bool)element.GetValue(FillProperty);

	/// <summary>Sets <see cref="FillProperty"/>.</summary>
	public static void SetFill(DependencyObject element, bool value) => element.SetValue(FillProperty, value);

	private static void OnFillChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
	{
		if (element is MenuItem menu)
		{
			menu.SubmenuOpened -= OnSubmenuOpened;
			if (e.NewValue is true)
			{
				menu.SubmenuOpened += OnSubmenuOpened;
			}
		}
	}

	/// <summary>Puts the project's groups in, behind the first separator, each a JoinGroup entry with the group as its parameter.</summary>
	private static void OnSubmenuOpened(object sender, RoutedEventArgs e)
	{
		if (sender is not MenuItem menu || !ReferenceEquals(e.OriginalSource, menu))
		{
			return;
		}
		for (int i = menu.Items.Count - 1; i >= 0; i--)
		{
			if (menu.Items[i] is FrameworkElement { Tag: var tag } && ReferenceEquals(tag, Dynamic))
			{
				menu.Items.RemoveAt(i);
			}
		}
		if (WindowOf(menu) is not MainWindow window)
		{
			return;
		}
		Project project = window.Document.Project;
		// "Edit within group" ticked while its member, the row's or the current item, is being edited on its own (2026-12-10)
		foreach (MenuItem edit in menu.Items.OfType<MenuItem>().Where(item => ReferenceEquals(item.Command, ProjectCommands.EditInGroup)))
		{
			edit.IsChecked = window.Selection.Editing != null && ReferenceEquals(window.Selection.Editing, edit.CommandParameter ?? window.Selection.Current);
		}
		// the group the selection is in, when it is all in one
		string[] names = [.. window.Selection.Group(null).OfType<IGroupMember>().Select(member => member.Group).Distinct(StringComparer.OrdinalIgnoreCase)];
		int at = menu.Items.IndexOf(menu.Items.OfType<Separator>().FirstOrDefault()) + 1;
		if (at <= 0 || project.Groups.Count == 0)
		{
			return;
		}
		foreach (ItemGroup group in project.Groups)
		{
			var entry = new MenuItem
			{
				Tag = Dynamic,
				Header = new TextBlock { Text = group.Name },
				Command = ProjectCommands.JoinGroup,
				CommandParameter = group,
				IsChecked = names.Length == 1 && ItemGroups.Matches(group, names[0]),
			};
			System.Windows.Automation.AutomationProperties.SetAutomationId(entry, "ContextGroup:" + group.Name);
			System.Windows.Automation.AutomationProperties.SetName(entry, group.Name);
			menu.Items.Insert(at++, entry);
		}
		menu.Items.Insert(at, new Separator { Tag = Dynamic });
	}

	/// <summary>The window a menu belongs to: a context menu's placement target's, a submenu's own.</summary>
	private static Window? WindowOf(DependencyObject element)
	{
		DependencyObject? node = element;
		while (node != null)
		{
			if (node is ContextMenu { PlacementTarget: { } target })
			{
				return Window.GetWindow(target);
			}
			if (node is Window window)
			{
				return window;
			}
			node = node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
		}
		return Application.Current?.MainWindow;
	}
}
