using System.Reflection;
using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using MouseBatteryWidget;

internal static class Checks
{
    private static int assertions;

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        BatteryWidget.SettingsPath = @"Software\MouseBatteryWidget.Checks";
        Registry.CurrentUser.DeleteSubKeyTree(BatteryWidget.SettingsPath, false);
        if (args.Length == 1 && args[0] == "--preview-dialog")
        {
            using var widget = new BatteryWidget();
            widget.ShowInTaskbar = true;
            widget.Text = "MouseBatt widget preview";
            widget.Show();
            Field<System.Windows.Forms.Timer>(widget, "timer").Stop();
            typeof(BatteryWidget).GetMethod("ShowReading", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(widget, new object?[] { 93, "Preview: 93%" });
            using var dialog = new AppearanceDialog(new(), value =>
            {
                typeof(BatteryWidget).GetField("appearance", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(widget, value);
                Invoke(widget, "RenderWidget");
            }, _ => { });
            Application.Run(dialog);
            return;
        }
        if (args.Length == 1) Preview(args[0]);
        Rendering();
        Fonts();
        DigitalFont();
        TrayFonts();
        FurycubeFrames();
        AppearanceActions();
        ReaderFailure();
        WidgetPreferences();
        var settings = new AppearanceSettings { TextArgb = Color.Blue.ToArgb(), ShadowOpacity = 13 };
        Assert(JsonSerializer.Deserialize<AppearanceSettings>(JsonSerializer.Serialize(settings)) == settings, "settings serialize without losing colors or opacity");
        Assert((new AppearanceSettings { TextOpacity = -1, BackgroundOpacity = 101 }).Validated() is { TextOpacity: 0, BackgroundOpacity: 100 }, "invalid stored opacity is clamped");
        if (args.Length == 1) Preview(args[0]);
        Registry.CurrentUser.DeleteSubKeyTree(BatteryWidget.SettingsPath, false);
        Console.WriteLine($"PASS: {assertions} checks (rendering, alpha, Apply/Close/Reset, reader failure, widget preferences and settings).");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        assertions++;
    }

    private static IEnumerable<Color> Pixels(Bitmap bitmap)
    {
        for (int y = 0; y < bitmap.Height; y++)
            for (int x = 0; x < bitmap.Width; x++) yield return bitmap.GetPixel(x, y);
    }

    private static void Rendering()
    {
        foreach (int? level in new int?[] { 0, 9, 93, 100, null })
        {
            foreach (var size in new[] { 16, 20, 24, 32, 48 })
            {
                foreach (bool light in new[] { false, true })
                {
                    using var icon = BatteryArtwork.Tray(level, size, light);
                    Assert(Pixels(icon).Any(c => c.A > 100), $"tray {level} is visible at {size}px");
                    Assert(Enumerable.Range(0, size).All(i => icon.GetPixel(i, 0).A < 128 && icon.GetPixel(i, size - 1).A < 128), $"tray {level} at {size}px has no solid pixels clipped by top or bottom edge");
                }
            }
            foreach (var size in new[] { new Size(96, 48), new Size(144, 72), new Size(192, 96) })
            {
                using var image = Render(level, size, new());
                Assert(Pixels(image).Any(c => c.A == 255), "widget text is visible");
                Assert(image.GetPixel(0, 0).A == 0, "transparent margin remains click-through");
            }
        }
        using var invisible = Render(93, new Size(96, 48), new() { TextOpacity = 0, ShadowOpacity = 0 });
        Assert(Pixels(invisible).All(c => c.A == 0), "all zero opacity is fully transparent");
        using var background = Render(93, new Size(96, 48), new() { TextOpacity = 0, ShadowOpacity = 0, BackgroundOpacity = 50 });
        Assert(background.GetPixel(48, 24).A is >= 126 and <= 128, "background alpha is independent");
        using var text = Render(93, new Size(96, 48), new() { TextOpacity = 50, ShadowOpacity = 0, TextArgb = Color.Red.ToArgb() });
        Assert(Pixels(text).Max(c => c.A) is >= 126 and <= 128, "text alpha is independent");
        Assert(Pixels(text).Where(c => c.A > 120).All(c => c.R > 240 && c.G < 10 && c.B < 10), "selected text color is rendered");
        using var shadow = Render(93, new Size(96, 48), new() { TextOpacity = 0, ShadowOpacity = 50, ShadowArgb = Color.Blue.ToArgb() });
        Assert(Pixels(shadow).Any(c => c.A > 100 && c.B > 240 && c.R < 10), "shadow is independently visible and colored");
        foreach (var size in new[] { new Size(96, 48), new Size(144, 72), new Size(192, 96) })
        {
            var widths = new List<int>();
            foreach (var level in new[] { 9, 93, 100 })
            {
                using var image = Render(level, size, new() { BackgroundOpacity = 100, TextOpacity = 0, ShadowOpacity = 0 });
                var occupied = Enumerable.Range(0, image.Width).Where(x => Enumerable.Range(0, image.Height).Any(y => image.GetPixel(x, y).A > 0)).ToArray();
                widths.Add(occupied.Length);
                Assert(image.GetPixel(0, 0).A == 0 && image.GetPixel(image.Width - 1, image.Height - 1).A == 0, "fitted background retains transparent rounded corners");
                using var textOnly = Render(level, size, new() { ShadowOpacity = 0 });
                var textColumns = Enumerable.Range(0, textOnly.Width).Where(x => Enumerable.Range(0, textOnly.Height).Any(y => textOnly.GetPixel(x, y).A > 100)).ToArray();
                var minimumPadding = (int)(8 * size.Height / 48f);
                Assert(textColumns.First() - occupied.First() >= minimumPadding && occupied.Last() - textColumns.Last() >= minimumPadding, "background keeps balanced horizontal padding at every DPI size");
            }
            Assert(widths[0] < widths[1] && widths[1] <= widths[2], "background follows glyph width across DPI sizes");
        }
    }

    private static Bitmap Render(int? level, Size reference, AppearanceSettings settings)
    {
        var dpi = reference.Height * 2;
        return BatteryArtwork.Widget(level, BatteryArtwork.WidgetSize(settings, dpi), settings, dpi);
    }

    private static void Fonts()
    {
        foreach (var name in AppearanceSettings.AvailableFonts)
        foreach (var dpi in new[] { 96, 144, 192 })
        {
            int previous = 0;
            foreach (var points in new[] { 12, 24, 48, 72 })
            {
                var settings = new AppearanceSettings { FontName = name, FontSize = points, BackgroundOpacity = 100 };
                var size = BatteryArtwork.WidgetSize(settings, dpi);
                Assert(size.Height > previous, "point size increases actual widget size");
                previous = size.Height;
                foreach (int? level in new int?[] { 0, 93, 100, null })
                {
                    using var image = BatteryArtwork.Widget(level, size, settings, dpi);
                    Assert(Pixels(image).Any(c => c.A == 255), "font produces visible text and background");
                    Assert(Enumerable.Range(0, size.Width).All(x => image.GetPixel(x, 0).A == 0 && image.GetPixel(x, size.Height - 1).A == 0), $"font {name} {points}pt at {dpi}dpi level {level} fits vertically");
                    Assert(Enumerable.Range(0, size.Height).All(y => image.GetPixel(0, y).A == 0 && image.GetPixel(size.Width - 1, y).A == 0), "font and padding fit horizontally without clipping");
                }
            }
        }
        Assert((new AppearanceSettings { FontName = "Missing-font", FontSize = 999 }).Validated() is { FontName: "Segoe UI", FontSize: 72 }, "invalid fonts and sizes fall back safely");
        Assert(JsonSerializer.Deserialize<AppearanceSettings>("{}") is { FontName: "Segoe UI", FontSize: 24 }, "old settings use default font and size");
    }

    private static void DigitalFont()
    {
        int[] segments = [6, 2, 5, 5, 4, 5, 6, 3, 7, 6];
        for (int digit = 0; digit < 10; digit++)
        {
            using var path = SevenSegmentFont.Create(digit.ToString(), 40);
            Assert(path.PointCount == segments[digit] * 6, $"digital {digit} has the correct segment count");
        }
        var settings = new AppearanceSettings { FontName = SevenSegmentFont.Name, FontSize = 36 };
        Assert(settings.Validated().FontName == SevenSegmentFont.Name, "built-in digital font is accepted without a system font installation");
        Assert(JsonSerializer.Deserialize<AppearanceSettings>(JsonSerializer.Serialize(settings)) == settings, "digital font selection persists through serialization");
    }

    private static void TrayFonts()
    {
        foreach (var font in AppearanceSettings.AvailableFonts)
        foreach (var size in new[] { 16, 20, 24, 32, 48 })
        foreach (var light in new[] { true, false })
        foreach (int? level in new int?[] { 0, 9, 93, 100, null })
        {
            using var image = BatteryArtwork.Tray(level, size, light, font);
            Assert(Pixels(image).Any(c => c.A > 100), $"tray font {font} is visible at {size}px");
            Assert(Enumerable.Range(0, size).All(x => image.GetPixel(x, 0).A < 128 && image.GetPixel(x, size - 1).A < 128), $"tray font {font} fits vertically");
            Assert(Enumerable.Range(0, size).All(y => image.GetPixel(0, y).A < 128 && image.GetPixel(size - 1, y).A < 128), $"tray font {font} fits horizontally");
        }
        Assert((new AppearanceSettings { TrayFontName = "Missing font" }).Validated().TrayFontName == "Segoe UI", "invalid tray font falls back safely");
        Assert(JsonSerializer.Deserialize<AppearanceSettings>("{}")!.TrayFontName == "Segoe UI", "older settings retain default tray font");
    }

    private static void FurycubeFrames()
    {
        Assert(FurycubeStatus.Parse([0x03, 0x9F, 0x40, 0x01, 0x5A]) == ("G13S", 90), "G13S dongle frame decodes to its model and level");
        Assert(FurycubeStatus.Parse([0x03, 0xC9, 0x40, 0x01, 0x64]) == ("G9 Pro", 100), "G9 Pro dongle frame decodes to its model and level");
        Assert(FurycubeStatus.Parse([0x03, 0x9F, 0x40, 0x01, 0x65]) is null, "level above 100 is rejected");
        Assert(FurycubeStatus.Parse([0x03, 0x11, 0x40, 0x01, 0x32]) is null, "unknown model byte is rejected");
        Assert(FurycubeStatus.Parse([0x03, 0x9F, 0x40]) is null, "truncated frame is rejected");
    }

    private static T Field<T>(object instance, string name) => (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;
    private static void Invoke(object instance, string name) => instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(instance, null);
    private static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));
    private static void Click(Form dialog, string text) => Descendants(dialog).OfType<Button>().Single(b => b.Text == text).PerformClick();

