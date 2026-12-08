using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Effects;
using ClubControl.Client.Resources;
using ClubControl.Client.Services;
using ClubControl.Shared;

namespace ClubControl.Client.Windows;

/// <summary>
/// The screen players see instead of the Windows desktop when the client is the shell: the Windows wallpaper with one
/// icon per program staff made visible. Never topmost, so a started game (and the lock and timer windows) covers it.
/// Icons start on a double click. After the staff unlock (or Ctrl+Shift+F12 during a session) it also offers "Manage icons" and "Open desktop".
/// </summary>
public partial class LauncherWindow : Window
{
    /// <summary>Staff pressed "Open desktop"; the controller starts explorer.exe.</summary>
    public event Action? OpenDesktopRequested;

    public LauncherWindow(System.Drawing.Rectangle bounds)
    {
        InitializeComponent();

        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;

        EmptyText.Text = Strings.Get("LauncherEmpty");
        ManageButton.Content = Strings.Get("LauncherManageIcons");
        DesktopButton.Content = Strings.Get("LauncherOpenDesktop");

        var wallpaper = WallpaperLoader.Load(bounds.Width);
        if (wallpaper is not null)
        {
            WallpaperImage.Source = wallpaper.Image;
            WallpaperImage.Stretch = wallpaper.Stretch;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    private static readonly IntPtr HWND_BOTTOM = new(1);
    private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010;

    /// <summary>Raises the launcher above a running game (not above the topmost timer window), e.g. for the admin tools in a session.</summary>
    public void BringToFront()
    {
        if (!IsVisible)
            Show();

        Topmost = true;   // flipping Topmost on and off is the reliable way to lift a normal window to the top
        Topmost = false;
        Activate();
    }

    /// <summary>Puts the launcher behind every other window again, so a running game is visible after the admin tools close.</summary>
    public void SendToBottom()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
            SetWindowPos(handle, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>Re-reads the icon list and shows or hides the staff buttons.</summary>
    public void Reload(bool staff)
    {
        StaffBar.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
        IconPanel.Margin = new Thickness(16, 16, 16, staff ? 96 : 16); // keep the icons clear of the staff bar
        StatusText.Text = "";
        RefreshIcons();
    }

    private void RefreshIcons()
    {
        IconPanel.Items.Clear();

        var entries = LauncherStore.LoadVisible();
        foreach (var entry in entries)
            IconPanel.Items.Add(CreateIconButton(entry));

        EmptyCard.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private Button CreateIconButton(LauncherEntry entry)
    {
        var image = new Image { Source = IconLoader.Load(entry.Path), Width = 48, Height = 48 };

        var label = new TextBlock
        {
            Text = entry.Name,
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
            MaxHeight = 36,
            Margin = new Thickness(0, 6, 0, 0),
            // The wallpaper can be any colour, so the text gets a dark outline to stay readable.
            Effect = new DropShadowEffect { ShadowDepth = 1, BlurRadius = 4, Color = Colors.Black, Opacity = 0.9 }
        };

        var content = new StackPanel { Width = 84 };
        content.Children.Add(image);
        content.Children.Add(label);

        var button = new Button
        {
            Content = content,
            Style = (Style)FindResource("IconButtonStyle"),
            Padding = new Thickness(6),
            Margin = new Thickness(4),
            ToolTip = entry.Name,
            Tag = entry
        };
        button.MouseDoubleClick += OnIconDoubleClick; // double click, so a stray single click does not start a game
        return button;
    }

    private void OnIconDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var entry = (LauncherEntry)((Button)sender).Tag;
        StatusText.Text = LauncherStore.Start(entry) ? "" : Strings.Format("LauncherStartFailed", entry.Name);
    }

    private void OnManageClick(object sender, RoutedEventArgs e)
    {
        var manage = new LauncherManageWindow { Owner = this };
        if (manage.ShowDialog() == true)
            RefreshIcons();
    }

    private void OnDesktopClick(object sender, RoutedEventArgs e) => OpenDesktopRequested?.Invoke();
}
