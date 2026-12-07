using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClubControl.Client.Services;

/// <summary>The icon Windows shows for a shortcut or program, as a WPF image. Null when it cannot be read.</summary>
public static class IconLoader
{
    public static ImageSource? Load(string path)
    {
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null)
                return null;

            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("IconLoader.Load", ex);
            return null;
        }
    }
}
