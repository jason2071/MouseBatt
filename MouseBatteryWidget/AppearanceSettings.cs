using System.Text.Json;
using Microsoft.Win32;

namespace MouseBatteryWidget;

internal sealed record AppearanceSettings
{
    public int BackgroundOpacity { get; init; } = 0;
    public int TextOpacity { get; init; } = 100;
    public int ShadowOpacity { get; init; } = 45;
    public int TextArgb { get; init; } = Color.White.ToArgb();
    public int ShadowArgb { get; init; } = Color.Black.ToArgb();
    public string FontName { get; init; } = "Segoe UI";
    public int FontSize { get; init; } = 24;
    public string TrayFontName { get; init; } = "Segoe UI";

    public static IReadOnlyList<string> AvailableFonts { get; } = FindFonts();

    private static string[] FindFonts()
    {
        var families = FontFamily.Families;
        try
        {
            string[] choices = ["Segoe UI", "Arial", "Tahoma", "Verdana", "Consolas", "Calibri", "Bahnschrift", "Georgia", "Trebuchet MS", "Courier New"];
            return choices.Where(name => families.Any(f => f.Name == name && (f.IsStyleAvailable(FontStyle.Bold) || f.IsStyleAvailable(FontStyle.Regular)))).Append(SevenSegmentFont.Name).ToArray();
        }
        finally { foreach (var family in families) family.Dispose(); }
    }

    internal const string RegistryPath = @"Software\MouseBatteryWidget";

    public static AppearanceSettings Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
            var value = key?.GetValue("Appearance") as string;
            var settings = value is null ? null : JsonSerializer.Deserialize<AppearanceSettings>(value);
            return (settings ?? new()).Validated();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return new();
        }
    }

    public AppearanceSettings Validated() => this with
    {
        BackgroundOpacity = Math.Clamp(BackgroundOpacity, 0, 100),
        TextOpacity = Math.Clamp(TextOpacity, 0, 100),
        ShadowOpacity = Math.Clamp(ShadowOpacity, 0, 100),
        FontSize = Math.Clamp(FontSize, 12, 72),
        FontName = AvailableFonts.Contains(FontName) ? FontName : "Segoe UI",
        TrayFontName = AvailableFonts.Contains(TrayFontName) ? TrayFontName : "Segoe UI"
    };

    public void Save()
    {
        using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
        key.SetValue("Appearance", JsonSerializer.Serialize(Validated()));
    }
}
