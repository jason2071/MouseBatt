namespace MouseBatteryWidget;

internal sealed class AppearanceDialog : Form
{
    private AppearanceSettings applied;
    private AppearanceSettings current;
    private readonly Action<AppearanceSettings> preview;
    private readonly Action<AppearanceSettings> save;
    private readonly Panel sample = new() { Dock = DockStyle.Fill, Height = 90 };
    private readonly TrackBar background = Slider();
    private readonly TrackBar text = Slider();
    private readonly TrackBar shadow = Slider();
    private readonly Button textColor = new() { Text = "Text color...", AutoSize = true };
    private readonly Button shadowColor = new() { Text = "Shadow color...", AutoSize = true };
    private readonly ComboBox fontName = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, AccessibleName = "Widget font" };
    private readonly NumericUpDown fontSize = new() { Minimum = 12, Maximum = 72, Dock = DockStyle.Fill, AccessibleName = "Font size in points" };
    private readonly ComboBox trayFont = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, AccessibleName = "Tray font" };
    private bool updating;

    public AppearanceDialog(AppearanceSettings initial, Action<AppearanceSettings> preview, Action<AppearanceSettings> save)
    {
        applied = current = initial;
        this.preview = preview;
        this.save = save;
        Text = "MouseBatt — Appearance";
        Font = new Font("Segoe UI", 9);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(480, 540);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 3, RowCount = 10 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        layout.Controls.Add(sample, 0, 0);
        layout.SetColumnSpan(sample, 3);
        fontName.Items.AddRange(AppearanceSettings.AvailableFonts.Cast<object>().ToArray());
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(new Label { Text = "Widget font", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(fontName, 1, 1);
        layout.SetColumnSpan(fontName, 2);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(new Label { Text = "Font size (pt)", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        layout.Controls.Add(fontSize, 1, 2);
        trayFont.Items.AddRange(AppearanceSettings.AvailableFonts.Cast<object>().ToArray());
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(new Label { Text = "Tray font", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(trayFont, 1, 3);
        layout.SetColumnSpan(trayFont, 2);
        AddSlider(layout, "Background opacity", background, 4);
        AddSlider(layout, "Text opacity", text, 5);
        AddSlider(layout, "Shadow opacity", shadow, 6);
        var colors = new FlowLayoutPanel { Dock = DockStyle.Fill };
        colors.Controls.AddRange([textColor, shadowColor]);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(colors, 0, 7);
        layout.SetColumnSpan(colors, 3);
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "0% = invisible / 100% = solid\nDrag the widget by its digits. Transparent areas let clicks through.\nClose discards changes since the last Apply.\nAppearance is always available from the tray menu.", Dock = DockStyle.Fill }, 0, 8);
        layout.SetColumnSpan(layout.GetControlFromPosition(0, 8)!, 3);
        var actions = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        var close = new Button { Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        var apply = new Button { Text = "Apply", AutoSize = true };
        var reset = new Button { Text = "Reset", AutoSize = true };
        actions.Controls.AddRange([close, apply, reset]);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.Controls.Add(actions, 0, 9);
        layout.SetColumnSpan(actions, 3);
        Controls.Add(layout);
        CancelButton = close;
        AcceptButton = apply;
        foreach (var slider in new[] { background, text, shadow }) slider.ValueChanged += (_, _) => UpdatePreview();
        trayFont.SelectedIndexChanged += (_, _) => UpdatePreview();
        fontName.SelectedIndexChanged += (_, _) => UpdatePreview();
        fontSize.ValueChanged += (_, _) => UpdatePreview();
        textColor.Click += (_, _) => ChooseColor(true);
        shadowColor.Click += (_, _) => ChooseColor(false);
        reset.Click += (_, _) => { current = new(); LoadControls(); UpdatePreview(); };
        apply.Click += (_, _) =>
        {
            try { save(current); applied = current; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            { MessageBox.Show(this, "Could not save appearance settings. Your previous settings are unchanged.", "MouseBatt", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        FormClosed += (_, _) => preview(applied);
        sample.Paint += (_, e) =>
        {
            var half = sample.Width / 2;
            e.Graphics.Clear(Color.FromArgb(110, 118, 130));
            using var dark = new SolidBrush(Color.FromArgb(35, 40, 50));
            e.Graphics.FillRectangle(dark, half, 0, sample.Width - half, sample.Height);
            var scale = DeviceDpi / 96f;
            var header = 24 * scale;
            e.Graphics.DrawString("Widget", Font, Brushes.White, 6 * scale, 3 * scale);
            e.Graphics.DrawString("Tray", Font, Brushes.White, half + 6 * scale, 3 * scale);
            using var image = BatteryArtwork.Widget(93, BatteryArtwork.WidgetSize(current, DeviceDpi), current, DeviceDpi);
            var fit = Math.Min(1f, Math.Min((half - 24 * scale) / image.Width, (sample.Height - header - 12 * scale) / image.Height));
            var width = (int)(image.Width * fit);
            var height = (int)(image.Height * fit);
            e.Graphics.DrawImage(image, (half - width) / 2, (int)(header + (sample.Height - header - height) / 2), width, height);
            if (fit < 1) e.Graphics.DrawString("(scaled)", Font, Brushes.White, 60 * scale, 3 * scale);
            var size = Math.Max(16, 16 * DeviceDpi / 96);
            var gap = 14 * scale;
            var x = half + (sample.Width - half - (size * 4 + gap * 3)) / 2;
            foreach (int? level in new int?[] { 9, 93, 100, null })
            {
                using var icon = BatteryArtwork.Tray(level, size, false, current.TrayFontName);
                e.Graphics.DrawImageUnscaled(icon, (int)x, (int)(header + (sample.Height - header - size) / 2));
                x += size + gap;
            }
        };
        LoadControls();
    }

    private static TrackBar Slider() => new() { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, Dock = DockStyle.Fill, SmallChange = 1, LargeChange = 10, AccessibleDescription = "0 percent invisible, 100 percent solid" };

    private static void AddSlider(TableLayoutPanel layout, string label, TrackBar slider, int row)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        var value = new Label { AutoSize = true, Anchor = AnchorStyles.None };
        slider.AccessibleName = label;
        slider.ValueChanged += (_, _) => value.Text = $"{slider.Value}%";
        value.Text = $"{slider.Value}%";
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(slider, 1, row);
        layout.Controls.Add(value, 2, row);
    }

    private void LoadControls()
    {
        updating = true;
        fontName.SelectedItem = current.FontName;
        trayFont.SelectedItem = current.TrayFontName;
        fontSize.Value = current.FontSize;
        background.Value = current.BackgroundOpacity;
        text.Value = current.TextOpacity;
        shadow.Value = current.ShadowOpacity;
        textColor.BackColor = Color.FromArgb(current.TextArgb);
        shadowColor.BackColor = Color.FromArgb(current.ShadowArgb);
        textColor.ForeColor = textColor.BackColor.GetBrightness() < .5f ? Color.White : Color.Black;
        shadowColor.ForeColor = shadowColor.BackColor.GetBrightness() < .5f ? Color.White : Color.Black;
        updating = false;
    }

    private void UpdatePreview()
    {
        if (updating) return;
        current = current with { BackgroundOpacity = background.Value, TextOpacity = text.Value, ShadowOpacity = shadow.Value, FontName = fontName.SelectedItem as string ?? "Segoe UI", FontSize = (int)fontSize.Value, TrayFontName = trayFont.SelectedItem as string ?? "Segoe UI" };
        preview(current);
        sample.Invalidate();
    }

    private void ChooseColor(bool forText)
    {
        using var dialog = new ColorDialog { Color = Color.FromArgb(forText ? current.TextArgb : current.ShadowArgb), FullOpen = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        current = forText ? current with { TextArgb = dialog.Color.ToArgb() } : current with { ShadowArgb = dialog.Color.ToArgb() };
        LoadControls();
        UpdatePreview();
    }
}