    private static void AppearanceActions()
    {
        var initial = new AppearanceSettings();
        var preview = initial;
        var saved = initial;
        using (var dialog = new AppearanceDialog(initial, v => preview = v, v => saved = v))
        {
            dialog.Shown += (_, _) =>
            {
                Field<ComboBox>(dialog, "trayFont").SelectedItem = SevenSegmentFont.Name;
                Assert(preview.TrayFontName == SevenSegmentFont.Name && preview.FontName == initial.FontName, "tray font previews independently from widget font");
                Field<ComboBox>(dialog, "fontName").SelectedIndex = AppearanceSettings.AvailableFonts.Count - 1;
                Field<NumericUpDown>(dialog, "fontSize").Value = 36;
                Assert(preview.FontName == AppearanceSettings.AvailableFonts.Last() && preview.FontSize == 36, "font and point size preview immediately");
                Field<TrackBar>(dialog, "text").Value = 35;
                Assert(preview.TextOpacity == 35 && saved == initial, "preview does not save");
                Click(dialog, "Close");
            };
            dialog.ShowDialog();
            Assert(preview == initial && saved == initial, "Close restores original settings and closes the window");
        }
        using (var dialog = new AppearanceDialog(initial, v => preview = v, v => saved = v))
        {
            dialog.Shown += (_, _) =>
            {
                Field<ComboBox>(dialog, "trayFont").SelectedItem = SevenSegmentFont.Name;
                Field<NumericUpDown>(dialog, "fontSize").Value = 48;
                Field<TrackBar>(dialog, "text").Value = 40;
                Click(dialog, "Apply");
                Assert(saved.TextOpacity == 40 && saved.FontSize == 48 && saved.TrayFontName == SevenSegmentFont.Name, "Apply saves tray font, font size and opacity");
                Click(dialog, "Reset");
                Assert(preview == initial && saved.TextOpacity == 40, "Reset previews defaults without saving");
                Click(dialog, "Close");
            };
            dialog.ShowDialog();
            Assert(preview == saved && preview.TextOpacity == 40, "Close restores last Apply, not dialog initial state");
        }
    }

