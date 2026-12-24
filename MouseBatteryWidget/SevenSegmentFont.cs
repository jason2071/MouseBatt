using System.Drawing.Drawing2D;

namespace MouseBatteryWidget;

internal static class SevenSegmentFont
{
    public const string Name = "Digital (7-segment)";
    private static readonly int[] DigitSegments = [0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F];

    public static GraphicsPath Create(string text, float emSize)
    {
        var path = new GraphicsPath();
        float x = 0;
        foreach (var character in text)
        {
            if (character == '%')
            {
                path.AddPolygon([new PointF(x + 3, 39), new PointF(x + 19, 0), new PointF(x + 21.5f, 0), new PointF(x + 5.5f, 39)]);
                Ring(path, x + 1, 2);
                Ring(path, x + 16, 28);
            }
            else
            {
                var mask = character == '-' ? 0x40 : DigitSegments[character - '0'];
                if ((mask & 1) != 0) Horizontal(path, x, 1.5f);
                if ((mask & 2) != 0) Vertical(path, x + 20, 3.8f);
                if ((mask & 4) != 0) Vertical(path, x + 20, 22.3f);
                if ((mask & 8) != 0) Horizontal(path, x, 38.5f);
                if ((mask & 16) != 0) Vertical(path, x + 2, 22.3f);
                if ((mask & 32) != 0) Vertical(path, x + 2, 3.8f);
                if ((mask & 64) != 0) Horizontal(path, x, 20);
            }
            x += 28;
        }
        using var italic = new Matrix(1, 0, -.12f, 1, 4.8f, 0);
        path.Transform(italic);
        using var scale = new Matrix();
        scale.Scale(emSize / 40, emSize / 40);
        path.Transform(scale);
        return path;
    }

    private static void Horizontal(GraphicsPath path, float x, float y) => path.AddPolygon(
        [new PointF(x + 3.4f, y), new PointF(x + 4.7f, y - 1.3f), new PointF(x + 17.3f, y - 1.3f), new PointF(x + 18.6f, y), new PointF(x + 17.3f, y + 1.3f), new PointF(x + 4.7f, y + 1.3f)]);

    private static void Vertical(GraphicsPath path, float x, float y) => path.AddPolygon(
        [new PointF(x, y), new PointF(x + 1.3f, y + 1.3f), new PointF(x + 1.3f, y + 12.6f), new PointF(x, y + 13.9f), new PointF(x - 1.3f, y + 12.6f), new PointF(x - 1.3f, y + 1.3f)]);

    private static void Ring(GraphicsPath path, float x, float y)
    {
        path.AddEllipse(x, y, 7, 9);
        path.AddEllipse(x + 2, y + 2, 3, 5);
    }
}
