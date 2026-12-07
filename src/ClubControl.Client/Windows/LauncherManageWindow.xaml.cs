using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClubControl.Client.Resources;
using ClubControl.Client.Services;
using ClubControl.Shared;
using Microsoft.Win32;

namespace ClubControl.Client.Windows;

/// <summary>
/// Staff-only (opened from the launcher after Ctrl+Shift+F12): tick the programs players may start, add a program
/// that was not found, Save. The choice is stored per PC by <see cref="LauncherStore"/>.
/// </summary>
public partial class LauncherManageWindow : Window
{
    /// <summary>One line of the list. <see cref="IsAdded"/> = picked with the file picker, not found by the scan.</summary>
    private sealed record Row(LauncherEntry Entry, bool IsAdded, CheckBox Box);

    private readonly List<Row> _rows = new();

    public LauncherManageWindow()
    {
        InitializeComponent();

        TitleText.Text = Strings.Get("LauncherManageTitle");
        HintText.Text = Strings.Get("LauncherManageHint");
        AddButton.Content = Strings.Get("LauncherAddProgram");
        CancelButton.Content = Strings.Get("Cancel");
        SaveButton.Content = Strings.Get("LauncherSave");

        var config = LauncherStore.Load();
        var found = LauncherScanner.Scan();

        foreach (var entry in found)
            AddRow(entry, isAdded: false, isChecked: config.IsVisible(entry));

        // Programs added earlier that the scan does not list (and still exist).
        foreach (var path in config.Added)
        {
            if (File.Exists(path) && !_rows.Any(row => SamePath(row.Entry.Path, path)))
                AddRow(new LauncherEntry(LauncherEntries.NameOf(path), path), isAdded: true, isChecked: true);
        }
    }

    private static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private void AddRow(LauncherEntry entry, bool isAdded, bool isChecked)
    {
        var name = new TextBlock
        {
            Text = entry.Name,
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold
        };
        var folder = new TextBlock
        {
            Text = Path.GetDirectoryName(entry.Path) ?? "",
            Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x8F, 0x99)),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 380
        };
        var texts = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
        texts.Children.Add(name);
        texts.Children.Add(folder);

        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new Image { Source = IconLoader.Load(entry.Path), Width = 28, Height = 28 });
        line.Children.Add(texts);

        var box = new CheckBox
        {
            Content = line,
            IsChecked = isChecked,
            Margin = new Thickness(0, 4, 0, 4),
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = entry.Path
        };

        _rows.Add(new Row(entry, isAdded, box));
        RowList.Children.Add(box);
    }

    private void OnAddProgram(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.Get("LauncherPickTitle"),
            Filter = Strings.Get("LauncherPickFilter"),
            CheckFileExists = true,
            DereferenceLinks = false // keep the shortcut itself, not the program it points to
        };

        if (dialog.ShowDialog(this) != true)
            return;

        var path = dialog.FileName;
        if (!LauncherEntries.IsLaunchable(path))
            return;

        var existing = _rows.FirstOrDefault(row => SamePath(row.Entry.Path, path));
        if (existing is not null)
        {
            existing.Box.IsChecked = true; // already listed: just tick it
            existing.Box.BringIntoView();
            return;
        }

        AddRow(new LauncherEntry(LauncherEntries.NameOf(path), path), isAdded: true, isChecked: true);
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var tickedFound = _rows.Where(row => !row.IsAdded && row.Box.IsChecked == true).Select(row => row.Entry.Path);
        var tickedAdded = _rows.Where(row => row.IsAdded && row.Box.IsChecked == true).Select(row => row.Entry.Path);

        if (LauncherStore.Save(LauncherConfig.Create(tickedFound, tickedAdded)))
            DialogResult = true;
        else
            ErrorText.Text = Strings.Get("LauncherSaveFailed");
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