    private static void ReaderFailure()
    {
        using var widget = new BatteryWidget();
        widget.Show();
        Assert(widget.Visible, "layered widget shows successfully");
        Assert(IsWindowVisible(widget.Handle), "native widget window is visible");
        widget.TopMost = true;
        Application.DoEvents();
        Assert((GetWindowLong(widget.Handle, -20) & 8) != 0, "Always on top applies native topmost style");
        typeof(BatteryWidget).GetField("appearance", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(widget, new AppearanceSettings());
        typeof(BatteryWidget).GetMethod("ShowReading", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(widget, new object?[] { 93, "Preview" });
        using (var pixels = BatteryArtwork.Widget(93, widget.ClientSize, new()))
        {
            var solid = Enumerable.Range(0, pixels.Height).SelectMany(y => Enumerable.Range(0, pixels.Width).Select(x => new Point(x, y))).First(p => pixels.GetPixel(p.X, p.Y).A == 255);
            var screen = widget.PointToScreen(solid);
            Assert(WindowFromPoint(new NativePoint(screen.X, screen.Y)) == widget.Handle, "opaque digits receive native mouse input for dragging");
        }
        var before = widget.Location;
        widget.Location = new Point(before.X - 50, before.Y - 25);
        Assert(widget.Location != before, "layered window can move");
        typeof(BatteryWidget).GetField("appearance", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(widget, new AppearanceSettings { TextOpacity = 0, ShadowOpacity = 0 });
        Invoke(widget, "RenderWidget");
        Application.DoEvents();
        var point = widget.PointToScreen(new Point(40, 20));
        Assert(WindowFromPoint(new NativePoint(point.X, point.Y)) != widget.Handle, "fully transparent widget passes hit testing to window underneath");
        var show = typeof(BatteryWidget).GetMethod("ShowReading", BindingFlags.Instance | BindingFlags.NonPublic)!;
        show.Invoke(widget, new object?[] { 93, "Mercury SE: 93% (USB dongle)" });
        var refresh = typeof(BatteryWidget).GetMethod("RefreshBatteryAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((Task)refresh.Invoke(widget, null)!).GetAwaiter().GetResult();
        Assert(Field<int?>(widget, "batteryLevel") == null, "reader failure clears old battery value");
        Assert(Field<NotifyIcon>(widget, "tray").Text == "MouseBatt: Read error", "reader failure clears tray status");
        var menu = Field<NotifyIcon>(widget, "tray").ContextMenuStrip!;
        Assert(menu.Items.Cast<ToolStripItem>().Any(i => i.Text == "Appearance..."), "appearance remains available from tray");
        var showItem = menu.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Show widget");
        Assert(showItem.Checked && !menu.Items.Cast<ToolStripItem>().Any(i => i.Text == "Hide widget"), "one checked menu item represents visibility");
        showItem.PerformClick();
        Assert(!widget.Visible && !showItem.Checked, "unchecking Show widget hides the widget");
        showItem.PerformClick();
        Assert(widget.Visible && showItem.Checked, "checking Show widget restores the widget");
        widget.Hide();
        Assert(!showItem.Checked, "visibility changes outside the menu also update the check mark");
        Invoke(widget, "ShowWidget");
        Assert(showItem.Checked, "tray double-click show path synchronizes the check mark");
        widget.Hide();
        using var closeDialog = new System.Windows.Forms.Timer { Interval = 50 };
        bool opened = false;
        closeDialog.Tick += (_, _) =>
        {
            var dialog = Application.OpenForms.OfType<AppearanceDialog>().FirstOrDefault();
            if (dialog is null) return;
            opened = dialog.Visible;
            dialog.Close();
        };
        closeDialog.Start();
        Invoke(widget, "OpenAppearance");
        Assert(opened, "appearance dialog opens while widget is hidden and fully transparent");
    }

    private static void WidgetPreferences()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(BatteryWidget.SettingsPath))
        {
            key.SetValue("ShowWidget", 0);
            key.SetValue("AlwaysOnTop", 1);
        }
        using (var widget = new BatteryWidget())
        {
            widget.Show();
            Assert(!widget.Visible, "hidden preference keeps the widget hidden on startup");
            Assert(widget.TopMost, "always-on-top preference is restored on startup");
            var menu = Field<NotifyIcon>(widget, "tray").ContextMenuStrip!;
            var showItem = menu.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Show widget");
            var topItem = menu.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Always on top");
            Assert(!showItem.Checked && topItem.Checked, "menu reflects saved visibility and topmost preferences");
            showItem.PerformClick();
            Assert(widget.Visible && showItem.Checked, "Show widget opens the hidden widget");
            Assert(Registry.CurrentUser.OpenSubKey(BatteryWidget.SettingsPath)?.GetValue("ShowWidget") is 1, "Show widget persists visibility");
            showItem.PerformClick();
            Assert(!widget.Visible && !showItem.Checked, "Hide widget hides the widget");
            Assert(Registry.CurrentUser.OpenSubKey(BatteryWidget.SettingsPath)?.GetValue("ShowWidget") is 0, "Hide widget persists hidden state");
            topItem.PerformClick();
            Assert(!widget.TopMost && !topItem.Checked, "Always on top toggles off");
            Assert(Registry.CurrentUser.OpenSubKey(BatteryWidget.SettingsPath)?.GetValue("AlwaysOnTop") is 0, "Always on top persists its state");
        }
        using (var reopened = new BatteryWidget())
        {
            reopened.Show();
            Assert(!reopened.Visible, "hidden state survives a restart");
            Assert(!reopened.TopMost, "always-on-top state survives a restart");
        }
    }

    private static void Preview(string path)
    {
        using var canvas = new Bitmap(680, 270);
        using var g = Graphics.FromImage(canvas);
        g.Clear(Color.FromArgb(32, 37, 47));
        using var font = new Font("Segoe UI", 12);
        g.DrawString("MouseBatt · compact widget", font, Brushes.White, 24, 16);
        g.FillRectangle(Brushes.White, 0, 48, 680, 80);
        int x = 24;
        foreach (int? level in new int?[] { 0, 9, 93, 100, null })
        {
            using var image = BatteryArtwork.Widget(level, BatteryArtwork.WidgetSize(new()), new() { BackgroundOpacity = 100 });
            g.DrawImageUnscaled(image, x, 58);
            x += 126;
        }
        g.FillRectangle(Brushes.WhiteSmoke, 0, 140, 340, 130);
        g.DrawString("Tray · light", font, Brushes.Black, 24, 150);
        g.DrawString("Tray · dark", font, Brushes.White, 364, 150);
        foreach (bool light in new[] { true, false })
        {
            x = light ? 24 : 364;
            foreach (int? level in new int?[] { 0, 9, 93, 100, null })
            {
                using var image = BatteryArtwork.Tray(level, 16, light);
                g.DrawImageUnscaled(image, x, 198);
                x += 55;
            }
        }
        canvas.Save(path);
        using var digital = new Bitmap(680, 160);
        using var dg = Graphics.FromImage(digital);
        dg.Clear(Color.FromArgb(50, 57, 69));
        dg.DrawString("Digital (7-segment)", font, Brushes.White, 24, 12);
        x = 12;
        var settings = new AppearanceSettings { FontName = SevenSegmentFont.Name, FontSize = 32 };
        foreach (int? level in new int?[] { 0, 9, 93, 100, null })
        {
            using var image = BatteryArtwork.Widget(level, BatteryArtwork.WidgetSize(settings), settings);
            dg.DrawImageUnscaled(image, x, 62);
            x += 134;
        }
        digital.Save(Path.Combine(Path.GetDirectoryName(path)!, "MouseBatt-digital-preview.png"));
        using var trayFonts = new Bitmap(680, 45 + AppearanceSettings.AvailableFonts.Count * 34);
        using var tg = Graphics.FromImage(trayFonts);
        tg.Clear(Color.FromArgb(40, 45, 55));
        tg.FillRectangle(Brushes.WhiteSmoke, 180, 0, 250, trayFonts.Height);
        tg.DrawString("Tray fonts (16 px)", font, Brushes.White, 8, 8);
        int row = 45;
        foreach (var name in AppearanceSettings.AvailableFonts)
        {
            tg.DrawString(name, font, Brushes.White, 8, row);
            foreach (var light in new[] { true, false })
            {
                int column = light ? 195 : 445;
                foreach (int? level in new int?[] { 0, 9, 93, 100, null })
                {
                    using var icon = BatteryArtwork.Tray(level, 16, light, name);
                    tg.DrawImageUnscaled(icon, column, row);
                    column += 44;
                }
            }
            row += 34;
        }
        trayFonts.Save(Path.Combine(Path.GetDirectoryName(path)!, "MouseBatt-tray-fonts.png"));
        using var appearance = new AppearanceDialog(new(), _ => { }, _ => { });
        appearance.Show();
        Application.DoEvents();
        using var dialogImage = new Bitmap(appearance.Width, appearance.Height);
        appearance.DrawToBitmap(dialogImage, new Rectangle(Point.Empty, dialogImage.Size));
        dialogImage.Save(Path.Combine(Path.GetDirectoryName(path)!, "MouseBatt-appearance.png"));
        appearance.Close();
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint(int x, int y) { public int X = x; public int Y = y; }
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(NativePoint point);
}

namespace MouseBatteryWidget
{
    // Fault injection: checks never open a real mouse or Bluetooth connection.
    internal static class DongleBatteryReader { public static Task<int?> ReadAsync() => Task.FromException<int?>(new IOException("Simulated reader failure")); }
    internal static class FurycubeDongleBatteryReader { public static Task<(string Model, int Level)?> ReadAsync() => Task.FromException<(string Model, int Level)?>(new IOException("Simulated reader failure")); }
    internal static class BluetoothBatteryReader { public static Task<int?> ReadAsync(params string[] names) => Task.FromException<int?>(new IOException("Simulated reader failure")); }
}
