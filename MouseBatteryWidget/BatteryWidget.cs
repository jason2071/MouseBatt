using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace MouseBatteryWidget;

internal sealed class BatteryWidget : Form
{
    private enum MouseSelection { Automatic, MercurySe, G9Pro, G13S }

    private record BatteryReading(string Name, int Level, string Source);

    // Name matches the model byte in the shared FURYCUBE dongle frame.
    private static readonly (MouseSelection Selection, string Name, string[] Bluetooth)[] Mice =
    [
        (MouseSelection.G9Pro, "G9 Pro", ["G9 PRO BT1", "G9 PRO BT2"]),
        (MouseSelection.G13S, "G13S", ["G13S BT1", "G13S BT2"]),
        (MouseSelection.MercurySe, "Mercury SE", ["Mercury SE"])
    ];

    private readonly NotifyIcon tray = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 30_000 };
    private const string StartupName = "Mercury SE Battery Widget";
    internal static string SettingsPath = @"Software\MouseBatteryWidget";
    private MouseSelection selection = LoadSelection();
    private bool showWidget = LoadFlag("ShowWidget", true);
    private bool alwaysOnTop = LoadFlag("AlwaysOnTop", false);
    private bool refreshing;
    private Point dragOrigin;
    private bool dragging;
    private int? batteryLevel;
    private AppearanceSettings appearance = AppearanceSettings.Load();
    private AppearanceDialog? appearanceDialog;

    protected override CreateParams CreateParams
    {
        get { var parameters = base.CreateParams; parameters.ExStyle |= 0x80000; return parameters; }
    }

    public BatteryWidget()
    {
        Text = "MouseBatt";
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(96, 48);
        StartPosition = FormStartPosition.Manual;
        var area = Screen.PrimaryScreen!.WorkingArea;
        Location = new Point(area.Right - Width - 20, area.Bottom - Height - 20);
        TopMost = alwaysOnTop;
        ShowInTaskbar = false;
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            Capture = true;
            dragOrigin = Cursor.Position;
        };
        MouseMove += (_, _) =>
        {
            if (!dragging) return;
            var current = Cursor.Position;
            Location = new Point(Left + current.X - dragOrigin.X, Top + current.Y - dragOrigin.Y);
            dragOrigin = current;
        };
        MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) { dragging = false; Capture = false; } };
        MouseCaptureChanged += (_, _) => { if (!Capture) dragging = false; };

        var menu = new ContextMenuStrip();
        var showWidgetItem = new ToolStripMenuItem("Show widget") { CheckOnClick = true, Checked = showWidget };
        showWidgetItem.Click += (_, _) =>
        {
            showWidget = showWidgetItem.Checked;
            SaveFlag("ShowWidget", showWidget);
            if (showWidget) ShowWidget(); else Hide();
        };
        VisibleChanged += (_, _) => showWidgetItem.Checked = Visible;
        menu.Items.Add(showWidgetItem);
        menu.Items.Add("Appearance...", null, (_, _) => OpenAppearance());
        menu.Items.Add("Refresh", null, async (_, _) => await RefreshBatteryAsync());
        var mouseMenu = new ToolStripMenuItem("Select mouse");
        foreach (var option in new[] { MouseSelection.Automatic, MouseSelection.MercurySe, MouseSelection.G9Pro, MouseSelection.G13S })
        {
            var text = option switch
            {
                MouseSelection.MercurySe => "KYSONA Mercury SE",
                MouseSelection.G9Pro => "FURYCUBE G9 Pro",
                MouseSelection.G13S => "FURYCUBE G13S",
                _ => "Automatic"
            };
            var item = new ToolStripMenuItem(text) { Checked = selection == option, Tag = option };
            item.Click += async (_, _) =>
            {
                selection = option;
                SaveSelection(option);
                foreach (ToolStripMenuItem sibling in mouseMenu.DropDownItems) sibling.Checked = sibling == item;
                while (refreshing && !IsDisposed) await Task.Delay(50);
                if (IsDisposed) return;
                await RefreshBatteryAsync();
            };
            mouseMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(mouseMenu);
        var alwaysOnTopItem = new ToolStripMenuItem("Always on top") { Checked = alwaysOnTop, CheckOnClick = true };
        alwaysOnTopItem.Click += (_, _) =>
        {
            alwaysOnTop = alwaysOnTopItem.Checked;
            TopMost = alwaysOnTop;
            SaveFlag("AlwaysOnTop", alwaysOnTop);
        };
        menu.Items.Add(alwaysOnTopItem);
        var startupItem = new ToolStripMenuItem("Start with Windows") { Checked = IsStartupEnabled(), CheckOnClick = true };
        startupItem.Click += (_, _) => SetStartup(startupItem.Checked);
        menu.Items.Add(startupItem);
        menu.Items.Add("Exit", null, (_, _) => Close());
        ContextMenuStrip = menu;
        tray.ContextMenuStrip = menu;
        UpdateTrayIcon();
        tray.Text = "MouseBatt: Reading battery";
        tray.Visible = true;
        tray.DoubleClick += (_, _) => ShowWidget();

        timer.Tick += async (_, _) => await RefreshBatteryAsync();
        timer.Start();
        Shown += async (_, _) => { RenderWidget(); await RefreshBatteryAsync(); };
        DpiChanged += (_, _) => { RenderWidget(); UpdateTrayIcon(); };
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated && !showWidget)
        {
            CreateHandle();
            BeginInvoke((Action)(async () => await RefreshBatteryAsync()));
            return;
        }
        base.SetVisibleCore(value);
    }

    private void ShowWidget()
    {
        showWidget = true;
        SaveFlag("ShowWidget", true);
        Show();
        RenderWidget();
        BringToFront();
        Activate();
    }

    private async Task RefreshBatteryAsync()
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            var reading = await ReadBatteryAsync();
            if (IsDisposed) return;
            var name = reading?.Name ?? selection switch
            {
                MouseSelection.MercurySe => "Mercury SE",
                MouseSelection.G9Pro => "G9 Pro",
                MouseSelection.G13S => "G13S",
                _ => "MouseBatt"
            };
            ShowReading(reading?.Level, reading is null ? $"{name}: No mouse" : $"{name}: {reading.Level}% ({reading.Source})");
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            ShowReading(null, "MouseBatt: Read error");
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally { refreshing = false; }
    }

    private async Task<BatteryReading?> ReadBatteryAsync()
    {
        var selected = Mice.Where(m => selection is MouseSelection.Automatic || m.Selection == selection).ToArray();
        if (selection != MouseSelection.MercurySe &&
            await FurycubeDongleBatteryReader.ReadAsync() is { } furycube)
        {
            foreach (var mouse in selected)
            {
                if (mouse.Name == furycube.Model) return new(mouse.Name, furycube.Level, "USB dongle");
            }
        }
        if (selection is MouseSelection.Automatic or MouseSelection.MercurySe)
        {
            var level = await DongleBatteryReader.ReadAsync();
            if (level is not null) return new("Mercury SE", level.Value, "USB dongle");
        }
        foreach (var mouse in selected)
        {
            var level = await BluetoothBatteryReader.ReadAsync(mouse.Bluetooth);
            if (level is not null) return new(mouse.Name, level.Value, "Bluetooth");
        }
        return null;
    }

    private static MouseSelection LoadSelection()
    {
        using var key = Registry.CurrentUser.OpenSubKey(SettingsPath);
        return key?.GetValue("MouseSelection") is int value && Enum.IsDefined((MouseSelection)value)
            ? (MouseSelection)value : MouseSelection.Automatic;
    }

    private static void SaveSelection(MouseSelection value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsPath);
        key?.SetValue("MouseSelection", (int)value);
    }

    private static bool LoadFlag(string name, bool fallback)
    {
        using var key = Registry.CurrentUser.OpenSubKey(SettingsPath);
        return key?.GetValue(name) is int value ? value != 0 : fallback;
    }

    private static void SaveFlag(string name, bool value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsPath);
        key?.SetValue(name, value ? 1 : 0);
    }

    private void OpenAppearance()
    {
        if (appearanceDialog is not null) { appearanceDialog.Activate(); return; }
        using var dialog = new AppearanceDialog(appearance,
            value => { appearance = value; RenderWidget(); UpdateTrayIcon(); }, value => value.Save());
        appearanceDialog = dialog;
        try { dialog.ShowDialog(this); }
        finally { appearanceDialog = null; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RenderWidget();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        RenderWidget();
    }

    private void RenderWidget()
    {
        if (!IsHandleCreated || IsDisposed || ClientSize.Width < 1 || ClientSize.Height < 1) return;
        var wanted = BatteryArtwork.WidgetSize(appearance, DeviceDpi);
        if (ClientSize != wanted) { ClientSize = wanted; return; }
        using var image = BatteryArtwork.Widget(batteryLevel, ClientSize, appearance, DeviceDpi);
        LayeredWindow.Present(this, image);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (!IsDisposed && IsHandleCreated)
        {
            try { BeginInvoke((Action)(() => { if (!IsDisposed) UpdateTrayIcon(); })); }
            catch (InvalidOperationException) { }
        }
    }

    private void UpdateTrayIcon()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        var light = key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
        var size = Math.Clamp(GetSystemMetricsForDpi(49, GetDpiForSystem()), 16, 64);
        using var bitmap = BatteryArtwork.Tray(batteryLevel, size, light, appearance.TrayFontName);
        var previous = tray.Icon;
        tray.Icon = LayeredWindow.ToIcon(bitmap);
        previous?.Dispose();
    }

    private void ShowReading(int? level, string tooltip)
    {
        batteryLevel = level;
        RenderWidget();
        UpdateTrayIcon();
        tray.Text = tooltip;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            timer.Stop();
            timer.Dispose();
            var icon = tray.Icon;
            tray.Visible = false;
            tray.Dispose();
            icon?.Dispose();
            appearanceDialog?.Dispose();
            ContextMenuStrip?.Dispose();
        }
        base.Dispose(disposing);
    }

    [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32.dll")] private static extern uint GetDpiForSystem();

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.GetValue(StartupName) is string;
    }

    private static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (enabled) key?.SetValue(StartupName, $"\"{Application.ExecutablePath}\"");
        else key?.DeleteValue(StartupName, throwOnMissingValue: false);
    }
}
