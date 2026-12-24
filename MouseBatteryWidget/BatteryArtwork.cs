using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace MouseBatteryWidget;

internal static class BatteryArtwork
{
    public static Size WidgetSize(AppearanceSettings settings, int dpi = 96)
    {
        float width = 0, height = 0;
        // Some fonts have descending digits (notably Georgia's 3 and 9).
        // Measure all digits so changing the reading never clips or resizes it.
        foreach (var digit in "0123456789")
        {
            using var path = WidgetText(new string(digit, 3) + "%", settings, dpi);
            var bounds = path.GetBounds();
            width = Math.Max(width, bounds.Width);
            height = Math.Max(height, bounds.Height);
        }
        return new Size((int)Math.Ceiling(width + 24 * dpi / 96f), (int)Math.Ceiling(height + 16 * dpi / 96f));
    }

    private static GraphicsPath WidgetText(string value, AppearanceSettings settings, int dpi)
    {
        if (settings.FontName == SevenSegmentFont.Name)
            return SevenSegmentFont.Create(value, settings.FontSize * dpi / 72f);
        using var family = new FontFamily(settings.FontName);
        var style = family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular;
        var path = new GraphicsPath();
        path.AddString(value, family, (int)style, settings.FontSize * dpi / 72f, PointF.Empty, StringFormat.GenericTypographic);
        return path;
    }

    public static Bitmap Widget(int? level, Size size, AppearanceSettings settings, int dpi = 96)
    {
        var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var scale = dpi / 96f;
        using var text = WidgetText(level is null ? "--" : $"{level}%", settings, dpi);
        var textBounds = text.GetBounds();
        using var center = new Matrix();
        center.Translate((size.Width - textBounds.Width) / 2 - textBounds.X, (size.Height - textBounds.Height) / 2 - textBounds.Y);
        text.Transform(center);
        using var background = new SolidBrush(WithOpacity(Color.FromArgb(27, 34, 44), settings.BackgroundOpacity));
        using var tile = new GraphicsPath();
        // Fit the visible background to the glyphs rather than the whole window.
        var bounds = text.GetBounds();
        bounds.Inflate(10 * scale, 6 * scale);
        bounds.Intersect(new RectangleF(0, 0, size.Width - 1, size.Height - 1));
        var radius = Math.Min(14 * scale, Math.Min(bounds.Width, bounds.Height));
        tile.AddArc(bounds.Left, bounds.Top, radius, radius, 180, 90);
        tile.AddArc(bounds.Right - radius, bounds.Top, radius, radius, 270, 90);
        tile.AddArc(bounds.Right - radius, bounds.Bottom - radius, radius, radius, 0, 90);
        tile.AddArc(bounds.Left, bounds.Bottom - radius, radius, radius, 90, 90);
        tile.CloseFigure();
        g.FillPath(background, tile);
        using var shadow = (GraphicsPath)text.Clone();
        using var offset = new Matrix();
        offset.Translate(1.5f * scale, 2 * scale);
        shadow.Transform(offset);
        using var shadowBrush = new SolidBrush(WithOpacity(Color.FromArgb(settings.ShadowArgb), settings.ShadowOpacity));
        using var halo = new Pen(WithOpacity(Color.FromArgb(settings.ShadowArgb), settings.ShadowOpacity / 3), 3 * scale) { LineJoin = LineJoin.Round };
        g.DrawPath(halo, shadow);
        g.FillPath(shadowBrush, shadow);
        using var foreground = new SolidBrush(WithOpacity(Color.FromArgb(settings.TextArgb), settings.TextOpacity));
        g.FillPath(foreground, text);
        return bitmap;
    }

    public static Bitmap Tray(int? level, int size, bool lightTaskbar, string fontName = "Segoe UI")
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var foreground = level is < 20
            ? (lightTaskbar ? Color.FromArgb(174, 28, 35) : Color.FromArgb(255, 126, 126))
            : (lightTaskbar ? Color.FromArgb(20, 24, 31) : Color.White);
        var margin = Math.Max(1.5f, size / 24f + .75f);
        if (fontName == SevenSegmentFont.Name) margin += .5f;
        using var path = TextPath(level?.ToString() ?? "--", new RectangleF(margin, margin, size - margin * 2, size - margin * 2), fontName);
        using var outline = new Pen(lightTaskbar ? Color.FromArgb(100, Color.White) : Color.FromArgb(140, Color.Black), size / 24f) { LineJoin = LineJoin.Round };
        g.DrawPath(outline, path);
        if (fontName == SevenSegmentFont.Name)
        {
            // Keep thin digital segments legible when reduced to a tray icon.
            using var ink = new Pen(foreground, Math.Max(.5f, size / 40f)) { LineJoin = LineJoin.Round };
            g.DrawPath(ink, path);
        }
        using var brush = new SolidBrush(foreground);
        g.FillPath(brush, path);
        return bitmap;
    }

    private static Color WithOpacity(Color color, int opacity) => Color.FromArgb(opacity * 255 / 100, color.R, color.G, color.B);

    private static GraphicsPath TextPath(string text, RectangleF area, string fontName)
    {
        var digital = fontName == SevenSegmentFont.Name;
        var path = digital ? SevenSegmentFont.Create(text, 40) : new GraphicsPath();
        if (!digital)
        {
            using var font = new FontFamily(fontName);
            var style = font.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular;
            path.AddString(text, font, (int)style, 40, PointF.Empty, StringFormat.GenericTypographic);
        }
        var bounds = path.GetBounds();
        var scale = Math.Min(area.Height / bounds.Height, area.Height / (digital ? 40 : 30));
        var scaleX = Math.Min(scale, area.Width / bounds.Width);
        using var transform = new Matrix();
        transform.Translate(-bounds.X, -bounds.Y);
        transform.Scale(scaleX, scale, MatrixOrder.Append);
        transform.Translate(area.X + (area.Width - bounds.Width * scaleX) / 2, area.Y + (area.Height - bounds.Height * scale) / 2, MatrixOrder.Append);
        path.Transform(transform);
        return path;
    }
}
