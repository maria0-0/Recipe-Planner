using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace Capstone.Ui.Converters;

public class RecipeImageConverter : IValueConverter
{
    public static readonly RecipeImageConverter Instance = new();
    private static readonly ConcurrentDictionary<string, Bitmap> Cache = new(StringComparer.OrdinalIgnoreCase);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string rawPath || string.IsNullOrWhiteSpace(rawPath))
        {
            return null;
        }

        try
        {
            var resolved = ResolveImagePath(rawPath.Trim());
            if (resolved == null || !File.Exists(resolved))
            {
                return null;
            }

            var cacheKey = $"{resolved}_{File.GetLastWriteTimeUtc(resolved).Ticks}";
            return Cache.GetOrAdd(cacheKey, _ => new Bitmap(resolved));
        }
        catch
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static string? ResolveImagePath(string path)
    {
        if (Path.IsPathRooted(path) && File.Exists(path))
        {
            return path;
        }

        var candidates = new List<string>();

        var cwd = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (cwd != null)
        {
            var inImages = Path.Combine(cwd.FullName, "images", path);
            if (File.Exists(inImages)) candidates.Add(inImages);

            var directly = Path.Combine(cwd.FullName, path);
            if (File.Exists(directly)) candidates.Add(directly);

            cwd = cwd.Parent;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var inImages = Path.Combine(dir.FullName, "images", path);
            if (File.Exists(inImages)) candidates.Add(inImages);

            var directly = Path.Combine(dir.FullName, path);
            if (File.Exists(directly)) candidates.Add(directly);

            dir = dir.Parent;
        }

        return candidates.Count > 0
            ? candidates.OrderByDescending(File.GetLastWriteTimeUtc).First()
            : null;
    }
}
