using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ClubControl.Client.Services;

/// <summary>
/// The account's Windows wallpaper for the launcher background. Normally explorer.exe paints it; when the client is
/// the shell nothing does, so the launcher draws it itself. Returns null when no wallpaper can be read (the launcher
/// then uses a plain dark colour).
/// </summary>
public static class WallpaperLoader
{
    private const uint SpiGetDeskWallpaper = 0x0073;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, StringBuilder text, uint winIni);

    public sealed record Wallpaper(ImageSource Image, Stretch Stretch);

    public static Wallpaper? Load(int screenWidthPixels)
    {
        try
        {
            var path = FindPath();
            if (path is null)
                return null;

            var stretch = ReadStretch();

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad; // read the file now, do not keep it open
            if (stretch != Stretch.None && screenWidthPixels > 0)
                bitmap.DecodePixelWidth = screenWidthPixels; // a 4K wallpaper on a 1080p screen needs no full decode
            bitmap.EndInit();
            bitmap.Freeze();

            return new Wallpaper(bitmap, stretch);
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("WallpaperLoader.Load", ex);
            return null;
        }
    }

    /// <summary>Windows' own answer first; a slideshow or a never-set wallpaper may give an empty one, then the cached copy.</summary>
    private static string? FindPath()
    {
        var text = new StringBuilder(520);
        if (SystemParametersInfo(SpiGetDeskWallpaper, (uint)text.Capacity, text, 0) &&
            text.Length > 0 && File.Exists(text.ToString()))
            return text.ToString();

        var cached = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Themes", "TranscodedWallpaper");
        return File.Exists(cached) ? cached : null;
    }

    /// <summary>The "Choose a fit" setting: Fill, Fit, Stretch, Center (Tile and Span are shown as Fill).</summary>
    private static Stretch ReadStretch()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
            var style = key?.GetValue("WallpaperStyle") as string;
            var tile = key?.GetValue("TileWallpaper") as string;

            return style switch
            {
                "6" => Stretch.Uniform,       // Fit
                "2" => Stretch.Fill,          // Stretch
                "0" when tile != "1" => Stretch.None, // Center
                _ => Stretch.UniformToFill    // Fill (10), Span (22), Tile and anything unknown
            };
        }
        catch
        {
            return Stretch.UniformToFill;
        }
    }
}
